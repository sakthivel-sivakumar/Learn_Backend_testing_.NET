using EmployeeManagement.API.Data;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
namespace EmployeeManagement.Tests.Helpers;
public class SqliteTestFixture : IDisposable
{
    public AppDbContext Context { get; private set; }
    private readonly SqliteConnection _connection;
    public SqliteTestFixture()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();
        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_connection).Options;
        Context = new AppDbContext(options);
        Context.Database.EnsureCreated();
    }
    public AppDbContext CreateFreshContext() {
        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_connection).Options;
        return new AppDbContext(options);
    }
    public ILogger<T> CreateLogger<T>() => new LoggerFactory().CreateLogger<T>();

    public void Dispose() {
        Context.Dispose(); _connection.Close(); _connection.Dispose();
    }
}
