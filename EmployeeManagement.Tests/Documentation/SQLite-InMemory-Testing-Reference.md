# Topic 19 – SQLite In-Memory Database and EF Core Testing

## 1. Objective

Use a real SQLite in-memory database to test EF Core database operations without connecting to a permanent database.

This approach helps verify that application services interact correctly with EF Core and a relational database.

## 2. Mocking vs SQLite In-Memory

| Mocking | SQLite In-Memory |
|---|---|
| Uses fake dependencies | Uses a real SQLite database |
| Does not execute actual SQL | Executes actual database operations |
| Tests isolated business logic | Tests EF Core database interaction |
| Useful for service and controller unit tests | Useful for database integration tests |

**Remember:**
- Mock = Test application logic independently.
- SQLite = Test actual database operations.

## 3. Creating an In-Memory SQLite Database

```csharp
var connection = new SqliteConnection("DataSource=:memory:");
connection.Open();

var options = new DbContextOptionsBuilder<AppDbContext>()
    .UseSqlite(connection)
    .Options;

var context = new AppDbContext(options);

context.Database.EnsureCreated();
```

### Explanation

- `DataSource=:memory:` – Configures SQLite to use an in-memory database.
- `Open()` – Opens the connection and creates the temporary database.
- `UseSqlite(connection)` – Configures EF Core to use SQLite.
- `AppDbContext` – Creates the actual EF Core context.
- `EnsureCreated()` – Creates the database schema from the EF Core model.

**Important:** The connection must remain open while the test uses the database. Closing it destroys the in-memory database.

## 4. Testing Database Operations

Example: Adding an employee.

```csharp
[Fact]
public async Task AddEmployee_SavesToDatabase()
{
    var connection = new SqliteConnection("DataSource=:memory:");
    await connection.OpenAsync();

    using (connection)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;

        using var context = new AppDbContext(options);

        await context.Database.EnsureCreatedAsync();

        var logger = new LoggerFactory()
            .CreateLogger<EmployeeService>();

        var service = new EmployeeService(context, logger);

        var dto = new CreateEmployeeDto
        {
            Name = "Test Employee",
            Email = "testemployee@test.com",
            Salary = 45000,
            Department = "IT"
        };

        var result = await service.AddAsync(dto);

        Assert.NotNull(result);
        Assert.True(result.Id > 0);

        var savedEmployee = await context.Employees
            .FirstOrDefaultAsync(e => e.Email == dto.Email);

        Assert.NotNull(savedEmployee);
        Assert.Equal("Test Employee", savedEmployee.Name);
    }
}
```

This test verifies that:
1. The service accepts the employee details.
2. EF Core inserts the employee into SQLite.
3. The database generates an employee ID.
4. The saved employee can be retrieved from the database.

## 5. Database Isolation

### Fresh database per test

Creating a new SQLite connection with `DataSource=:memory:` for each test gives each test its own database.

Advantages:
- Independent test execution.
- No unwanted data sharing.
- Easier test maintenance.

The `CreateFreshService()` method in `EmployeeServiceTests` demonstrates this approach.

### Shared database using xUnit fixtures

A fixture can maintain one SQLite connection and share it between test classes.

Example:

```csharp
[CollectionDefinition("Database Collection")]
public class DatabaseCollection
    : ICollectionFixture<SqliteTestFixture>
{
}
```

A test class receives the fixture through constructor injection:

```csharp
[Collection("Database Collection")]
public class EmployeeDatabaseTests
{
    private readonly SqliteTestFixture _fixture;

    public EmployeeDatabaseTests(SqliteTestFixture fixture)
    {
        _fixture = fixture;
    }
}
```

Use shared fixtures when multiple test classes need the same database setup. Be careful about shared data and test isolation.

## 6. EnsureCreated() vs Migrations

| EnsureCreated() | Migrations |
|---|---|
| Creates schema directly from the EF Core model | Applies migration history |
| Useful for temporary test databases | Useful for managing application schema changes |
| Does not execute migrations | Executes migration operations |

Do not combine `EnsureCreated()` and migrations on the same database. For migration testing, use a database initialized through migrations.

## 7. Limitations of SQLite Testing

SQLite is a relational database, but it does not behave identically to SQL Server.

Potential differences include:
- SQL syntax and provider-specific functions.
- Data types and database-specific behavior.
- String comparisons and sorting.
- Provider-specific query translation.

For SQL Server-specific behavior, use a SQL Server test database or TestContainers.

## 8. When to Use What?

| Testing requirement | Recommended approach |
|---|---|
| Controller unit testing | Moq |
| Business logic with mocked dependencies | Moq |
| EF Core query testing | SQLite |
| Insert, update and delete testing | SQLite |
| HTTP endpoint testing | WebApplicationFactory |
| SQL Server-specific database testing | SQL Server / TestContainers |

## 9. Key Takeaways

1. SQLite in-memory provides a temporary relational database for testing.
2. Keep the SQLite connection open throughout the test.
3. Configure EF Core using `UseSqlite()`.
4. Use `EnsureCreated()` to create the test schema.
5. Prefer a fresh database per test when independent state is required.
6. Use fixtures when sharing database setup is genuinely useful.
7. SQLite tests do not guarantee identical behavior on SQL Server.

## 10. Official References

- [EF Core – Testing Without Your Production Database System](https://learn.microsoft.com/en-us/ef/core/testing/testing-without-the-database)
- [EF Core – Choosing a Testing Strategy](https://learn.microsoft.com/en-us/ef/core/testing/choosing-a-testing-strategy)
- [EF Core – Create and Drop APIs](https://learn.microsoft.com/en-us/ef/core/managing-schemas/ensure-created)