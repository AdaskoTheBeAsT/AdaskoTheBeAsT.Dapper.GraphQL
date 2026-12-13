using System;
using System.Collections.Generic;
using System.Linq;
using AdaskoTheBeAsT.Dapper.GraphQL.Contexts;
using AdaskoTheBeAsT.Dapper.GraphQL.Extensions;
using AdaskoTheBeAsT.Dapper.GraphQL.Interfaces;
using AwesomeAssertions;
using GraphQLParser;
using GraphQLParser.AST;
using Xunit;

namespace AdaskoTheBeAsT.Dapper.GraphQL.Test;

public class EntityMapContextTests
{
    private static readonly string[] AliasFieldNames = ["alias", "email"];

    [Fact(DisplayName = "GetSelectedFields returns fields from SelectionSet")]
    public void GetSelectedFieldsReturnsFields()
    {
        const string query = """
            {
                query {
                    id
                    email {
                        address
                    }
                }
            }
            """;

        using var context = new EntityMapContext
        {
            SelectionSet = ParseRootField(query),
        };

        var fields = context.GetSelectedFields();

        fields.Should().NotBeNull();
        fields.Keys.Select(k => k.StringValue).Should().BeEquivalentTo("id", "email");
    }

    [Fact(DisplayName = "Start returns null when Items or SplitOn is null or empty")]
    public void StartReturnsNullWhenEmptyOrNull()
    {
        using var contextNull = new EntityMapContext();
        contextNull.Start<PersonItem>().Should().BeNull();

        using var contextEmpty = new EntityMapContext
        {
            Items = [],
            SplitOn = [],
        };
        contextEmpty.Start<PersonItem>().Should().BeNull();

        using var contextEmptySplitOn = new EntityMapContext
        {
            Items = [new PersonItem { Id = 1 }],
            SplitOn = [],
        };
        contextEmptySplitOn.Start<PersonItem>().Should().BeNull();

        using var contextNullSplitOn = new EntityMapContext
        {
            Items = [new PersonItem { Id = 1 }],
            SplitOn = null,
        };
        contextNullSplitOn.Start<PersonItem>().Should().BeNull();
    }

    [Fact(DisplayName = "Next returns null when field is not selected or SelectionSet is null")]
    public void NextReturnsNullWhenFieldNotSelected()
    {
        var person = new PersonItem { Id = 1 };
        var email = new EmailItem { Address = "a@b.com" };

        using var context = new EntityMapContext
        {
            Items = [person, email],
            SplitOn = [typeof(PersonItem), typeof(EmailItem)],
            SelectionSet = null,
        };

        context.Start<PersonItem>().Should().BeSameAs(person);
        context.Next<EmailItem>("unselected").Should().BeNull();
    }

    [Fact(DisplayName = "Next advances parent enumerator cleanly across all child mapped items")]
    public void NextAdvancesParentEnumeratorAcrossChildMappedItems()
    {
        const string query = """
            {
                query {
                    id
                    company {
                        id
                        email {
                            address
                        }
                    }
                    phone {
                        number
                    }
                }
            }
            """;

        var person = new PersonItem { Id = 1 };
        var company = new CompanyItem { Id = 10 };
        var email = new EmailItem { Address = "corp@example.com" };
        var phone = new PhoneItem { Number = "555" };
        var companyMapper = new CompanyWithMissingEmailMapper();

        using var context = new EntityMapContext
        {
            Items = [person, company, email, phone],
            SplitOn = [typeof(PersonItem), typeof(CompanyItem), typeof(EmailItem), typeof(PhoneItem)],
            SelectionSet = ParseRootField(query),
        };

        context.Start<PersonItem>().Should().BeSameAs(person);
        context.Next(nameof(company), companyMapper).Should().BeSameAs(company);
        context.Next<PhoneItem>(nameof(phone)).Should().BeSameAs(phone);
        context.MappedCount.Should().Be(4);
    }

    [Fact(DisplayName = "Start can be called twice and disposes prior enumerators")]
    public void StartCalledTwiceResetsMappedCount()
    {
        var person = new PersonItem { Id = 1 };
        using var context = new EntityMapContext
        {
            Items = [person],
            SplitOn = [typeof(PersonItem)],
        };

        context.Start<PersonItem>().Should().BeSameAs(person);
        context.MappedCount.Should().Be(1);

        context.Start<PersonItem>().Should().BeSameAs(person);
        context.MappedCount.Should().Be(1);
    }

    [Fact(DisplayName = "Dispose can be called multiple times safely")]
    public void DisposeIsIdempotent()
    {
        var person = new PersonItem { Id = 1 };
        var mappedCount = 0;
        using var context = new EntityMapContext
        {
            Items = [person],
            SplitOn = [typeof(PersonItem)],
        };

        using (context)
        {
            context.Start<PersonItem>();
            mappedCount = context.MappedCount;
        }

        mappedCount.Should().Be(1);
    }

    [Fact(DisplayName = "Next throws ArgumentNullException when parameters are null")]
    public void NextThrowsOnNullParameters()
    {
        using var context = new EntityMapContext();
        const IEnumerable<string> nullFields = null!;
        const Func<IDictionary<GraphQLName, GraphQLField>?, IHasSelectionSetNode?, IHasSelectionSetNode?> nullSelector = null!;

        var actFields = () => context.Next<EmailItem>(nullFields, (_, s) => s);
        var actSelector = () => context.Next<EmailItem>(AliasFieldNames, nullSelector);

        actFields.Should().Throw<ArgumentNullException>();
        actSelector.Should().Throw<ArgumentNullException>();
    }

