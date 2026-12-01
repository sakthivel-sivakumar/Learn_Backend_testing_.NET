using Xunit;

namespace EmployeeManagement.Tests.Helpers;

[CollectionDefinition("Database Collection")]
public class DatabaseCollection
    : ICollectionFixture<SqliteTestFixture>
{
}