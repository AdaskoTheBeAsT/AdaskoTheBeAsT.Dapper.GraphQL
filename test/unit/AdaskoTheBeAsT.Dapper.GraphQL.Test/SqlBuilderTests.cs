using AwesomeAssertions;
using Xunit;

namespace AdaskoTheBeAsT.Dapper.GraphQL.Test;

public class SqlBuilderTests
{
    [Fact(DisplayName = "Delete overloads create SqlDeleteContext with expected table")]
    public void DeleteOverloadsCreateExpectedContexts()
    {
        var byName = SqlBuilder.Delete("CustomTable", new { Id = 1 });
        var byType = SqlBuilder.Delete<SampleEntity>(new { Id = 2 });

        byName.Table.Should().Be("CustomTable");
        byType.Table.Should().Be(nameof(SampleEntity));
    }

    [Fact(DisplayName = "From overloads create SqlQueryContext with table and optional alias")]
    public void FromOverloadsCreateExpectedContexts()
    {
        var byName = SqlBuilder.From("CustomTable ct");
        var byTypeNoAlias = SqlBuilder.From<SampleEntity>();
        var byTypeWithAlias = SqlBuilder.From<SampleEntity>("se");

        byName.Select("ct.Id").ToString().Should().Contain("FROM CustomTable ct");
        byTypeNoAlias.Select("Id").ToString().Should().Contain("FROM SampleEntity");
        byTypeWithAlias.Select("se.Id").ToString().Should().Contain("FROM SampleEntity se");
        byTypeWithAlias.GetSplitOnTypes().Should().ContainSingle().Which.Should().Be(typeof(SampleEntity));
    }

    [Fact(DisplayName = "Insert overloads create SqlInsertContext with expected table")]
    public void InsertOverloadsCreateExpectedContexts()
    {
        var byName = SqlBuilder.Insert("CustomTable", new { Id = 1 });
        var byType = SqlBuilder.Insert(new SampleEntity { Id = 2 });

        byName.Table.Should().Be("CustomTable");
        byType.Table.Should().Be(nameof(SampleEntity));
    }

    [Fact(DisplayName = "Update overloads create SqlUpdateContext with expected table")]
    public void UpdateOverloadsCreateExpectedContexts()
    {
        var byName = SqlBuilder.Update("CustomTable", new { Id = 1 });
        var byType = SqlBuilder.Update(new SampleEntity { Id = 2 });

        byName.Table.Should().Be("CustomTable");
        byType.Table.Should().Be(nameof(SampleEntity));
    }

    public class SampleEntity
    {
        public int Id { get; set; }
    }
}
