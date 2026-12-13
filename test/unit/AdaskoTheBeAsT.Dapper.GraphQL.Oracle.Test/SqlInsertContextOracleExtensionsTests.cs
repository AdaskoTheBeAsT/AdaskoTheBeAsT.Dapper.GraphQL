using System;
using System.Data;
using System.Threading.Tasks;
using AdaskoTheBeAsT.Dapper.GraphQL.Contexts;
using AdaskoTheBeAsT.Dapper.GraphQL.Oracle.Extensions;
using AdaskoTheBeAsT.Dapper.GraphQL.TestHelpers;
using AwesomeAssertions;
using Moq;
using Xunit;

namespace AdaskoTheBeAsT.Dapper.GraphQL.Oracle.Test;

public class SqlInsertContextOracleExtensionsTests
{
    [Fact(DisplayName = "ExecuteWithOracleIdentity throws for non-member expression")]
    public void ExecuteWithOracleIdentityThrowsForNonMemberExpression()
    {
        var context = new SqlInsertContext<Entity>(nameof(Entity), new Entity());
        var connection = new Mock<IDbConnection>(MockBehavior.Strict).Object;

        var act = () => context.ExecuteWithOracleIdentity<Entity, int>(connection, e => e.Id + 1);

        act.Should().Throw<NotSupportedException>();
    }

    [Fact(DisplayName = "ExecuteWithOracleIdentityAsync throws for non-member expression")]
    public Task ExecuteWithOracleIdentityAsyncThrowsForNonMemberExpressionAsync()
    {
        var context = new SqlInsertContext<Entity>(nameof(Entity), new Entity());
        var connection = new Mock<IDbConnection>(MockBehavior.Strict).Object;

        Func<Task<int>> act = () => context.ExecuteWithOracleIdentityAsync<Entity, int>(connection, e => e.Id + 1);

        return act.Should().ThrowAsync<NotSupportedException>();
    }

    [Fact(DisplayName = "ExecuteWithOracleIdentity appends CURRVAL query and returns identity")]
    public void ExecuteWithOracleIdentityReturnsIdentity()
    {
        var context = new SqlInsertContext<Entity>(nameof(Entity), new Entity { Id = 1 });
        using var connection = new FakeScalarDbConnection(scalarResult: 42);

        var id = context.ExecuteWithOracleIdentity(connection, e => e.Id);

        id.Should().Be(42);
        connection.LastCommandText.Should().Contain("INSERT INTO Entity");
        connection.LastCommandText.Should().Contain("SELECT ENTITY_ID_SEQ.CURRVAL FROM DUAL");
    }

    [Fact(DisplayName = "ExecuteWithOracleIdentityAsync appends CURRVAL query and returns identity")]
    public async Task ExecuteWithOracleIdentityAsyncReturnsIdentityAsync()
    {
        var context = new SqlInsertContext<Entity>(nameof(Entity), new Entity { Id = 1 });
        await using var connection = new FakeScalarDbConnection(scalarResult: 99);

        var id = await context.ExecuteWithOracleIdentityAsync(connection, e => e.Id);

        id.Should().Be(99);
        connection.LastCommandText.Should().Contain("INSERT INTO Entity");
        connection.LastCommandText.Should().Contain("SELECT ENTITY_ID_SEQ.CURRVAL FROM DUAL");
    }

    public class Entity
    {
        public int Id { get; set; }
    }
}
