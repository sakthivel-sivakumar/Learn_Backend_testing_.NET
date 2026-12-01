using EmployeeManagement.API.Services;
using EmployeeManagement.API.Data;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace EmployeeManagement.Tests;

public class AuthServiceTests
{
    private AuthService CreateService()
    {
        var connection = new SqliteConnection("DataSource=:memory:");
        connection.Open();
        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(connection).Options;
        var context = new AppDbContext(options);
        context.Database.EnsureCreated();
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Jwt:Key"] = "ThisIsASuperSecretKeyForAssessment3MustBeAtLeast32CharsLong123456",
            ["Jwt:Issuer"] = "EmployeeManagement",
            ["Jwt:Audience"] = "EmployeeManagementUsers",
            ["Jwt:ExpiryMinutes"] = "60"
        }).Build();
        // Keep connection alive via context - don't dispose here, test will dispose via GC
        return new AuthService(context, config);
    }

    [Fact]
    public void Login_Valid_ReturnsToken()
    {
        var s = CreateService();
        var token = s.Login("admin", "admin123");
        Assert.NotNull(token);
        Assert.True(token.Length > 20);
    }

    [Theory]
    [InlineData("admin", "wrong")]
    [InlineData("wrong", "admin123")]
    [InlineData("", "")]
    public void Login_Invalid_ReturnsNull(string u, string p)
    {
        var s = CreateService();
        Assert.Null(s.Login(u, p));
    }
}