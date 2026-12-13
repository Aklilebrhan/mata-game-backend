using System.Text;
using System.Threading.RateLimiting;
using Mata.Api.Realtime;
using Mata.Api.Security;
using Mata.Application;
using Mata.Application.Abstractions.Realtime;
using Mata.Application.Abstractions.Security;
using Mata.Infrastructure;
using Mata.Infrastructure.Persistence;
using Mata.Infrastructure.Security;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

var useInMemoryStateFallback = builder.Configuration.GetValue<bool>("Testing:UseInMemoryStateStore");

builder.Services.Configure<InternalServerOptions>(builder.Configuration.GetSection(InternalServerOptions.SectionName));
builder.Services.AddHttpContextAccessor();
builder.Services.AddMataApplication();
builder.Services.AddMataInfrastructure(builder.Configuration, useInMemoryStateFallback);

builder.Services.AddScoped<ICurrentUserService, CurrentUserService>();
builder.Services.AddSingleton<IRealtimeNotifier, SignalRRealtimeNotifier>();

builder.Services.AddControllers();
builder.Services.AddSignalR();

// JWT + Dedicated Unity Netcode Server Auth
var jwtSection = builder.Configuration.GetSection(JwtOptions.SectionName);
var jwtOptions = jwtSection.Get<JwtOptions>() ?? new JwtOptions();

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidIssuer = jwtOptions.Issuer,
        ValidateAudience = true,
        ValidAudience = jwtOptions.Audience,
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtOptions.SigningKey)),
        ValidateLifetime = true,
        ClockSkew = TimeSpan.FromSeconds(30)
    };

    // Allow SignalR WebSockets to pass JWT via query string ?access_token=...
    options.Events = new JwtBearerEvents
    {
        OnMessageReceived = context =>
        {
            var accessToken = context.Request.Query["access_token"];
            var path = context.HttpContext.Request.Path;
            if (!string.IsNullOrEmpty(accessToken) && path.StartsWithSegments("/hubs"))
                context.Token = accessToken;
            return Task.CompletedTask;
        }
    };
})
.AddScheme<AuthenticationSchemeOptions, DedicatedServerAuthHandler>(
    DedicatedServerAuthHandler.SchemeName, _ => { });

builder.Services.AddAuthorization();

// Rate limiting for Auth, Chat, and Economy anti-abuse
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddFixedWindowLimiter("auth", o =>
    {
        o.PermitLimit = 30;
        o.Window = TimeSpan.FromMinutes(1);
        o.QueueLimit = 0;
    });
    options.AddFixedWindowLimiter("chat", o =>
    {
        o.PermitLimit = 40;
        o.Window = TimeSpan.FromMinutes(1);
        o.QueueLimit = 0;
    });
    options.AddFixedWindowLimiter("economy", o =>
    {
        o.PermitLimit = 60;
        o.Window = TimeSpan.FromMinutes(1);
        o.QueueLimit = 0;
    });
});

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
        policy.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod());
});

// Health checks
var healthChecks = builder.Services.AddHealthChecks();
if (!useInMemoryStateFallback)
{
    var pg = builder.Configuration.GetConnectionString("Postgres");
    if (!string.IsNullOrWhiteSpace(pg))
        healthChecks.AddNpgSql(pg, name: "postgresql", tags: ["ready"]);

    var redis = builder.Configuration.GetConnectionString("Redis");
    if (!string.IsNullOrWhiteSpace(redis))
        healthChecks.AddRedis(redis, name: "redis", tags: ["ready"]);
}

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Mata 4 Kilo - 6 Kilo University World Backend API",
        Version = "v1",
        Description = "ASP.NET Core 9 + PostgreSQL + Redis + Unity Netcode multiplayer backend for Mata."
    });

    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "JWT Access Token"
    });
    c.AddSecurityDefinition("DedicatedServer", new OpenApiSecurityScheme
    {
        Name = DedicatedServerAuthHandler.HeaderName,
        Type = SecuritySchemeType.ApiKey,
        In = ParameterLocation.Header,
        Description = "Unity Netcode Dedicated Server Secret"
    });
    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme { Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" } },
            Array.Empty<string>()
        }
    });
});

var app = builder.Build();

// Initialize DB & seed 4 Kilo - 6 Kilo world on startup if configured
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<MataDbContext>();
    if (db.Database.IsNpgsql() && builder.Configuration.GetValue("Database:UseMigrationsOnStartup", true))
        await db.Database.MigrateAsync();
    else if (builder.Configuration.GetValue("Database:EnsureCreatedOnStartup", true))
        await db.Database.EnsureCreatedAsync();

    if (builder.Configuration.GetValue("Database:AutoSeedOnStartup", true))
        await CampusWorldSeeder.SeedAsync(db);
}

if (app.Environment.IsDevelopment() || builder.Configuration.GetValue("Swagger:Enabled", false))
{
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "Mata Game Backend API v1");
        c.DisplayRequestDuration();
        c.EnablePersistAuthorization();
    });
}

app.UseCors();
app.UseRateLimiter();
app.UseAuthentication();
app.UseMiddleware<JwtRevocationMiddleware>();
app.UseAuthorization();

app.MapControllers();
app.MapHub<WorldHub>("/hubs/world");
app.MapHub<ChatHub>("/hubs/chat");
app.MapHub<NotificationHub>("/hubs/notifications");

app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false });
app.MapHealthChecks("/health/ready", new HealthCheckOptions { Predicate = check => check.Tags.Contains("ready") });

// Prometheus-compatible text metrics exposition
app.MapGet("/metrics", (IMataMetrics metrics) =>
{
    var sb = new StringBuilder();
    foreach (var (name, value) in metrics.GetSnapshotCounters().OrderBy(k => k.Key))
    {
        sb.Append("# TYPE ").Append(name).AppendLine(" counter");
        sb.Append(name).Append(' ').Append(value).AppendLine();
    }
    return Results.Text(sb.ToString(), "text/plain; version=0.0.4");
}).AllowAnonymous();

app.Run();

public partial class Program;
