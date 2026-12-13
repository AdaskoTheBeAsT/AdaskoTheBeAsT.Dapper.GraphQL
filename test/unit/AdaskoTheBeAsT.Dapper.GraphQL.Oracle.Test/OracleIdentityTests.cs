using System;
using System.Data;
using System.Threading.Tasks;
using AdaskoTheBeAsT.Dapper.GraphQL.Oracle.Extensions;
using AdaskoTheBeAsT.Dapper.GraphQL.TestHelpers;
using AwesomeAssertions;
using Moq;
using Xunit;

namespace AdaskoTheBeAsT.Dapper.GraphQL.Oracle.Test;

public class OracleIdentityTests
{
    [Fact(DisplayName = "NextIdentity throws for non-member expression")]
    public void NextIdentityThrowsForNonMemberExpression()
    {
        var connection = new Mock<IDbConnection>(MockBehavior.Strict).Object;

        var act = () => OracleIdentity.NextIdentity<Entity, int>(connection, e => e.Id + 1);

        act.Should().Throw<NotSupportedException>();
    }

    [Fact(DisplayName = "NextIdentityAsync throws for non-member expression")]
    public Task NextIdentityAsyncThrowsForNonMemberExpressionAsync()
    {
        var connection = new Mock<IDbConnection>(MockBehavior.Strict).Object;

        Func<Task<int>> act = () => OracleIdentity.NextIdentityAsync<Entity, int>(connection, e => e.Id + 1);

        return act.Should().ThrowAsync<NotSupportedException>();
    }

    [Fact(DisplayName = "NextIdentity queries NEXTVAL for entity sequence")]
    public void NextIdentityReturnsNextValue()
    {
        using var connection = new FakeScalarDbConnection(scalarResult: 15);

        var id = OracleIdentity.NextIdentity<Entity, int>(connection, e => e.Id);

        id.Should().Be(15);
        connection.LastCommandText.Should().Be("SELECT ENTITY_ID_SEQ.NEXTVAL FROM DUAL");
    }

    [Fact(DisplayName = "NextIdentityAsync queries NEXTVAL for entity sequence")]
    public async Task NextIdentityAsyncReturnsNextValueAsync()
    {
        await using var connection = new FakeScalarDbConnection(scalarResult: 16);

        var id = await OracleIdentity.NextIdentityAsync<Entity, int>(connection, e => e.Id);

        id.Should().Be(16);
        connection.LastCommandText.Should().Be("SELECT ENTITY_ID_SEQ.NEXTVAL FROM DUAL");
    }

    public class Entity
    {
        public int Id { get; set; }
    }
}
