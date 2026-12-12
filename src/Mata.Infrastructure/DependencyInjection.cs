using Mata.Application.Abstractions.Caching;
using Mata.Application.Abstractions.Persistence;
using Mata.Application.Abstractions.Realtime;
using Mata.Application.Abstractions.Security;
using Mata.Contracts.Sessions;
using Mata.Infrastructure.Caching;
using Mata.Infrastructure.Observability;
using Mata.Infrastructure.Persistence;
using Mata.Infrastructure.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using StackExchange.Redis;

namespace Mata.Infrastructure;

public sealed class ServerLivenessMonitorWorker(
    IServiceScopeFactory scopeFactory,
    ILogger<ServerLivenessMonitorWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await Task.Delay(TimeSpan.FromSeconds(30), stoppingToken);
                using var scope = scopeFactory.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<MataDbContext>();
                var cutoff = DateTimeOffset.UtcNow.AddSeconds(-60);

                var staleNodes = await db.DedicatedServerNodes
                    .Where(n => n.Status == ServerNodeStatus.Healthy && n.LastHeartbeatAt < cutoff && n.ServerKey != "default-local-ngo")
                    .ToListAsync(stoppingToken);

                if (staleNodes.Count > 0)
                {
                    foreach (var node in staleNodes)
                        node.Status = ServerNodeStatus.Offline;
                    await db.SaveChangesAsync(stoppingToken);
                    logger.LogInformation("Marked {Count} stale dedicated Unity Netcode server nodes offline.", staleNodes.Count);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Error in ServerLivenessMonitorWorker loop.");
            }
        }
    }
}

public static class DependencyInjection
{
    public static IServiceCollection AddMataInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration,
        bool useInMemoryStateFallback = false)
    {
        services.Configure<JwtOptions>(configuration.GetSection(JwtOptions.SectionName));

        var pgConn = configuration.GetConnectionString("Postgres")
                     ?? "Host=localhost;Port=5432;Database=mata_game;Username=mata_admin;Password=mata_dev_password_change_me";

        services.AddDbContext<MataDbContext>(options =>
            options.UseNpgsql(pgConn, npgsql =>
                npgsql.MigrationsAssembly(typeof(MataDbContext).Assembly.FullName)));

        services.AddScoped<IMataDbContext>(sp => sp.GetRequiredService<MataDbContext>());

        var redisConn = configuration.GetConnectionString("Redis");
        if (!useInMemoryStateFallback && !string.IsNullOrWhiteSpace(redisConn))
        {
            services.AddSingleton<IConnectionMultiplexer>(_ =>
            {
                var opts = ConfigurationOptions.Parse(redisConn);
                opts.AbortOnConnectFail = false;
                return ConnectionMultiplexer.Connect(opts);
            });
            services.AddSingleton<IRealTimeStateStore, RedisRealTimeStateStore>();
        }
        else
        {
            services.AddSingleton<IRealTimeStateStore, InMemoryRealTimeStateStore>();
        }

        services.AddSingleton<ITokenService, JwtTokenService>();
        services.AddSingleton<IPasswordHashService, PasswordHashService>();
        services.AddSingleton<IMataMetrics, MataMetrics>();
        services.AddHostedService<ServerLivenessMonitorWorker>();

        return services;
    }
}
