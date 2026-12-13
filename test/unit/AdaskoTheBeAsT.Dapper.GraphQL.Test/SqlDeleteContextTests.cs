using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using AdaskoTheBeAsT.Dapper.GraphQL.Contexts;
using AdaskoTheBeAsT.Dapper.GraphQL.TestHelpers;
using AwesomeAssertions;
using Xunit;

namespace AdaskoTheBeAsT.Dapper.GraphQL.Test;

public class SqlDeleteContextTests
{
    [Fact(DisplayName = "Delete<T> uses entity type name as table")]
    public void DeleteGenericUsesTypeName()
    {
        var context = SqlDeleteContext.Delete<Person>(new { Id = 1 });
        var noParams = SqlDeleteContext.Delete<Person>();

        context.Table.Should().Be(nameof(Person));
        noParams.Table.Should().Be(nameof(Person));
    }

    [Fact(DisplayName = "Constructor accepts dictionary parameters and null parameters")]
    public void ConstructorAcceptsDictionaryAndNullParameters()
    {
        var dict = new Dictionary<string, object>(StringComparer.Ordinal) { ["Id"] = 7 };
        var fromDict = new SqlDeleteContext(nameof(Person), dict);
        var fromNull = new SqlDeleteContext(nameof(Person));

        fromDict.ToString().Should().Contain("Id = @Id");
        fromNull.ToString().Should().Be("DELETE FROM Person WHERE ");
    }

    [Fact(DisplayName = "Execute runs single and chained deletes with default and custom prefixes")]
    public void ExecuteRunsSingleAndChainedDeletes()
    {
        using var plainConnection = new FakeScalarDbConnection(scalarResult: 1, nonQueryResult: 2);
        var single = new SqlDeleteContext(nameof(Person), new { Id = 1 });

        single.Execute(plainConnection).Should().Be(2);
        plainConnection.LastCommandText.Should().Be("DELETE FROM Person WHERE Id = @Id");

        using var inner = new FakeScalarDbConnection(scalarResult: 1, nonQueryResult: 3);
        using var prefixedConnection = inner.WithDapperGraphQlOptions(new SqlBuilderOptions { ParameterPrefix = ":" });
        var chained = new SqlDeleteContext(nameof(Person), new { Id = 1 }).Delete("Email", new { PersonId = 1 });

        chained.Execute(prefixedConnection, options: new SqlMapperOptions { CommandTimeout = 15 }).Should().Be(6);
        inner.LastCommandText.Should().Be("DELETE FROM Email WHERE PersonId = :PersonId");
        inner.LastCommandTimeout.Should().Be(15);
    }

    [Fact(DisplayName = "ExecuteAsync runs single and chained deletes")]
    public async Task ExecuteAsyncRunsSingleAndChainedDeletesAsync()
    {
        await using var connection = new FakeScalarDbConnection(scalarResult: 1, nonQueryResult: 2);
        var chained = new SqlDeleteContext(nameof(Person), new { Id = 1 }).Delete("Email", new { PersonId = 1 });

        var count = await chained.ExecuteAsync(connection);

        count.Should().Be(4);
        connection.LastCommandText.Should().Be("DELETE FROM Email WHERE PersonId = @PersonId");
    }

    [Fact(DisplayName = "ToString builds DELETE FROM with WHERE clause from parameters")]
    public void ToStringBuildsDeleteSql()
    {
        var context = new SqlDeleteContext(nameof(Person), new { Id = 5 });

        var sql = context.ToString();

        sql.Should().Contain("DELETE FROM Person");
        sql.Should().Contain("WHERE");
        sql.Should().Contain("Id = @Id");
    }

    [Fact(DisplayName = "ToString joins multiple parameters with AND")]
    public void ToStringJoinsMultipleParametersWithAnd()
    {
        var context = new SqlDeleteContext(nameof(Person), new { Id = 5, Status = "Active" });

        var sql = context.ToString();

        sql.Should().Contain("Id = @Id");
        sql.Should().Contain("Status = @Status");
        sql.Should().Contain(" AND ");
    }

    [Fact(DisplayName = "Chained Delete returns same context (fluent API)")]
    public void ChainedDeleteReturnsSameContext()
    {
        var context = new SqlDeleteContext(nameof(Person), new { Id = 1 });

        var result = context.Delete("Email", new { Id = 2 });

        result.Should().BeSameAs(context);
    }

    public class Person
    {
        public int Id { get; set; }
    }
}
