using EmployeeManagement.API.DTOs;
using EmployeeManagement.API.Services;
using EmployeeManagement.API.Data;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace EmployeeManagement.Tests;

public class EmployeeServiceTests
{
    // NEW: Each test gets a FRESH in-memory DB - No interference
    private (EmployeeService Service, SqliteConnection Connection) CreateFreshService()
    {
        var connection = new SqliteConnection("DataSource=:memory:");
        connection.Open();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;
        var context = new AppDbContext(options);
        context.Database.EnsureCreated();
        var logger = new LoggerFactory().CreateLogger<EmployeeService>();
        var service = new EmployeeService(context, logger);
        return (service, connection);
    }

    [Fact]
    public async Task GetAll_ReturnsSeededEmployees()
    {
        var (s, conn) = CreateFreshService();
        using (conn)
        {
            var r = await s.GetAllAsync();
            Assert.NotNull(r);
            Assert.True(r.Count >= 2);
            // FIX: Check by Email, not Name - Name can be updated by other tests
            Assert.Contains(r, e => e.Email == "sakthi@test.com");
        }
    }

    [Fact]
    public async Task GetById_ValidId_ReturnsEmployee()
    {
        var (s, conn) = CreateFreshService();
        using (conn)
        {
            var r = await s.GetByIdAsync(1);
            Assert.NotNull(r);
            Assert.Equal("Sakthi", r.Name);
        }
    }

    [Fact]
    public async Task GetById_InvalidId_ReturnsNull()
    {
        var (s, conn) = CreateFreshService();
        using (conn) { Assert.Null(await s.GetByIdAsync(999)); }
    }

    [Fact]
    public async Task GetById_NegativeId_Throws()
    {
        var (s, conn) = CreateFreshService();
        using (conn) { await Assert.ThrowsAsync<ArgumentException>(() => s.GetByIdAsync(-1)); }
    }

    [Fact]
    public async Task Add_ValidDto_SavesToDb()
    {
        var (s, conn) = CreateFreshService();
        using (conn)
        {
            var dto = new CreateEmployeeDto { Name = "Test User", Email = "testunique1@test.com", Salary = 45000, Department = "IT" };
            var r = await s.AddAsync(dto);
            Assert.NotNull(r);
            Assert.True(r.Id > 0);
            Assert.Equal("Test User", r.Name);
        }
    }

    [Theory]
    [InlineData(-100)]
    [InlineData(2000000)]
    public async Task Add_InvalidSalary_Throws(decimal salary)
    {
        var (s, conn) = CreateFreshService();
        using (conn)
        {
            var dto = new CreateEmployeeDto { Name = "Test", Email = $"bad{Guid.NewGuid()}@test.com", Salary = salary, Department = "IT" };
            await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => s.AddAsync(dto));
        }
    }

    [Fact]
    public async Task Add_NullDto_Throws()
    {
        var (s, conn) = CreateFreshService();
        using (conn) { await Assert.ThrowsAsync<ArgumentNullException>(() => s.AddAsync(null!)); }
    }

    [Fact]
    public async Task Add_DuplicateEmail_Throws()
    {
        var (s, conn) = CreateFreshService();
        using (conn)
        {
            var dto = new CreateEmployeeDto { Name = "Dup", Email = "sakthi@test.com", Salary = 50000, Department = "IT" };
            await Assert.ThrowsAsync<InvalidOperationException>(() => s.AddAsync(dto));
        }
    }

    [Fact]
    public async Task Update_ValidId_Updates()
    {
        var (s, conn) = CreateFreshService();
        using (conn)
        {
            var dto = new UpdateEmployeeDto { Name = "Sakthi Updated", Email = "sakthi@test.com", Salary = 55000, Department = "IT" };
            var r = await s.UpdateAsync(1, dto);
            Assert.NotNull(r);
            Assert.Equal("Sakthi Updated", r.Name);
        }
    }

    [Fact]
    public async Task Update_InvalidId_ReturnsNull()
    {
        var (s, conn) = CreateFreshService();
        using (conn)
        {
            var dto = new UpdateEmployeeDto { Name = "X", Email = "x@test.com", Salary = 1000, Department = "IT" };
            Assert.Null(await s.UpdateAsync(999, dto));
        }
    }

    [Fact]
    public async Task Delete_ValidId_ReturnsTrue()
    {
        var (s, conn) = CreateFreshService();
        using (conn)
        {
            var added = await s.AddAsync(new CreateEmployeeDto { Name = "ToDelete", Email = $"del{Guid.NewGuid()}@test.com", Salary = 1000, Department = "IT" });
            Assert.True(await s.DeleteAsync(added.Id));
            Assert.Null(await s.GetByIdAsync(added.Id));
        }
    }

    [Fact]
    public async Task Delete_InvalidId_ReturnsFalse()
    {
        var (s, conn) = CreateFreshService();
        using (conn) { Assert.False(await s.DeleteAsync(9999)); }
    }

    [Fact]
    public async Task GetById_ValidId_VerifiesEmployeeDetails()
    {
        // Arrange
        var (service, connection) = CreateFreshService();

        using (connection)
        {
            // Act
            var result = await service.GetByIdAsync(1);

            // Assert
            Assert.NotNull(result);
            Assert.Equal("Sakthi", result.Name);
            Assert.NotEqual("Alice", result.Name);
            Assert.True(result.Salary > 0);
            Assert.False(result.Salary < 0);
        }
    }

    [Fact]
    public async Task Add_DuplicateEmailWithDifferentCaseAndSpaces_Throws()
    {
        // Arrange
        var (service, connection) = CreateFreshService();

        using (connection)
        {
            var dto = new CreateEmployeeDto
            {
                Name = "Duplicate User",
                Email = " SAKTHI@test.com ",
                Salary = 50000,
                Department = "IT"
            };

            // Act & Assert
            await Assert.ThrowsAsync<InvalidOperationException>(
                () => service.AddAsync(dto));
        }
    }
}