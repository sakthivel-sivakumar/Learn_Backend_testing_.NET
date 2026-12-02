
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.IdentityModel.Tokens.Jwt;
using EmployeeManagement.API.Data;
using EmployeeManagement.API.DTOs;

using Microsoft.Extensions.DependencyInjection.Extensions;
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
            // Remove existing database registrations
            services.RemoveAll<AppDbContext>();
            services.RemoveAll<DbContextOptions<AppDbContext>>();

            // Create shared in-memory SQLite connection
            services.AddSingleton<SqliteConnection>(_ =>
            {
                var connection = new SqliteConnection("DataSource=:memory:");
                connection.Open();
                return connection;
            });

            // Configure EF Core
            services.AddDbContext<AppDbContext>((provider, options) =>
            {
                var connection = provider.GetRequiredService<SqliteConnection>();
                options.UseSqlite(connection);
            });
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);

        if (disposing)
            _connection?.Dispose();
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

        var employees = await response.Content.ReadFromJsonAsync<List<EmployeeDto>>();

        Assert.NotNull(employees);
        Assert.NotEmpty(employees);
        Assert.Contains(employees, e => e.Name == "Sakthi");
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

    [Fact]
    public async Task GetEmployeeById_WithToken_ReturnsEmployee()
    {
        // Arrange
        var client = await GetAuthClientAsync();

        // Get an existing employee ID
        var listResponse = await client.GetAsync("/api/employees");
        var employees = await listResponse.Content
            .ReadFromJsonAsync<List<EmployeeDto>>();

        Assert.NotNull(employees);
        Assert.NotEmpty(employees);

        var employeeId = employees[0].Id;

        // Act
        var response = await client.GetAsync(
            $"/api/employees/{employeeId}");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var employee = await response.Content
            .ReadFromJsonAsync<EmployeeDto>();

        Assert.NotNull(employee);
        Assert.Equal(employeeId, employee.Id);
    }

    [Fact]
    public async Task PutEmployee_WithToken_Returns200()
    {
        // Arrange
        var client = await GetAuthClientAsync();

        var listResponse = await client.GetAsync("/api/employees");
        var employees = await listResponse.Content
            .ReadFromJsonAsync<List<EmployeeDto>>();

        Assert.NotNull(employees);
        Assert.NotEmpty(employees);

        var employeeId = employees[0].Id;

        var updateEmployee = new UpdateEmployeeDto
        {
            Name = "UpdatedEmployee",
            Email = employees[0].Email,
            Salary = 45000,
            Department = "HR"
        };

        // Act
        var response = await client.PutAsJsonAsync(
            $"/api/employees/{employeeId}",
            updateEmployee);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task DeleteEmployee_WithToken_Returns204()
    {
        // Arrange
        var client = await GetAuthClientAsync();

        var createEmployee = new CreateEmployeeDto
        {
            Name = "DeleteTest",
            Email = $"delete{Guid.NewGuid()}@test.com",
            Salary = 30000,
            Department = "IT"
        };

        var createResponse = await client.PostAsJsonAsync(
            "/api/employees",
            createEmployee);

        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);

        var createdEmployee = await createResponse.Content
            .ReadFromJsonAsync<EmployeeDto>();

        Assert.NotNull(createdEmployee);

        // Act
        var response = await client.DeleteAsync(
            $"/api/employees/{createdEmployee.Id}");

        // Assert
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }
}
