using EmployeeManagement.API.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace EmployeeManagement.Tests.Helpers;

public class CustomWebApplicationFactory
    : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(
        IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.UseEnvironment("Testing");

        // JWT configuration specifically for integration tests
        builder.UseSetting(
            "Jwt:Key",
            "IntegrationTestSigningKeyMustBeAtLeast32CharactersLong!");

        builder.UseSetting("Jwt:Issuer", "EmployeeManagement");
        builder.UseSetting("Jwt:Audience", "EmployeeManagementUsers");
        builder.UseSetting("Jwt:ExpiryMinutes", "60");

        builder.ConfigureServices(services =>
        {
            // Remove the application's existing DbContext registrations
            services.RemoveAll<AppDbContext>();
            services.RemoveAll<DbContextOptions<AppDbContext>>();

            // Create one open SQLite in-memory connection
            services.AddSingleton<SqliteConnection>(_ =>
            {
                var connection =
                    new SqliteConnection("DataSource=:memory:");

                connection.Open();

                return connection;
            });

            // Configure EF Core to use the test connection
            services.AddDbContext<AppDbContext>((provider, options) =>
            {
                var connection =
                    provider.GetRequiredService<SqliteConnection>();

                options.UseSqlite(connection);
            });
        });
    }
}