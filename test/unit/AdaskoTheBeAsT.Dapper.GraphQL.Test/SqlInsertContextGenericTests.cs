using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using AdaskoTheBeAsT.Dapper.GraphQL.Contexts;
using AdaskoTheBeAsT.Dapper.GraphQL.TestHelpers;
using AwesomeAssertions;
using Xunit;

namespace AdaskoTheBeAsT.Dapper.GraphQL.Test;

public class SqlInsertContextGenericTests
{
    [Fact(DisplayName = "Chained Insert returns same context (fluent API)")]
    public void ChainedInsertReturnsSameContext()
    {
        var context = SqlBuilder.Insert(new TestEntity { Id = 1, Name = "First" });

        var result = context
            .Insert(new TestEntity { Id = 2, Name = "Second" })
            .Insert("AuditLog", new { Event = "Created" });

        result.Should().BeSameAs(context);
    }

    [Fact(DisplayName = "Constructor accepts dictionary and null parameters")]
    public void ConstructorAcceptsDictionaryAndNullParameters()
    {
        var dict = new Dictionary<string, object>(StringComparer.Ordinal) { ["Name"] = "Alice" };
        var fromDict = new SqlInsertContext("AuditLog", dict);
        var fromNull = new SqlInsertContext("AuditLog");

        fromDict.ToString().Should().Be("INSERT INTO AuditLog (Name) VALUES (@Name);");
        fromNull.ToString().Should().Be("INSERT INTO AuditLog () VALUES ();");
    }

    [Fact(DisplayName = "Execute runs single and chained inserts with default and custom prefixes")]
    public void ExecuteRunsSingleAndChainedInserts()
    {
        using var plainConnection = new FakeScalarDbConnection(scalarResult: 1, nonQueryResult: 1);
        var single = new SqlInsertContext("AuditLog", new { Event = "Start" });

        single.Execute(plainConnection).Should().Be(1);
        plainConnection.LastCommandText.Should().Be("INSERT INTO AuditLog (Event) VALUES (@Event);");

        using var inner = new FakeScalarDbConnection(scalarResult: 1, nonQueryResult: 2);
        using var prefixedConnection = inner.WithDapperGraphQlOptions(new SqlBuilderOptions { ParameterPrefix = ":" });
        var chained = SqlBuilder.Insert(new TestEntity { Id = 1, Name = "First" })
            .Insert("AuditLog", new { Event = "Created" });

        chained.Execute(prefixedConnection, options: new SqlMapperOptions { CommandTimeout = 20 }).Should().Be(4);
        inner.LastCommandText.Should().Be("INSERT INTO AuditLog (Event) VALUES (:Event);");
        inner.LastCommandTimeout.Should().Be(20);
    }

    [Fact(DisplayName = "ExecuteAsync runs single and chained inserts")]
    public async Task ExecuteAsyncRunsSingleAndChainedInsertsAsync()
    {
        await using var connection = new FakeScalarDbConnection(scalarResult: 1, nonQueryResult: 2);
        var chained = SqlBuilder.Insert(new TestEntity { Id = 1, Name = "First" })
            .Insert("AuditLog", new { Event = "Created" });

        var count = await chained.ExecuteAsync(connection);

        count.Should().Be(4);
        connection.LastCommandText.Should().Be("INSERT INTO AuditLog (Event) VALUES (@Event);");
    }

    [Fact(DisplayName = "Insert produces INSERT INTO with all parameter columns")]
    public void InsertProducesInsertIntoStatement()
    {
        var context = SqlBuilder.Insert(new TestEntity { Id = 1, Name = "First" });

        var sql = context.ToString();

        sql.Should().Contain("INSERT INTO TestEntity");
        sql.Should().Contain("Id");
        sql.Should().Contain("Name");
    }

    [Fact(DisplayName = "Generic Insert uses entity type name as table")]
    public void GenericInsertUsesEntityTypeName()
    {
        var context = SqlBuilder.Insert(new TestEntity { Id = 1, Name = "First" });

        context.Table.Should().Be(nameof(TestEntity));
    }

    public class TestEntity
    {
        public int Id { get; set; }

        public string? Name { get; set; }
    }
}
