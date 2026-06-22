using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace ArchKata.Infrastructure.Data;

/// <summary>
/// Design-time factory for creating ArchKataDbContext during migrations.
/// </summary>
public class ArchKataDbContextFactory : IDesignTimeDbContextFactory<ArchKataDbContext>
{
    public ArchKataDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<ArchKataDbContext>();
        
        // Use a design-time connection string
        // This will be replaced by the actual connection string from appsettings at runtime
        var connectionString = "Host=localhost;Port=5432;Database=archkata;Username=archkata;Password=archkata_dev_password";
        
        optionsBuilder.UseNpgsql(connectionString);
        
        return new ArchKataDbContext(optionsBuilder.Options);
    }
}
