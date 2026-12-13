using System;
using System.Data;
using System.Threading.Tasks;
using AdaskoTheBeAsT.Dapper.GraphQL.Contexts;
using AdaskoTheBeAsT.Dapper.GraphQL.PostgreSql.Extensions;
using AdaskoTheBeAsT.Dapper.GraphQL.TestHelpers;
using AwesomeAssertions;
using Moq;
using Xunit;

namespace AdaskoTheBeAsT.Dapper.GraphQL.PostgreSql.Test;

public class SqlInsertContextPostgreSqlExtensionsTests
{
    [Fact(DisplayName = "ExecuteWithPostgreSqlIdentity throws for non-member expression")]
    public void ExecuteWithPostgreSqlIdentityThrowsForNonMemberExpression()
    {
        var context = new SqlInsertContext<Entity>(nameof(Entity), new Entity());
        var connection = new Mock<IDbConnection>(MockBehavior.Strict).Object;

        var act = () => context.ExecuteWithPostgreSqlIdentity<Entity, int>(connection, e => e.Id + 1);

        act.Should().Throw<NotSupportedException>();
    }

    [Fact(DisplayName = "ExecuteWithPostgreSqlIdentityAsync throws for non-member expression")]
    public Task ExecuteWithPostgreSqlIdentityAsyncThrowsForNonMemberExpressionAsync()
    {
        var context = new SqlInsertContext<Entity>(nameof(Entity), new Entity());
        var connection = new Mock<IDbConnection>(MockBehavior.Strict).Object;

        Func<Task<int>> act = () => context.ExecuteWithPostgreSqlIdentityAsync<Entity, int>(connection, e => e.Id + 1);

        return act.Should().ThrowAsync<NotSupportedException>();
    }

    [Fact(DisplayName = "ExecuteWithPostgreSqlIdentity appends currval query and returns identity")]
    public void ExecuteWithPostgreSqlIdentityReturnsIdentity()
    {
        var context = new SqlInsertContext<Entity>(nameof(Entity), new Entity { Id = 1 });
        using var connection = new FakeScalarDbConnection(scalarResult: 42);

        var id = context.ExecuteWithPostgreSqlIdentity(connection, e => e.Id);

        id.Should().Be(42);
        connection.LastCommandText.Should().Contain("INSERT INTO Entity");
        connection.LastCommandText.Should().Contain("SELECT currval(pg_get_serial_sequence('entity', 'id'));");
    }

    [Fact(DisplayName = "ExecuteWithPostgreSqlIdentityAsync appends currval query and returns identity")]
    public async Task ExecuteWithPostgreSqlIdentityAsyncReturnsIdentityAsync()
    {
        var context = new SqlInsertContext<Entity>(nameof(Entity), new Entity { Id = 1 });
        await using var connection = new FakeScalarDbConnection(scalarResult: 99);

        var id = await context.ExecuteWithPostgreSqlIdentityAsync(connection, e => e.Id);

        id.Should().Be(99);
        connection.LastCommandText.Should().Contain("INSERT INTO Entity");
        connection.LastCommandText.Should().Contain("SELECT currval(pg_get_serial_sequence('entity', 'id'));");
    }

    public class Entity
    {
        public int Id { get; set; }
    }
}
