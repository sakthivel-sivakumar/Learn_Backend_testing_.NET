using EmployeeManagement.Tests.Helpers;
using Microsoft.EntityFrameworkCore;
using Xunit;
namespace EmployeeManagement.Tests.Helpers;

[Collection("Database Collection")]
public class EmployeeFixtureTests
{
    private readonly SqliteTestFixture _fixture;

    public EmployeeFixtureTests(SqliteTestFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public void Database_IsCreated()
    {
        Assert.True(_fixture.Context.Database.CanConnect());
    }

    [Fact]
    public void CreateFreshContext_ReturnsContext()
    {
        using var context = _fixture.CreateFreshContext();

        Assert.NotNull(context);
        Assert.True(context.Database.CanConnect());
    }
}