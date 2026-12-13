using System;
using System.Data;
using System.Threading.Tasks;
using AdaskoTheBeAsT.Dapper.GraphQL.Contexts;
using AdaskoTheBeAsT.Dapper.GraphQL.MySql.Extensions;
using AdaskoTheBeAsT.Dapper.GraphQL.TestHelpers;
using AwesomeAssertions;
using Moq;
using Xunit;

namespace AdaskoTheBeAsT.Dapper.GraphQL.MySql.Test;

public class SqlInsertContextMySqlExtensionsTests
{
    [Fact(DisplayName = "ExecuteWithMySqlIdentity throws for unsupported identity type")]
    public void ExecuteWithMySqlIdentityThrowsForUnsupportedType()
    {
        var context = new SqlInsertContext("Foo", new { Id = 1 });
        var connection = new Mock<IDbConnection>(MockBehavior.Strict).Object;

        var act = () => context.ExecuteWithMySqlIdentity<Guid>(connection);

        act.Should().Throw<InvalidCastException>()
            .WithMessage("*is not supported in the MySQL context*");
    }

    [Fact(DisplayName = "ExecuteWithMySqlIdentityAsync throws for unsupported identity type")]
    public Task ExecuteWithMySqlIdentityAsyncThrowsForUnsupportedTypeAsync()
    {
        var context = new SqlInsertContext("Foo", new { Id = 1 });
        var connection = new Mock<IDbConnection>(MockBehavior.Strict).Object;

        Func<Task<Guid>> act = () => context.ExecuteWithMySqlIdentityAsync<Guid>(connection);

        return act.Should().ThrowAsync<InvalidCastException>()
            .WithMessage("*is not supported in the MySQL context*");
    }

    [Fact(DisplayName = "ExecuteWithMySqlIdentity generic overload returns int identity")]
    public void ExecuteWithMySqlIdentityGenericOverloadReturnsInt()
    {
        var context = new SqlInsertContext<Entity>(nameof(Entity), new Entity { Id = 1 });
        using var connection = new FakeScalarDbConnection(scalarResult: 12);

        var id = context.ExecuteWithMySqlIdentity<Entity, int>(connection);

        id.Should().Be(12);
        connection.LastCommandText.Should().Contain("SELECT CAST(LAST_INSERT_ID() AS SIGNED INTEGER);");
    }

    [Fact(DisplayName = "ExecuteWithMySqlIdentity returns long identity")]
    public void ExecuteWithMySqlIdentityReturnsLong()
    {
        var context = new SqlInsertContext("Foo", new { Id = 1 });
        using var connection = new FakeScalarDbConnection(scalarResult: 123456789012L);

        var id = context.ExecuteWithMySqlIdentity<long>(connection);

        id.Should().Be(123456789012L);
        connection.LastCommandText.Should().Contain("SELECT CAST(LAST_INSERT_ID() AS SIGNED);");
    }

    [Fact(DisplayName = "ExecuteWithMySqlIdentity returns ulong identity")]
    public void ExecuteWithMySqlIdentityReturnsULong()
    {
        var context = new SqlInsertContext("Foo", new { Id = 1 });
        using var connection = new FakeScalarDbConnection(scalarResult: 9876543210UL);

        var id = context.ExecuteWithMySqlIdentity<ulong>(connection);

        id.Should().Be(9876543210UL);
        connection.LastCommandText.Should().Contain("SELECT LAST_INSERT_ID();");
    }

    [Fact(DisplayName = "ExecuteWithMySqlIdentityAsync returns int, long, and ulong identities")]
    public async Task ExecuteWithMySqlIdentityAsyncReturnsSupportedTypesAsync()
    {
        var context = new SqlInsertContext("Foo", new { Id = 1 });

        await using var intConn = new FakeScalarDbConnection(scalarResult: 5);
        await using var longConn = new FakeScalarDbConnection(scalarResult: 5000000000L);
        await using var ulongConn = new FakeScalarDbConnection(scalarResult: 9000000000UL);

        (await context.ExecuteWithMySqlIdentityAsync<int>(intConn)).Should().Be(5);
        (await context.ExecuteWithMySqlIdentityAsync<long>(longConn)).Should().Be(5000000000L);
        (await context.ExecuteWithMySqlIdentityAsync<ulong>(ulongConn)).Should().Be(9000000000UL);
    }

    public class Entity
    {
        public int Id { get; set; }
    }
}
