
using EmployeeManagement.API.Services;
using EmployeeManagement.API.Data;
using EmployeeManagement.API.Models;
using Microsoft.AspNetCore.Identity;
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

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;

        var context = new AppDbContext(options);
        context.Database.EnsureCreated();

        var passwordHasher = new PasswordHasher<User>();

        var admin = new User
        {
            Username = "admin",
            Role = "Admin"
        };

        admin.PasswordHash = passwordHasher.HashPassword(
            admin, "admin123");

        context.Users.Add(admin);
        context.SaveChanges();

        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:Key"] = "ThisIsASuperSecretKeyForAssessment3MustBeAtLeast32CharsLong123456",
                ["Jwt:Issuer"] = "EmployeeManagement",
                ["Jwt:Audience"] = "EmployeeManagementUsers",
                ["Jwt:ExpiryMinutes"] = "60"
            })
            .Build();

        return new AuthService(context, config, passwordHasher);
    }

    [Fact]
    public void Login_Valid_ReturnsToken()
    {
        var service = CreateService();

        var token = service.Login("admin", "admin123");

        Assert.NotNull(token);
        Assert.True(token.Length > 20);
    }

    [Theory]
    [InlineData("admin", "wrong")]
    [InlineData("wrong", "admin123")]
    [InlineData("", "")]
    public void Login_Invalid_ReturnsNull(string u, string p)
    {
        var service = CreateService();

        Assert.Null(service.Login(u, p));
    }
}
