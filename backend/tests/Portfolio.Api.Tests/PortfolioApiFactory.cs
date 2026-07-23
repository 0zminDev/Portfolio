using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Portfolio.Api.Data;

namespace Portfolio.Api.Tests;

public class PortfolioApiFactory : WebApplicationFactory<Program>
{
    private readonly string _dbName = Guid.NewGuid().ToString();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.ConfigureServices(services =>
        {
            // EF Core 8+ composes every AddDbContext configure-action for a given TContext
            // instead of the last one winning, so the app's UseSqlite registration must be
            // stripped (including its IDbContextOptionsConfiguration entry) before InMemory
            // is added — otherwise both providers get applied to the same options builder.
            services.RemoveAll<DbContextOptions<PortfolioDbContext>>();
            services.RemoveAll<DbContextOptions>();
            services.RemoveAll<PortfolioDbContext>();

            var staleConfigurations = services
                .Where(d => d.ServiceType.Name == "IDbContextOptionsConfiguration`1"
                            && d.ServiceType.GenericTypeArguments.Contains(typeof(PortfolioDbContext)))
                .ToList();
            foreach (var descriptor in staleConfigurations)
            {
                services.Remove(descriptor);
            }

            services.AddDbContext<PortfolioDbContext>(options =>
                options.UseInMemoryDatabase(_dbName));
        });
    }
}
