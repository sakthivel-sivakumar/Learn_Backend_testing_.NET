using Xunit;

namespace EmployeeManagement.Tests.Helpers;

[Collection("Database Collection")]
public class EmployeeDatabaseTests
{
    private readonly SqliteTestFixture _fixture;

    public EmployeeDatabaseTests(SqliteTestFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public void SharedDatabase_CanConnect()
    {
        Assert.True(_fixture.Context.Database.CanConnect());
    }
}