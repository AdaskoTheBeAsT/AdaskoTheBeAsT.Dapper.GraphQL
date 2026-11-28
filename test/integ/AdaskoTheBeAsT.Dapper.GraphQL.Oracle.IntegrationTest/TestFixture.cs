using System;
using System.Data;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AdaskoTheBeAsT.Dapper.GraphQL.Oracle;
using AdaskoTheBeAsT.Dapper.GraphQL.Oracle.IntegrationTest.GraphQL;
using AdaskoTheBeAsT.Dapper.GraphQL.Oracle.IntegrationTest.Models;
using AdaskoTheBeAsT.Dapper.GraphQL.Oracle.IntegrationTest.QueryBuilders;
using AdaskoTheBeAsT.Dapper.GraphQL.Oracle.IntegrationTest.Repositories;
using GraphQL;
using GraphQL.Execution;
using GraphQL.NewtonsoftJson;
using GraphQL.Types.Relay;
using GraphQLParser.AST;
using Microsoft.Extensions.DependencyInjection;
using Newtonsoft.Json.Linq;
using Testcontainers.Oracle;
using Xunit;
using PhoneType = AdaskoTheBeAsT.Dapper.GraphQL.Oracle.IntegrationTest.GraphQL.PhoneType;

namespace AdaskoTheBeAsT.Dapper.GraphQL.Oracle.IntegrationTest;

public sealed class TestFixture
    : IAsyncLifetime,
        IDisposable
{
    private DocumentExecuter? _documentExecuter;

    private OracleContainer? _oracleContainer;

    public PersonSchema? Schema { get; set; }

    public IServiceProvider? ServiceProvider { get; private set; }

    private string? ConnectionString { get; set; }

    private bool IsDisposing { get; set; }

    public static IHasSelectionSetNode? BuildGraphQlSelection(string body)
    {
        var document = new GraphQLDocumentBuilder().Build(body);
        return document
            .Definitions
            .OfType<IHasSelectionSetNode>()
            .First()
            .SelectionSet?
            .Selections
            .OfType<GraphQLField>()
            .FirstOrDefault();
    }

    public static bool JsonEquals(string expectedJson, string actualJson) =>
        JToken.DeepEquals(JObject.Parse(expectedJson), JObject.Parse(actualJson));

    public async ValueTask InitializeAsync()
    {
        _oracleContainer
            = new OracleBuilder("gvenzl/oracle-free:23-slim-faststart")
                .Build();

        await _oracleContainer.StartAsync(TestContext.Current.CancellationToken);

#if NET6_0_OR_GREATER
        global::Dapper.SqlMapper.AddTypeHandler(new DateOnlyTypeHandler());
#endif

        _documentExecuter = new DocumentExecuter();
        var serviceCollection = new ServiceCollection();

        await SetupDatabaseConnectionAsync(TestContext.Current.CancellationToken);
        SetupDapperGraphQl(serviceCollection);

        (ServiceProvider as IDisposable)?.Dispose();
        ServiceProvider = serviceCollection.BuildServiceProvider();
        Schema = ServiceProvider.GetRequiredService<PersonSchema>();
    }

    public async ValueTask DisposeAsync()
    {
        if (!IsDisposing)
        {
            IsDisposing = true;
            if (_oracleContainer != null)
            {
                await _oracleContainer.DisposeAsync().AsTask();
            }

            (ServiceProvider as IDisposable)?.Dispose();
        }
    }

    public void Dispose()
    {
        if (!IsDisposing)
        {
            IsDisposing = true;
#pragma warning disable VSTHRD002
            _oracleContainer?.DisposeAsync().AsTask().GetAwaiter().GetResult();
#pragma warning restore VSTHRD002
            (ServiceProvider as IDisposable)?.Dispose();
        }
    }

#pragma warning disable IDISP001, CA2000
    public IDbConnection GetDbConnection()
    {
        var connection = new BindByNameOracleConnection(ConnectionString!);
        var options = ServiceProvider?.GetService<OracleSqlBuilderOptions>() ?? new OracleSqlBuilderOptions();
        return connection.WithDapperGraphQlOptions(options);
    }
#pragma warning restore IDISP001, CA2000

    public async Task<string> QueryGraphQlAsync(string query)
    {
        var result = await _documentExecuter!
            .ExecuteAsync(options =>
            {
                options.Schema = Schema;
                options.Query = query;
            })
            .ConfigureAwait(false);

        var json = new GraphQLSerializer(indent: true).Serialize(result);
        return json;
    }

    public async Task<string> QueryGraphQlAsync(GraphQlQuery query)
    {
        var serializer = new GraphQLSerializer();
        var inputs = serializer.ReadNode<Inputs>(query.Variables) ?? Inputs.Empty;
        var result = await _documentExecuter!
            .ExecuteAsync(options =>
            {
                options.Schema = Schema;
                options.Query = query.Query;
                options.Variables = inputs;
            })
            .ConfigureAwait(false);

        var json = new GraphQLSerializer(indent: true).Serialize(result);
        return json;
    }

    private async Task SetupDatabaseConnectionAsync(CancellationToken cancellationToken)
    {
        var container = _oracleContainer!;
        ConnectionString = container.GetConnectionString();

        // The container is new for this fixture, so the setup scripts only need to run once, in order.
        foreach (var scriptName in new[] { "Sql.1-Create.sql", "Sql.2-Data.sql" })
        {
            using var stream = typeof(TestFixture).Assembly.GetManifestResourceStream(typeof(TestFixture), scriptName)
                ?? throw new InvalidOperationException($"Missing embedded SQL script: {scriptName}");
            using var reader = new StreamReader(stream);
#if NET8_0_OR_GREATER
            var script = await reader.ReadToEndAsync(cancellationToken);
#else
            var script = await reader.ReadToEndAsync();
#endif

            // SQL*Plus otherwise continues after SQL errors and can return success.
            var result = await container.ExecScriptAsync(
                "WHENEVER SQLERROR EXIT FAILURE\nWHENEVER OSERROR EXIT FAILURE\nSET DEFINE OFF\n" + script + "\nEXIT SUCCESS COMMIT\n",
                cancellationToken);
            if (result.ExitCode != 0)
            {
                throw new InvalidOperationException($"Oracle setup script '{scriptName}' failed: {result.Stdout}{result.Stderr}");
            }
        }
    }

    private void SetupDapperGraphQl(IServiceCollection serviceCollection)
    {
        serviceCollection.AddDapperGraphQlOracle(options =>
        {
            options.AddType<CompanyType>();
            options.AddType<EmailType>();
            options.AddType<PersonType>();
            options.AddType<PhoneEnumType>();
            options.AddType<PhoneType>();
            options.AddType<PersonQuery>();
            options.AddType<PersonMutation>();
            options.AddType<PersonInputType>();

            options.AddSchema<PersonSchema>();

            options.AddQueryBuilder<Company, CompanyQueryBuilder>();
            options.AddQueryBuilder<Email, EmailQueryBuilder>();
            options.AddQueryBuilder<Person, PersonQueryBuilder>();
            options.AddQueryBuilder<Phone, PhoneQueryBuilder>();
        });

        serviceCollection.AddSingleton<IPersonRepository, PersonRepository>();

        serviceCollection.AddTransient(typeof(ConnectionType<>));
        serviceCollection.AddTransient(typeof(ConnectionType<,>));
        serviceCollection.AddTransient(typeof(EdgeType<>));
        serviceCollection.AddTransient<PageInfoType>();

        serviceCollection.AddTransient<IDbConnection>(_ => GetDbConnection());
    }
}
