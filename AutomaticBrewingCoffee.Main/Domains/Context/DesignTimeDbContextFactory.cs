using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace AutomaticBrewingCoffee.Domain.Context;

public class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<AutoBrewingBeContext>
{
    public AutoBrewingBeContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<AutoBrewingBeContext>();
        
        // Connection string for design-time (migration generation)
        // This is only used when generating migrations, not at runtime
        var connectionString = "Data Source=LAPTOP-VFF6TJ4B\\PRJ301SPRING2025;Initial Catalog=AutoBrewing_BE_v1;Integrated Security=True;TrustServerCertificate=True;MultipleActiveResultSets=True;";
        
        optionsBuilder.UseSqlServer(connectionString);
        
        return new AutoBrewingBeContext(optionsBuilder.Options);
    }
}

