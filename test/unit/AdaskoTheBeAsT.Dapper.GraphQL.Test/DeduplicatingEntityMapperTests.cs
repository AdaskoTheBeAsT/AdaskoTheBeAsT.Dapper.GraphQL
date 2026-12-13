using System;
using AdaskoTheBeAsT.Dapper.GraphQL.Contexts;
using AwesomeAssertions;
using Xunit;

namespace AdaskoTheBeAsT.Dapper.GraphQL.Test;

public class DeduplicatingEntityMapperTests
{
    [Fact(DisplayName = "Deduplicate returns null when entity is null")]
    public void DeduplicateReturnsNullWhenEntityIsNull()
    {
        var mapper = new TestDeduplicatingMapper();

        mapper.InvokeDeduplicate(entity: null).Should().BeNull();
    }

    [Fact(DisplayName = "Deduplicate throws InvalidOperationException when PrimaryKey is not defined")]
    public void DeduplicateThrowsWhenPrimaryKeyIsNull()
    {
        var mapper = new TestDeduplicatingMapper();
        var entity = new TestItem { Id = 1 };

        var act = () => mapper.InvokeDeduplicate(entity);

        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*PrimaryKey selector is not defined*");
    }

    [Fact(DisplayName = "Deduplicate throws InvalidOperationException when PrimaryKey returns null")]
    public void DeduplicateThrowsWhenPrimaryKeyReturnsNull()
    {
        var mapper = new TestDeduplicatingMapper { PrimaryKey = _ => null! };
        var entity = new TestItem { Id = 1 };

        var act = () => mapper.InvokeDeduplicate(entity);

        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*null primary key*");
    }

    [Fact(DisplayName = "Deduplicate caches first instance and returns it for duplicate keys")]
    public void DeduplicateCachesAndReturnsOriginalInstance()
    {
        var mapper = new TestDeduplicatingMapper { PrimaryKey = e => e.Id };
        var first = new TestItem { Id = 1, Name = "First" };
        var duplicate = new TestItem { Id = 1, Name = "Duplicate" };
        var distinct = new TestItem { Id = 2, Name = "Second" };

        var mappedFirst = mapper.InvokeDeduplicate(first);
        var mappedDuplicate = mapper.InvokeDeduplicate(duplicate);
        var mappedDistinct = mapper.InvokeDeduplicate(distinct);

        mappedFirst.Should().BeSameAs(first);
        mappedDuplicate.Should().BeSameAs(first);
        mappedDistinct.Should().BeSameAs(distinct);
    }

    public class TestItem
    {
        public int Id { get; set; }

        public string? Name { get; set; }
    }

    private sealed class TestDeduplicatingMapper : DeduplicatingEntityMapper<TestItem>
    {
        public override TestItem? Map(EntityMapContext context) => Deduplicate(context.Start<TestItem>());

        public TestItem? InvokeDeduplicate(TestItem? entity) => Deduplicate(entity);
    }
}
