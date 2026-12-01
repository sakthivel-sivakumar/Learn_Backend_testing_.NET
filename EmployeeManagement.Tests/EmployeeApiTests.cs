using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using EmployeeManagement.API.Data;
using EmployeeManagement.API.DTOs;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
namespace EmployeeManagement.Tests;
public class CustomWebApplicationFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(Microsoft.AspNetCore.Hosting.IWebHostBuilder builder)
    {
        builder.ConfigureServices(services =>
        {
            var descriptor = services.SingleOrDefault(d => d.ServiceType == typeof(DbContextOptions<AppDbContext>));
            if (descriptor != null) services.Remove(descriptor);
            var connection = new SqliteConnection("DataSource=:memory:");
            connection.Open();
            services.AddDbContext<AppDbContext>(o => o.UseSqlite(connection));
            var sp = services.BuildServiceProvider();
            using var scope = sp.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            db.Database.EnsureCreated();
        });
    }
}
public class EmployeeApiTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly HttpClient _client;
    public EmployeeApiTests(CustomWebApplicationFactory factory) => _client = factory.CreateClient();
    private async Task<string> GetTokenAsync() { var login = new { Username = "admin", Password = "admin123" }; var content = new StringContent(JsonSerializer.Serialize(login), Encoding.UTF8, "application/json"); var resp = await _client.PostAsync("/api/auth/login", content); var json = await resp.Content.ReadAsStringAsync(); using var doc = JsonDocument.Parse(json); return doc.RootElement.GetProperty("token").GetString()!; }
    private async Task<HttpClient> GetAuthClientAsync() { var token = await GetTokenAsync(); _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token); return _client; }
    [Fact] public async Task Login_Valid_ReturnsToken() { var resp = await _client.PostAsJsonAsync("/api/auth/login", new LoginDto { Username = "admin", Password = "admin123" }); Assert.Equal(HttpStatusCode.OK, resp.StatusCode); Assert.Contains("token", await resp.Content.ReadAsStringAsync()); }
    [Fact] public async Task Login_Invalid_ReturnsUnauthorized() { var resp = await _client.PostAsJsonAsync("/api/auth/login", new LoginDto { Username = "admin", Password = "wrong" }); Assert.Equal(HttpStatusCode.Unauthorized, resp.StatusCode); }
    [Fact] public async Task GetEmployees_WithoutToken_Returns401() { var client = new CustomWebApplicationFactory().CreateClient(); Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/employees")).StatusCode); }
    [Fact] public async Task GetEmployees_WithToken_Returns200() { var client = await GetAuthClientAsync(); var resp = await client.GetAsync("/api/employees"); Assert.Equal(HttpStatusCode.OK, resp.StatusCode); Assert.Contains("Sakthi", await resp.Content.ReadAsStringAsync()); }
    [Fact] public async Task PostEmployee_WithToken_Returns201() { var client = await GetAuthClientAsync(); var dto = new CreateEmployeeDto { Name = "ApiTest", Email = $"apitest{Guid.NewGuid()}@test.com", Salary = 30000, Department = "IT" }; Assert.Equal(HttpStatusCode.Created, (await client.PostAsJsonAsync("/api/employees", dto)).StatusCode); }
    [Fact] public async Task PostEmployee_Invalid_Returns400() { var client = await GetAuthClientAsync(); var dto = new CreateEmployeeDto { Name = "", Email = "not-an-email", Salary = -5, Department = "" }; Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync("/api/employees", dto)).StatusCode); }
}
