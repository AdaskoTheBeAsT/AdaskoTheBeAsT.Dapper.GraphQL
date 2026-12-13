using System.Linq;
using AdaskoTheBeAsT.Dapper.GraphQL.Extensions;
using AwesomeAssertions;
using GraphQLParser;
using GraphQLParser.AST;
using Xunit;

namespace AdaskoTheBeAsT.Dapper.GraphQL.Test;

public class HasSelectionSetNodeExtensionsTests
{
    [Fact(DisplayName = "GetSelectedFields returns null for null node")]
    public void GetSelectedFieldsReturnsNullForNullNode()
    {
        const IHasSelectionSetNode? node = null;

        node.GetSelectedFields().Should().BeNull();
    }

    [Fact(DisplayName = "GetSelectedFields returns null when SelectionSet is null")]
    public void GetSelectedFieldsReturnsNullWhenSelectionSetIsNull()
    {
        var field = new GraphQLField(new GraphQLName("id"));

        field.GetSelectedFields().Should().BeNull();
    }

    [Fact(DisplayName = "GetSelectedFields returns selected fields keyed by name")]
    public void GetSelectedFieldsReturnsSelectedFields()
    {
        const string query = """
            {
                query {
                    id
                    name
                }
            }
            """;

        var field = ParseRootField(query);

        var selected = field.GetSelectedFields();

        selected.Should().NotBeNull();
        selected.Keys.Select(k => k.StringValue).Should().BeEquivalentTo("id", "name");
    }

    [Fact(DisplayName = "GetInlineFragment returns matching fragment case-insensitively")]
    public void GetInlineFragmentReturnsMatchingFragment()
    {
        const string query = """
            {
                query {
                    ... {
                        untypedField
                    }
                    ... on OtherEntity {
                        otherId
                    }
                    ... on sampleentity {
                        id
                        title
                    }
                }
            }
            """;

        var field = ParseRootField(query);

        var fragment = field.GetInlineFragment<SampleEntity>();

        fragment.Should().NotBeNull();
        var fragmentFields = fragment.GetSelectedFields();
        fragmentFields.Should().NotBeNull();
        fragmentFields.Keys.Select(k => k.StringValue).Should().BeEquivalentTo("id", "title");
    }

    [Fact(DisplayName = "GetInlineFragment returns null when no fragment matches or SelectionSet is null")]
    public void GetInlineFragmentReturnsNullWhenNotFound()
    {
        const string query = """
            {
                query {
                    ... {
                        untypedField
                    }
                    ... on OtherEntity {
                        otherId
                    }
                }
            }
            """;

        var field = ParseRootField(query);
        var leafField = new GraphQLField(new GraphQLName("leaf"));

        field.GetInlineFragment<SampleEntity>().Should().BeNull();
        leafField.GetInlineFragment<SampleEntity>().Should().BeNull();
    }

    private static GraphQLField ParseRootField(string query)
    {
        var document = Parser.Parse(query);
        return document
            .Definitions
            .OfType<IHasSelectionSetNode>()
            .First()
            .SelectionSet!
            .Selections
            .OfType<GraphQLField>()
            .First();
    }

    public class SampleEntity
    {
        public int Id { get; set; }
    }
}
