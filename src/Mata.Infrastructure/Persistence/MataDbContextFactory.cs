using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Mata.Infrastructure.Persistence;

public sealed class MataDbContextFactory : IDesignTimeDbContextFactory<MataDbContext>
{
    public MataDbContext CreateDbContext(string[] args)
    {
        var conn = Environment.GetEnvironmentVariable("ConnectionStrings__Postgres")
                   ?? "Host=localhost;Port=5432;Database=mata_game;Username=mata_admin;Password=mata_dev_password_change_me";

        var builder = new DbContextOptionsBuilder<MataDbContext>();
        builder.UseNpgsql(conn, b => b.MigrationsAssembly(typeof(MataDbContext).Assembly.FullName));
        return new MataDbContext(builder.Options);
    }
}
