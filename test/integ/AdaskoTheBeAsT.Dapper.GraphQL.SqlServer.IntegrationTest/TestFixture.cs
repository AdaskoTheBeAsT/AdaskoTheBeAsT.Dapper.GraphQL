using System;
using System.Data;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using AdaskoTheBeAsT.Dapper.GraphQL.SqlServer.IntegrationTest.GraphQL;
using AdaskoTheBeAsT.Dapper.GraphQL.SqlServer.IntegrationTest.Models;
using AdaskoTheBeAsT.Dapper.GraphQL.SqlServer.IntegrationTest.QueryBuilders;
using AdaskoTheBeAsT.Dapper.GraphQL.SqlServer.IntegrationTest.Repositories;
using DbUp;
using GraphQL;
using GraphQL.Execution;
using GraphQL.NewtonsoftJson;
using GraphQL.Types.Relay;
using GraphQLParser.AST;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.DependencyInjection;
using Newtonsoft.Json.Linq;
using Xunit;
using PhoneType = AdaskoTheBeAsT.Dapper.GraphQL.SqlServer.IntegrationTest.GraphQL.PhoneType;

namespace AdaskoTheBeAsT.Dapper.GraphQL.SqlServer.IntegrationTest;

public sealed class TestFixture
    : IAsyncLifetime,
        IDisposable
{
    private readonly SqlServerContainerFixture _containerFixture;
    private readonly string _databaseName;
    private DocumentExecuter? _documentExecuter;

    public TestFixture(SqlServerContainerFixture containerFixture)
    {
#if NET8_0_OR_GREATER
        ArgumentNullException.ThrowIfNull(containerFixture);
        _containerFixture = containerFixture;
#else
        _containerFixture = containerFixture ?? throw new ArgumentNullException(nameof(containerFixture));
#endif
        _databaseName = $"DapperGraphQl_{Guid.NewGuid().ToString("N", CultureInfo.InvariantCulture)}";
    }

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

    public static bool JsonEquals(
        string expectedJson,
        string actualJson)
    {
        // To ensure formatting doesn't affect our results, we first convert to JSON tokens
        // and only compare the structure of the resulting objects.
        return JToken.DeepEquals(JObject.Parse(expectedJson), JObject.Parse(actualJson));
    }

    public ValueTask InitializeAsync()
    {
#if NET6_0_OR_GREATER
        global::Dapper.SqlMapper.AddTypeHandler(new DateOnlyTypeHandler());
#endif

        _documentExecuter = new DocumentExecuter();
        var serviceCollection = new ServiceCollection();

        SetupDatabaseConnection();
        SetupDapperGraphQl(serviceCollection);

        (ServiceProvider as IDisposable)?.Dispose();
        ServiceProvider = serviceCollection.BuildServiceProvider();
        Schema = ServiceProvider.GetRequiredService<PersonSchema>();

        return default;
    }

    public async ValueTask DisposeAsync()
    {
        if (!IsDisposing)
        {
            IsDisposing = true;
            if (ServiceProvider is IAsyncDisposable asyncDisposable)
            {
                await asyncDisposable.DisposeAsync();
            }
            else
            {
                (ServiceProvider as IDisposable)?.Dispose();
            }
        }
    }

    public void Dispose()
    {
        if (!IsDisposing)
        {
            IsDisposing = true;
            (ServiceProvider as IDisposable)?.Dispose();
        }
    }

#pragma warning disable IDISP001, CA2000
    public IDbConnection GetDbConnection()
    {
        var connection = new SqlConnection(ConnectionString);
        var options = ServiceProvider?.GetService<SqlServerSqlBuilderOptions>() ?? new SqlServerSqlBuilderOptions();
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

    public void SetupDatabaseConnection()
    {
        var builder = new SqlConnectionStringBuilder(_containerFixture.ConnectionString)
        {
            InitialCatalog = _databaseName,
        };
        ConnectionString = builder.ConnectionString;

        EnsureDatabase.For.SqlDatabase(ConnectionString);

        var upgrader = DeployChanges.To
            .SqlDatabase(ConnectionString)
            .WithScriptsEmbeddedInAssembly(typeof(Person).GetTypeInfo().Assembly)
            .LogToConsole()
            .Build();

        var upgradeResult = upgrader.PerformUpgrade();
        if (!upgradeResult.Successful)
        {
            throw new InvalidOperationException(
                "The database upgrade did not succeed for unit testing.",
                upgradeResult.Error);
        }
    }

    private void SetupDapperGraphQl(IServiceCollection serviceCollection)
    {
        serviceCollection.AddDapperGraphQlSqlServer(options =>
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
