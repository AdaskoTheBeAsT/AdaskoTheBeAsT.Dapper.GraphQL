using System;
using System.Data;
using AwesomeAssertions;
using Oracle.ManagedDataAccess.Client;
using Xunit;

namespace AdaskoTheBeAsT.Dapper.GraphQL.Oracle.Test;

public class BindByNameOracleConnectionTests
{
    private const string SampleConnectionString = "User Id=test;Password=test;Data Source=localhost:1521/XE;";
    private const string UpdatedConnectionString = "User Id=other;Password=other;Data Source=otherhost:1521/ORCL;";

    [Fact(DisplayName = "ConnectionString get and set proxy to inner OracleConnection")]
    public void ConnectionStringProxiesInner()
    {
        using var connection = new BindByNameOracleConnection(SampleConnectionString);

        connection.ConnectionString.Should().Contain("localhost:1521/XE");

        connection.ConnectionString = UpdatedConnectionString;

        connection.ConnectionString.Should().Contain("otherhost:1521/ORCL");
        connection.DataSource.Should().Be("otherhost:1521/ORCL");
    }

    [Fact(DisplayName = "Metadata properties and Close proxy to inner OracleConnection")]
    public void MetadataPropertiesAndCloseProxyInner()
    {
        using var connection = new BindByNameOracleConnection(SampleConnectionString);

        connection.State.Should().Be(ConnectionState.Closed);
        connection.Database.Should().BeEmpty();
        connection.DataSource.Should().Be("localhost:1521/XE");

        connection.Close();
        connection.State.Should().Be(ConnectionState.Closed);
    }

    [Fact(DisplayName = "CreateCommand sets BindByName to true")]
    public void CreateCommandSetsBindByName()
    {
        using var connection = new BindByNameOracleConnection(SampleConnectionString);
        using var command = connection.CreateCommand();

        var oracleCommand = command.Should().BeOfType<OracleCommand>().Subject;
        oracleCommand.BindByName.Should().BeTrue();
    }

    [Fact(DisplayName = "ServerVersion delegates to inner OracleConnection and throws when closed")]
    public void ServerVersionThrowsWhenClosed()
    {
        using var connection = new BindByNameOracleConnection(SampleConnectionString);

        var act = () => _ = connection.ServerVersion;

        act.Should().Throw<InvalidOperationException>();
    }

    [Fact(DisplayName = "BeginTransaction delegates to inner OracleConnection and throws when closed")]
    public void BeginTransactionThrowsWhenClosed()
    {
        using var connection = new BindByNameOracleConnection(SampleConnectionString);

        var act = () => connection.BeginTransaction(IsolationLevel.ReadCommitted);

        act.Should().Throw<InvalidOperationException>();
    }

    [Fact(DisplayName = "ChangeDatabase delegates to inner OracleConnection")]
    public void ChangeDatabaseDelegatesToInner()
    {
        using var connection = new BindByNameOracleConnection(SampleConnectionString);

        var act = () => connection.ChangeDatabase("OTHER");

        act.Should().Throw<Exception>();
    }

    [Fact(DisplayName = "Open delegates to inner OracleConnection and throws for empty connection string")]
    public void OpenThrowsForEmptyConnectionString()
    {
        using var connection = new BindByNameOracleConnection(string.Empty);

        var act = () => connection.Open();

        act.Should().Throw<InvalidOperationException>();
    }
}
