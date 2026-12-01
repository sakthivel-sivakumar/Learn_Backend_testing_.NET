
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.IdentityModel.Tokens.Jwt;
using EmployeeManagement.API.Data;
using EmployeeManagement.API.DTOs;

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;



namespace EmployeeManagement.Tests;

public class CustomWebApplicationFactory : WebApplicationFactory<Program>
{
    private SqliteConnection? _connection;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // Provide a valid JWT key specifically for integration tests.
      
            builder.UseSetting(
                            "Jwt:Key",
                            "IntegrationTestSigningKeyMustBeAtLeast32CharactersLong!");

            builder.UseSetting("Jwt:Issuer", "EmployeeManagement");
            builder.UseSetting("Jwt:Audience", "EmployeeManagementUsers");
            builder.UseSetting("Jwt:ExpiryMinutes", "60");
     

        builder.ConfigureServices(services =>
        {
            // Remove the existing database configuration.
            var descriptor = services.SingleOrDefault(
                d => d.ServiceType == typeof(DbContextOptions<AppDbContext>));

            if (descriptor != null)
            {
                services.Remove(descriptor);
            }

            // Configure SQLite in-memory database.
            _connection = new SqliteConnection("DataSource=:memory:");
            _connection.Open();

            services.AddDbContext<AppDbContext>(options =>
                options.UseSqlite(_connection));

            // Create the test database.
            using var serviceProvider = services.BuildServiceProvider();
            using var scope = serviceProvider.CreateScope();

            var db = scope.ServiceProvider
                .GetRequiredService<AppDbContext>();

            db.Database.EnsureCreated();

            services.PostConfigure<JwtBearerOptions>(
    JwtBearerDefaults.AuthenticationScheme,
    options =>
    {
        options.Events ??= new JwtBearerEvents();

        options.Events.OnAuthenticationFailed = context =>
        {
            Console.WriteLine(
                $"JWT AUTH FAILED: {context.Exception}");

            return Task.CompletedTask;
        };
    });
        });
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _connection?.Dispose();
        }

        base.Dispose(disposing);
    }
}

public class EmployeeApiTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly HttpClient _client;

    public EmployeeApiTests(CustomWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

    // Obtain JWT token for authenticated requests.
    private async Task<string> GetTokenAsync()
    {
        var login = new
        {
            Username = "admin",
            Password = "admin123"
        };

        var response = await _client.PostAsJsonAsync(
            "/api/auth/login", login);

        var responseBody = await response.Content.ReadAsStringAsync();

        if (!response.IsSuccessStatusCode)
        {
            throw new Exception(
                $"Login failed. Status: {response.StatusCode}. " +
                $"Response: {responseBody}");
        }

        using var document = JsonDocument.Parse(responseBody);

        var token = document.RootElement
            .GetProperty("token")
            .GetString()!;

        // Temporary diagnostic
        var handler = new JwtSecurityTokenHandler();
        var jwt = handler.ReadJwtToken(token);

        Console.WriteLine($"JWT Issuer: {jwt.Issuer}");
        Console.WriteLine($"JWT Audience: {string.Join(", ", jwt.Audiences)}");
        Console.WriteLine($"JWT Expiry: {jwt.ValidTo:O}");

        return token;
    }

    // Create an authenticated HTTP client.
    private async Task<HttpClient> GetAuthClientAsync()
    {
        var token = await GetTokenAsync();

        _client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", token);

        return _client;
    }

    // 1. Valid login.
    [Fact]
    public async Task Login_Valid_ReturnsToken()
    {
        var response = await _client.PostAsJsonAsync(
            "/api/auth/login",
            new LoginDto
            {
                Username = "admin",
                Password = "admin123"
            });

        var responseBody = await response.Content.ReadAsStringAsync();

        Assert.True(
            response.StatusCode == HttpStatusCode.OK,
            $"Status: {response.StatusCode}. Response: {responseBody}");

        Assert.Contains("token", responseBody);
    }

    // 2. Invalid login.
    [Fact]
    public async Task Login_Invalid_ReturnsUnauthorized()
    {
        var response = await _client.PostAsJsonAsync(
            "/api/auth/login",
            new LoginDto
            {
                Username = "admin",
                Password = "wrong"
            });

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);
    }

    // 3. Access without JWT.
    [Fact]
    public async Task GetEmployees_WithoutToken_Returns401()
    {
        using var factory = new CustomWebApplicationFactory();
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/api/employees");

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);
    }

    // 4. Access with valid JWT.
    [Fact]
    public async Task GetEmployees_WithToken_Returns200()
    {
        var client = await GetAuthClientAsync();

        var response = await client.GetAsync("/api/employees");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var responseBody = await response.Content.ReadAsStringAsync();

        Assert.Contains("Sakthi", responseBody);
    }

    // 5. Create employee with valid JWT.
    [Fact]
    public async Task PostEmployee_WithToken_Returns201()
    {
        var client = await GetAuthClientAsync();

        var employee = new CreateEmployeeDto
        {
            Name = "ApiTest",
            Email = $"apitest{Guid.NewGuid()}@test.com",
            Salary = 30000,
            Department = "IT"
        };

        var response = await client.PostAsJsonAsync(
            "/api/employees", employee);

        Assert.Equal(
            HttpStatusCode.Created,
            response.StatusCode);
    }

    // 6. Invalid employee data.
    [Fact]
    public async Task PostEmployee_Invalid_Returns400()
    {
        var client = await GetAuthClientAsync();

        var employee = new CreateEmployeeDto
        {
            Name = "",
            Email = "not-an-email",
            Salary = -5,
            Department = ""
        };

        var response = await client.PostAsJsonAsync(
            "/api/employees", employee);

        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);
    }
}
