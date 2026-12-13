using System;
using System.Data;
using System.Threading.Tasks;
using AdaskoTheBeAsT.Dapper.GraphQL.PostgreSql.Extensions;
using AdaskoTheBeAsT.Dapper.GraphQL.TestHelpers;
using AwesomeAssertions;
using Moq;
using Xunit;

namespace AdaskoTheBeAsT.Dapper.GraphQL.PostgreSql.Test;

public class PostgreSqlIdentityTests
{
    [Fact(DisplayName = "NextIdentity throws for non-member expression")]
    public void NextIdentityThrowsForNonMemberExpression()
    {
        var connection = new Mock<IDbConnection>(MockBehavior.Strict).Object;

        var act = () => PostgreSqlIdentity.NextIdentity<Entity, int>(connection, e => e.Id + 1);

        act.Should().Throw<NotSupportedException>();
    }

    [Fact(DisplayName = "NextIdentityAsync throws for non-member expression")]
    public Task NextIdentityAsyncThrowsForNonMemberExpressionAsync()
    {
        var connection = new Mock<IDbConnection>(MockBehavior.Strict).Object;

        Func<Task<int>> act = () => PostgreSqlIdentity.NextIdentityAsync<Entity, int>(connection, e => e.Id + 1);

        return act.Should().ThrowAsync<NotSupportedException>();
    }

    [Fact(DisplayName = "NextIdentity queries nextval for entity sequence")]
    public void NextIdentityReturnsNextValue()
    {
        using var connection = new FakeScalarDbConnection(scalarResult: 7);

        var id = PostgreSqlIdentity.NextIdentity<Entity, int>(connection, e => e.Id);

        id.Should().Be(7);
        connection.LastCommandText.Should().Contain("SELECT nextval(pg_get_serial_sequence('entity', 'id'));");
    }

    [Fact(DisplayName = "NextIdentityAsync queries nextval for entity sequence")]
    public async Task NextIdentityAsyncReturnsNextValueAsync()
    {
        await using var connection = new FakeScalarDbConnection(scalarResult: 8);

        var id = await PostgreSqlIdentity.NextIdentityAsync<Entity, int>(connection, e => e.Id);

        id.Should().Be(8);
        connection.LastCommandText.Should().Contain("SELECT nextval(pg_get_serial_sequence('entity', 'id'));");
    }

    public class Entity
    {
        public int Id { get; set; }
    }
}
