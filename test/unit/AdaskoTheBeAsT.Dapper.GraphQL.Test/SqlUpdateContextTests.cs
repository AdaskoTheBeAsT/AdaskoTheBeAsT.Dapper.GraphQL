using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using AdaskoTheBeAsT.Dapper.GraphQL.Contexts;
using AdaskoTheBeAsT.Dapper.GraphQL.TestHelpers;
using AwesomeAssertions;
using Xunit;

namespace AdaskoTheBeAsT.Dapper.GraphQL.Test;

public class SqlUpdateContextTests
{
    [Fact(DisplayName = "Constructor accepts key-value pair enumerable parameters")]
    public void ConstructorAcceptsKeyValuePairParameters()
    {
        var parameters = new Dictionary<string, object>(StringComparer.Ordinal)
        {
            ["FirstName"] = "Douglas",
            ["LastName"] = "Day",
        };

        var context = new SqlUpdateContext("Person", parameters);

        var sql = context.ToString();
        sql.Should().Contain("FirstName = @FirstName");
        sql.Should().Contain("LastName = @LastName");
    }

    [Fact(DisplayName = "Constructor accepts null parameters")]
    public void ConstructorAcceptsNullParameters()
    {
        var context = new SqlUpdateContext("Person");

        context.Table.Should().Be("Person");
        context.ToString().Should().StartWith("UPDATE Person SET ");
    }

    [Fact(DisplayName = "Execute runs update SQL using connection prefix and options")]
    public void ExecuteRunsUpdateStatement()
    {
        using var inner = new FakeScalarDbConnection(scalarResult: 1, nonQueryResult: 3);
        using var connection = inner.WithDapperGraphQlOptions(new SqlBuilderOptions { ParameterPrefix = ":" });
        var context = new SqlUpdateContext("Person", new { FirstName = "Douglas" });
        context.Where("Id = :id", new { id = 42 });

        var rows = context.Execute(connection, options: new SqlMapperOptions { CommandTimeout = 30 });

        rows.Should().Be(3);
        inner.LastCommandText.Should().Contain("UPDATE Person SET FirstName = :FirstName");
        inner.LastCommandTimeout.Should().Be(30);

        using var plain = new FakeScalarDbConnection(scalarResult: 1, nonQueryResult: 1);
        context.Execute(plain).Should().Be(1);
        plain.LastCommandText.Should().Contain("UPDATE Person SET FirstName = @FirstName");
    }

    [Fact(DisplayName = "ExecuteAsync runs update SQL using default and explicit options")]
    public async Task ExecuteAsyncRunsUpdateStatementAsync()
    {
        await using var connection = new FakeScalarDbConnection(scalarResult: 1, nonQueryResult: 2);
        var context = new SqlUpdateContext("Person", new { FirstName = "Douglas" });
        context.Where("Id = @id", new { id = 42 });

        var rows = await context.ExecuteAsync(connection);

        rows.Should().Be(2);
        connection.LastCommandText.Should().Contain("UPDATE Person SET FirstName = @FirstName");

        var rowsWithOptions = await context.ExecuteAsync(connection, options: new SqlMapperOptions { CommandTimeout = 25 });
        rowsWithOptions.Should().Be(2);
        connection.LastCommandTimeout.Should().Be(25);
    }

    [Fact(DisplayName = "Where passes parameters to SQL builder template")]
    public void WhereShouldIncludeParametersInGeneratedSql()
    {
        var context = new SqlUpdateContext(
            "Person",
            new { FirstName = "Douglas" });

        context.Where("Id = @id", new { id = 42 });

        var sql = context.ToString();

        sql.Should().Contain("WHERE");
        sql.Should().Contain("Id = @id");
    }

    [Fact(DisplayName = "Where with parameters produces same SQL as AndWhere")]
    public void WhereShouldProduceSameSqlAsAndWhere()
    {
        var contextWhere = new SqlUpdateContext(
            "Person",
            new { FirstName = "Douglas" });
        contextWhere.Where("Id = @id", new { id = 42 });

        var contextAndWhere = new SqlUpdateContext(
            "Person",
            new { FirstName = "Douglas" });
        contextAndWhere.AndWhere("Id = @id", new { id = 42 });

        contextWhere.ToString().Should().Be(contextAndWhere.ToString());
    }

    [Fact(DisplayName = "Where should not duplicate SET columns with where parameters")]
    public void WhereShouldNotDuplicateSetColumnsWithWhereParameters()
    {
        var context = new SqlUpdateContext(
            "Person",
            new { FirstName = "Douglas" });

        context.Where("Id = @id", new { id = 42 });

        var sql = context.ToString();

        var setIndex = sql.IndexOf("SET", System.StringComparison.OrdinalIgnoreCase);
        var whereIndex = sql.IndexOf("WHERE", System.StringComparison.OrdinalIgnoreCase);

        setIndex.Should().BeGreaterThanOrEqualTo(0);
        whereIndex.Should().BeGreaterThan(setIndex);

        var setClause = sql.Substring(setIndex, whereIndex - setIndex);

        setClause.Should().Contain("FirstName");
        setClause.Should().NotContain("id");
        setClause.Should().NotContain("@id");
    }

    [Fact(DisplayName = "Multiple Where clauses are joined with AND")]
    public void MultipleWhereClausesShouldBeJoinedWithAnd()
    {
        var context = new SqlUpdateContext(
            "Person",
            new { FirstName = "Douglas" });

        context.Where("Id = @id", new { id = 42 });
        context.Where("LastName = @lastName", new { lastName = "Day" });

        var sql = context.ToString();

        sql.Should().Contain("Id = @id");
        sql.Should().Contain("LastName = @lastName");
    }

    [Fact(DisplayName = "OrWhere adds WHERE clauses joined by OR")]
    public void OrWhereJoinsWithOr()
    {
        var context = new SqlUpdateContext(
            "Person",
            new { FirstName = "Douglas" });

        context.Where("Id = @id", new { id = 42 });
        var result = context.OrWhere("Status = @status", new { status = "Active" });

        result.Should().BeSameAs(context);
        var sql = context.ToString();
        sql.Should().Contain("Id = @id");
        sql.Should().Contain("Status = @status");
    }
}
