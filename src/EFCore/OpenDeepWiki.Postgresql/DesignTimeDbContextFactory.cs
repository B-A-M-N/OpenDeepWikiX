using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace OpenDeepWiki.Postgresql;

/// <summary>
/// Design-time database context factory，Used forEF CoreMigration
/// </summary>
public class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<PostgresqlDbContext>
{
    public PostgresqlDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<PostgresqlDbContext>();
        // Use a dummy connection string，For generating migrations only
        optionsBuilder.UseNpgsql("Host=localhost;Database=opendeepwiki;Username=postgres;Password=postgres");
        return new PostgresqlDbContext(optionsBuilder.Options);
    }
}
