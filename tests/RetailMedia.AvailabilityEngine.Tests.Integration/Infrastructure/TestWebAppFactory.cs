using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using RetailMedia.AvailabilityEngine.EntityFramework;

namespace RetailMedia.AvailabilityEngine.Tests.Integration.Infrastructure;

public class TestWebAppFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.ConfigureServices(services =>
        {
            // Replace DbContext with SQLite in-memory
            var descriptor = services.SingleOrDefault(d => d.ServiceType == typeof(DbContextOptions<AvailabilityDbContext>));
            if (descriptor != null) services.Remove(descriptor);

            var dbName = $"availability_test_{Guid.NewGuid()}";
            services.AddDbContext<AvailabilityDbContext>(opts =>
                opts.UseSqlite($"Data Source={dbName}.db"));

            // Ensure DB is created
            var sp = services.BuildServiceProvider();
            using var scope = sp.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AvailabilityDbContext>();
            db.Database.EnsureCreated();
        });
    }
}
