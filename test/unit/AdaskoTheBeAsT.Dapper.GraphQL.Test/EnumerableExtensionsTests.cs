using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using AdaskoTheBeAsT.Dapper.GraphQL.Extensions;
using AwesomeAssertions;
using Xunit;

namespace AdaskoTheBeAsT.Dapper.GraphQL.Test;

public class EnumerableExtensionsTests
{
    private static readonly int[] Numbers = [1, 2, 3, 4];
    private static readonly string[] Words = ["a", "b", "c"];

    [Fact(DisplayName = "AggregateAsync throws ArgumentNullException when source is null")]
    public Task AggregateAsyncThrowsWhenSourceIsNullAsync()
    {
        const IEnumerable<int> source = null!;

        Func<Task<int>> act = () => source.AggregateAsync(0, (acc, x) => Task.FromResult(acc + x));

        return act.Should().ThrowAsync<ArgumentNullException>();
    }

    [Fact(DisplayName = "AggregateAsync throws ArgumentNullException when funcAsync is null")]
    public Task AggregateAsyncThrowsWhenFuncIsNullAsync()
    {
        const Func<int, int, Task<int>> funcAsync = null!;

        Func<Task<int>> act = () => Numbers.AggregateAsync(0, funcAsync);

        return act.Should().ThrowAsync<ArgumentNullException>();
    }

    [Fact(DisplayName = "AggregateAsync returns seed for empty sequence")]
    public async Task AggregateAsyncReturnsSeedForEmptySequenceAsync()
    {
        var invoked = false;

        var result = await Array.Empty<int>().AggregateAsync(
            42,
            (acc, x) =>
            {
                invoked = true;
                return Task.FromResult(acc + x);
            });

        result.Should().Be(42);
        invoked.Should().BeFalse();
    }

    [Fact(DisplayName = "AggregateAsync accumulates all items in order")]
    public async Task AggregateAsyncAccumulatesInOrderAsync()
    {
        var sum = await Numbers.AggregateAsync(10, (acc, x) => Task.FromResult(acc + x));
        var joined = await Words.AggregateAsync("start", (acc, s) => Task.FromResult($"{acc}-{s}"));

        sum.Should().Be(20);
        joined.Should().Be("start-a-b-c");
    }
}