    [Fact(DisplayName = "Next throws NotSupportedException when called before Start")]
    public void NextThrowsBeforeStart()
    {
        using var context = new EntityMapContext
        {
            Items = [new PersonItem { Id = 1 }],
            SplitOn = [typeof(PersonItem)],
        };

        var act = () => context.Next<EmailItem>("email");

        act.Should().Throw<NotSupportedException>()
            .WithMessage("*Cannot call Next() before calling Start()*");
    }

    [Fact(DisplayName = "Next skips non-matching types and returns null when type is absent")]
    public void NextSkipsNonMatchingTypesAndReturnsNullWhenAbsent()
    {
        const string query = """
            {
                query {
                    id
                    phone {
                        number
                    }
                    missing {
                        id
                    }
                }
            }
            """;

        var person = new PersonItem { Id = 1 };
        var email = new EmailItem { Address = "a@b.com" };
        var phone = new PhoneItem { Number = "123" };

        using var context = new EntityMapContext
        {
            Items = [person, email, phone],
            SplitOn = [typeof(PersonItem), typeof(EmailItem), typeof(PhoneItem)],
            SelectionSet = ParseRootField(query),
        };

        context.Start<PersonItem>().Should().BeSameAs(person);
        context.Next<PhoneItem>(nameof(phone)).Should().BeSameAs(phone);
        context.Next<AddressItem>("missing").Should().BeNull();
    }

    [Fact(DisplayName = "Next with fieldNames list delegates to entity mapper with selection set")]
    public void NextWithFieldNamesListMapsUsingEntityMapper()
    {
        const string query = """
            {
                query {
                    id
                    email {
                        address
                    }
                }
            }
            """;

        var person = new PersonItem { Id = 1 };
        var email = new EmailItem { Address = "a@b.com" };
        var mapper = new EntityMapper<EmailItem>();

        using var context = new EntityMapContext
        {
            Items = [person, email],
            SplitOn = [typeof(PersonItem), typeof(EmailItem)],
            SelectionSet = ParseRootField(query),
        };

        context.Start<PersonItem>().Should().BeSameAs(person);
        var mappedEmail = context.Next(AliasFieldNames, mapper);

        mappedEmail.Should().BeSameAs(email);
        context.MappedCount.Should().Be(2);
    }

    [Fact(DisplayName = "NextFragment resolves inline fragment selection set for entity mapper")]
    public void NextFragmentMapsInlineFragmentWithEntityMapper()
    {
        const string query = """
            {
                query {
                    id
                    contact {
                        ... {
                            untyped
                        }
                        ... on PhoneItem {
                            number
                        }
                        ... on EmailItem {
                            address
                        }
                    }
                }
            }
            """;

        var person = new PersonItem { Id = 1 };
        var email = new EmailItem { Address = "fragment@example.com" };
        var mapper = new CapturingEmailMapper();

        using var context = new EntityMapContext
        {
            Items = [person, email],
            SplitOn = [typeof(PersonItem), typeof(EmailItem)],
            SelectionSet = ParseRootField(query),
        };

        context.Start<PersonItem>().Should().BeSameAs(person);
        var mappedEmail = context.NextFragment("contact", mapper);

        mappedEmail.Should().BeSameAs(email);
        mapper.CapturedSelectionFields.Should().ContainSingle().Which.Should().Be("address");
    }

    [Fact(DisplayName = "Next handles child mapper that advances past remaining enumerator items")]
    public void NextHandlesChildMapperAdvancingPastEnumeratorEnd()
    {
        const string query = """
            {
                query {
                    id
                    company {
                        id
                        email {
                            address
                        }
                    }
                }
            }
            """;

        var person = new PersonItem { Id = 1 };
        var company = new CompanyItem { Id = 10 };
        var companyMapper = new CompanyWithMissingEmailMapper();

        using var context = new EntityMapContext
        {
            Items = [person, company],
            SplitOn = [typeof(PersonItem), typeof(CompanyItem)],
            SelectionSet = ParseRootField(query),
        };

        context.Start<PersonItem>().Should().BeSameAs(person);
        var mappedCompany = context.Next(nameof(company), companyMapper);

        mappedCompany.Should().BeSameAs(company);
        context.MappedCount.Should().Be(3);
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

    public class PersonItem
    {
        public int Id { get; set; }
    }

    public class EmailItem
    {
        public string? Address { get; set; }
    }

    public class PhoneItem
    {
        public string? Number { get; set; }
    }

    public class AddressItem
    {
        public int Id { get; set; }
    }

    public class CompanyItem
    {
        public int Id { get; set; }
    }

    private sealed class CapturingEmailMapper : IEntityMapper<EmailItem>
    {
        public IReadOnlyList<string> CapturedSelectionFields { get; private set; } = [];

        public EmailItem? Map(EntityMapContext context)
        {
            CapturedSelectionFields = context.GetSelectedFields()?.Keys.Select(k => k.StringValue).ToArray() ?? [];
            return context.Start<EmailItem>();
        }
    }

    private sealed class CompanyWithMissingEmailMapper : IEntityMapper<CompanyItem>
    {
        public CompanyItem? Map(EntityMapContext context)
        {
            var company = context.Start<CompanyItem>();
            _ = context.Next<EmailItem>("email");
            return company;
        }
    }
}
