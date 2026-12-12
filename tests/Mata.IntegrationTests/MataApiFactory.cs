using Mata.Application.Abstractions.Caching;
using Mata.Infrastructure.Caching;
using Mata.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Xunit;

namespace Mata.IntegrationTests;

public sealed class MataApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly SqliteConnection _sqliteConnection = new("DataSource=:memory:");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");

        builder.ConfigureAppConfiguration((_, config) =>
        {
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Testing:UseInMemoryStateStore"] = "true",
                ["Database:EnsureCreatedOnStartup"] = "true",
                ["Database:AutoSeedOnStartup"] = "true",
                ["InternalServer:ApiKey"] = "TEST_NETCODE_SERVER_SECRET"
            });
        });

        builder.ConfigureServices(services =>
        {
            services.RemoveAll<IDbContextOptionsConfiguration<MataDbContext>>();
            services.RemoveAll<DbContextOptions<MataDbContext>>();
            services.RemoveAll<MataDbContext>();

            services.AddDbContext<MataDbContext>(options =>
                options.UseSqlite(_sqliteConnection));

            services.RemoveAll<IRealTimeStateStore>();
            services.AddSingleton<IRealTimeStateStore, InMemoryRealTimeStateStore>();
        });
    }

    public async Task InitializeAsync()
    {
        await _sqliteConnection.OpenAsync();
    }

    public new async Task DisposeAsync()
    {
        await _sqliteConnection.DisposeAsync();
        await base.DisposeAsync();
    }
}
