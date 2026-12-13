using System.Threading.Tasks;
using AdaskoTheBeAsT.Dapper.GraphQL.Contexts;
using AdaskoTheBeAsT.Dapper.GraphQL.Sqlite.Extensions;
using AdaskoTheBeAsT.Dapper.GraphQL.TestHelpers;
using AwesomeAssertions;
using Xunit;

namespace AdaskoTheBeAsT.Dapper.GraphQL.Sqlite.Test;

public class SqlInsertContextSqliteExtensionsTests
{
    [Fact(DisplayName = "ExecuteWithSqliteIdentity appends last_insert_rowid query and returns identity")]
    public void ExecuteWithSqliteIdentityReturnsIdentity()
    {
        var context = new SqlInsertContext("Foo", new { Id = 1 });
        using var connection = new FakeScalarDbConnection(scalarResult: 21);

        var id = context.ExecuteWithSqliteIdentity(connection);

        id.Should().Be(21);
        connection.LastCommandText.Should().Contain("INSERT INTO Foo");
        connection.LastCommandText.Should().Contain("SELECT last_insert_rowid();");
    }

    [Fact(DisplayName = "ExecuteWithSqliteIdentityAsync appends last_insert_rowid query and returns identity")]
    public async Task ExecuteWithSqliteIdentityAsyncReturnsIdentityAsync()
    {
        var context = new SqlInsertContext("Foo", new { Id = 1 });
        await using var connection = new FakeScalarDbConnection(scalarResult: 22);

        var id = await context.ExecuteWithSqliteIdentityAsync(connection);

        id.Should().Be(22);
        connection.LastCommandText.Should().Contain("INSERT INTO Foo");
        connection.LastCommandText.Should().Contain("SELECT last_insert_rowid();");
    }
}
