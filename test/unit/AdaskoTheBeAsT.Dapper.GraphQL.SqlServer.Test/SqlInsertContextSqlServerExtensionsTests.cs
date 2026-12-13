using System;
using System.Data;
using System.Threading.Tasks;
using AdaskoTheBeAsT.Dapper.GraphQL.Contexts;
using AdaskoTheBeAsT.Dapper.GraphQL.SqlServer.Extensions;
using AdaskoTheBeAsT.Dapper.GraphQL.TestHelpers;
using AwesomeAssertions;
using Moq;
using Xunit;

namespace AdaskoTheBeAsT.Dapper.GraphQL.SqlServer.Test;

public class SqlInsertContextSqlServerExtensionsTests
{
    [Fact(DisplayName = "ExecuteWithSqlServerIdentity throws for unsupported identity type")]
    public void ExecuteWithSqlServerIdentityThrowsForUnsupportedType()
    {
        var context = new SqlInsertContext("Foo", new { Id = 1 });
        var connection = new Mock<IDbConnection>(MockBehavior.Strict).Object;

        var act = () => context.ExecuteWithSqlServerIdentity<Guid>(connection);

        act.Should().Throw<InvalidCastException>()
            .WithMessage("*is not supported in this SQL Server context*");
    }

    [Fact(DisplayName = "ExecuteWithSqlServerIdentityAsync throws for unsupported identity type")]
    public Task ExecuteWithSqlServerIdentityAsyncThrowsForUnsupportedTypeAsync()
    {
        var context = new SqlInsertContext("Foo", new { Id = 1 });
        var connection = new Mock<IDbConnection>(MockBehavior.Strict).Object;

        Func<Task<Guid>> act = () => context.ExecuteWithSqlServerIdentityAsync<Guid>(connection);

        return act.Should().ThrowAsync<InvalidCastException>()
            .WithMessage("*is not supported in this SQL Server context*");
    }

    [Fact(DisplayName = "ExecuteWithSqlServerIdentity generic overload returns int identity")]
    public void ExecuteWithSqlServerIdentityGenericOverloadReturnsInt()
    {
        var context = new SqlInsertContext<Entity>(nameof(Entity), new Entity { Id = 1 });
        using var connection = new FakeScalarDbConnection(scalarResult: 12);

        var id = context.ExecuteWithSqlServerIdentity<Entity, int>(connection);

        id.Should().Be(12);
        connection.LastCommandText.Should().Contain("SELECT CAST(SCOPE_IDENTITY() AS INT)");
    }

    [Fact(DisplayName = "ExecuteWithSqlServerIdentity returns long identity")]
    public void ExecuteWithSqlServerIdentityReturnsLong()
    {
        var context = new SqlInsertContext("Foo", new { Id = 1 });
        using var connection = new FakeScalarDbConnection(scalarResult: 123456789012L);

        var id = context.ExecuteWithSqlServerIdentity<long>(connection);

        id.Should().Be(123456789012L);
        connection.LastCommandText.Should().Contain("SELECT CAST(SCOPE_IDENTITY() AS BIGINT)");
    }

    [Fact(DisplayName = "ExecuteWithSqlServerIdentityAsync returns int and long identities")]
    public async Task ExecuteWithSqlServerIdentityAsyncReturnsSupportedTypesAsync()
    {
        var context = new SqlInsertContext("Foo", new { Id = 1 });

        await using var intConn = new FakeScalarDbConnection(scalarResult: 5);
        await using var longConn = new FakeScalarDbConnection(scalarResult: 5000000000L);

        (await context.ExecuteWithSqlServerIdentityAsync<int>(intConn)).Should().Be(5);
        (await context.ExecuteWithSqlServerIdentityAsync<long>(longConn)).Should().Be(5000000000L);
    }

    public class Entity
    {
        public int Id { get; set; }
    }
}
