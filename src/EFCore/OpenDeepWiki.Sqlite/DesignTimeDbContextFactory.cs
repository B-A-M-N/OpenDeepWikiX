using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace OpenDeepWiki.Sqlite;

/// <summary>
/// Design-time database context factory，Used forEF CoreMigration
/// </summary>
public class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<SqliteDbContext>
{
    public SqliteDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<SqliteDbContext>();
        // Use a dummy connection string，For generating migrations only
        optionsBuilder.UseSqlite("Data Source=opendeepwiki.db");
        return new SqliteDbContext(optionsBuilder.Options);
    }
}
