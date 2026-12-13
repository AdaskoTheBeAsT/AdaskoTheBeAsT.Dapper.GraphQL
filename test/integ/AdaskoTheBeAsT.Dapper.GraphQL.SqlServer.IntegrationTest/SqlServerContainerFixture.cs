using System;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using AdaskoTheBeAsT.Dapper.GraphQL.SqlServer.IntegrationTest;
using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Containers;
using Testcontainers.MsSql;
using Xunit;

[assembly: AssemblyFixture(typeof(SqlServerContainerFixture))]

namespace AdaskoTheBeAsT.Dapper.GraphQL.SqlServer.IntegrationTest;

public sealed class SqlServerContainerFixture
    : IAsyncLifetime
{
    private const int MaxStartAttempts = 3;

    private MsSqlContainer? _msSqlContainer;

    internal interface IContainerLifecycle<TContainer>
        where TContainer : IAsyncDisposable
    {
        TContainer Create();

        Task StartAsync(TContainer container, CancellationToken cancellationToken);

        Task LogRetryAsync(string message);
    }

    public string ConnectionString { get; private set; } = string.Empty;

    public async ValueTask InitializeAsync()
    {
        _msSqlContainer = await StartWithRetryAsync(
            MsSqlContainerLifecycle.Instance,
            MaxStartAttempts,
            TestContext.Current.CancellationToken);

        ConnectionString = _msSqlContainer.GetConnectionString();
    }

    public async ValueTask DisposeAsync()
    {
        if (_msSqlContainer != null)
        {
            await _msSqlContainer.DisposeAsync();
            _msSqlContainer = null;
        }
    }

    internal static async Task<TContainer> StartWithRetryAsync<TContainer>(
        IContainerLifecycle<TContainer> lifecycle,
        int maxAttempts,
        CancellationToken cancellationToken)
        where TContainer : IAsyncDisposable
    {
#if NET8_0_OR_GREATER
        ArgumentNullException.ThrowIfNull(lifecycle);
        ArgumentOutOfRangeException.ThrowIfLessThan(maxAttempts, 1);
#else
        if (lifecycle == null)
        {
            throw new ArgumentNullException(nameof(lifecycle));
        }

        if (maxAttempts < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(maxAttempts));
        }
#endif

        // SQL Server 2025 Linux containers intermittently crash on startup inside SQLPAL/LSASS
        // (Reason: 0x00000002 / errno 11, microsoft/mssql-docker#974 & #977) until CU12.
        // Retrying with a fresh container recovers cleanly from the transient startup crash.
        for (var attempt = 1; attempt < maxAttempts; attempt++)
        {
            var container = lifecycle.Create();
            try
            {
                await lifecycle.StartAsync(container, cancellationToken).ConfigureAwait(false);
                return container;
            }
            catch (ContainerNotRunningException ex) when (!cancellationToken.IsCancellationRequested)
            {
                await lifecycle.LogRetryAsync(
                    $"SQL Server container exited during startup (attempt {attempt.ToString(CultureInfo.InvariantCulture)}/{maxAttempts.ToString(CultureInfo.InvariantCulture)}); retrying with a fresh container. {ex.Message}")
                    .ConfigureAwait(false);
                await container.DisposeAsync().ConfigureAwait(false);
            }
            catch
            {
                await container.DisposeAsync().ConfigureAwait(false);
                throw;
            }
        }

        var finalContainer = lifecycle.Create();
        try
        {
            await lifecycle.StartAsync(finalContainer, cancellationToken).ConfigureAwait(false);
            return finalContainer;
        }
        catch
        {
            await finalContainer.DisposeAsync().ConfigureAwait(false);
            throw;
        }
    }

    private sealed class MsSqlContainerLifecycle
        : IContainerLifecycle<MsSqlContainer>
    {
        public static MsSqlContainerLifecycle Instance { get; } = new();

        public MsSqlContainer Create() =>
            new MsSqlBuilder("mcr.microsoft.com/mssql/server:2025-latest")
                .WithEnvironment("ACCEPT_EULA", "Y")
                .WithExposedPort(1433)
                .WithWaitStrategy(
                    Wait.ForUnixContainer()
                        .UntilCommandIsCompleted(
                            "/opt/mssql-tools18/bin/sqlcmd",
                            "-C",
                            "-Q",
                            "SELECT 1;"))
                .WithPassword("TestPass123!")
                .Build();

        public Task StartAsync(MsSqlContainer container, CancellationToken cancellationToken) =>
            container.StartAsync(cancellationToken);

        public Task LogRetryAsync(string message) =>
            Console.Error.WriteLineAsync(message);
    }
}
