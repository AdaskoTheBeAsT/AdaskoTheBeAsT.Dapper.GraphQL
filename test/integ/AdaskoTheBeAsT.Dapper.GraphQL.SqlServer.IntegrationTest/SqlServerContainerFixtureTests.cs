using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AwesomeAssertions;
using DotNet.Testcontainers.Containers;
using Xunit;

namespace AdaskoTheBeAsT.Dapper.GraphQL.SqlServer.IntegrationTest;

public sealed class SqlServerContainerFixtureTests
{
    [Fact(DisplayName = "StartWithRetryAsync recovers after transient ContainerNotRunningException and disposes crashed container")]
    public async Task StartWithRetryRecoversAfterTransientCrashAsync()
    {
        var lifecycle = new FakeContainerLifecycle(failuresBeforeSuccess: 1);

        await using var result = await SqlServerContainerFixture.StartWithRetryAsync(
            lifecycle,
            maxAttempts: 3,
            TestContext.Current.CancellationToken);

        lifecycle.Created.Should().HaveCount(2);
        lifecycle.Created[0].Disposed.Should().BeTrue();
        lifecycle.Created[1].Disposed.Should().BeFalse();
        lifecycle.Created[1].Started.Should().BeTrue();
        result.Should().BeSameAs(lifecycle.Created[1]);
        lifecycle.LoggedMessages.Should().ContainSingle();
    }

    [Fact(DisplayName = "StartWithRetryAsync disposes container and rethrows when attempts are exhausted")]
    public async Task StartWithRetryRethrowsWhenExhaustedAsync()
    {
        var lifecycle = new FakeContainerLifecycle(failuresBeforeSuccess: 5);

        Func<Task<FakeContainer>> act = () => SqlServerContainerFixture.StartWithRetryAsync(
            lifecycle,
            maxAttempts: 2,
            TestContext.Current.CancellationToken);

        await act.Should().ThrowAsync<ContainerNotRunningException>();
        lifecycle.Created.Should().HaveCount(2);
        lifecycle.Created.Should().OnlyContain(c => c.Disposed);
        lifecycle.LoggedMessages.Should().ContainSingle();
    }

    [Fact(DisplayName = "StartWithRetryAsync does not retry non-container exceptions and disposes container")]
    public async Task StartWithRetryDoesNotRetryOtherExceptionsAsync()
    {
        var lifecycle = new FakeContainerLifecycle(
            failuresBeforeSuccess: 1,
            exceptionFactory: () => new InvalidOperationException("boom"));

        Func<Task<FakeContainer>> act = () => SqlServerContainerFixture.StartWithRetryAsync(
            lifecycle,
            maxAttempts: 3,
            TestContext.Current.CancellationToken);

        await act.Should().ThrowAsync<InvalidOperationException>();
        lifecycle.Created.Should().ContainSingle();
        lifecycle.Created[0].Disposed.Should().BeTrue();
        lifecycle.LoggedMessages.Should().BeEmpty();
    }

    [Fact(DisplayName = "StartWithRetryAsync does not retry when cancellation is requested")]
    public async Task StartWithRetryDoesNotRetryWhenCanceledAsync()
    {
        var lifecycle = new FakeContainerLifecycle(failuresBeforeSuccess: 1);
        var canceledToken = new CancellationToken(canceled: true);

        Func<Task<FakeContainer>> act = () => SqlServerContainerFixture.StartWithRetryAsync(
            lifecycle,
            maxAttempts: 3,
            canceledToken);

        await act.Should().ThrowAsync<ContainerNotRunningException>();
        lifecycle.Created.Should().ContainSingle();
        lifecycle.Created[0].Disposed.Should().BeTrue();
        lifecycle.LoggedMessages.Should().BeEmpty();
    }

    private sealed class FakeContainer
        : IAsyncDisposable
    {
        public bool Started { get; set; }

        public bool Disposed { get; private set; }

        public ValueTask DisposeAsync()
        {
            Disposed = true;
            return default;
        }
    }

    private sealed class FakeContainerLifecycle(
        int failuresBeforeSuccess,
        Func<Exception>? exceptionFactory = null)
        : SqlServerContainerFixture.IContainerLifecycle<FakeContainer>
    {
        private readonly Func<Exception> _exceptionFactory = exceptionFactory ?? CreateCrashException;

        public List<FakeContainer> Created { get; } = [];

        public List<string> LoggedMessages { get; } = [];

        public FakeContainer Create()
        {
            var container = new FakeContainer();
            Created.Add(container);
            return container;
        }

        public Task StartAsync(FakeContainer container, CancellationToken cancellationToken)
        {
            if (Created.Count <= failuresBeforeSuccess)
            {
                return Task.FromException(_exceptionFactory());
            }

            container.Started = true;
            return Task.CompletedTask;
        }

        public Task LogRetryAsync(string message)
        {
            LoggedMessages.Add(message);
            return Task.CompletedTask;
        }

        private static ContainerNotRunningException CreateCrashException() =>
            new(
                "crashed-id",
                string.Empty,
                "Reason: 0x00000002",
                1,
                new InvalidOperationException("exited"));
    }
}
