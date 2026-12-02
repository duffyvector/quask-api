using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using vectorapp.Dynamic;
using vectorapp.Dynamic.Dtos;
using Shouldly;
using Xunit;
using vectorapp.crm;

namespace vectorapp.Tests.Dynamic;

public class DynamicQueryRelatedCollection_Tests
{
    [Fact]
    public void Contact_Registration_Should_Expose_Phone_And_Email_Collections()
    {
        EntityRegistry.TryGetRegistration("Contact", out var registration).ShouldBeTrue();

        var phones = registration.Fields.Single(field => field.Name == "phones");
        phones.DataType.ShouldBe("collection");
        phones.IsSearchable.ShouldBeTrue();
        phones.IsFilterable.ShouldBeTrue();
        phones.IsSortable.ShouldBeFalse();
        phones.Collection.ShouldNotBeNull();

        registration.FindCollection("emails").DiscriminatorValue.ShouldBe("Email");
    }

    [Fact]
    public void Collection_Filter_Should_Match_Any_Child_Without_Duplicating_Parent()
    {
        EntityRegistry.TryGetRegistration("Contact", out var registration).ShouldBeTrue();
        var phones = registration.FindCollection("phones");
        var matchingId = Guid.NewGuid();
        IQueryable contacts = new List<Contact>
        {
            new()
            {
                Id = matchingId,
                FirstName = "Matching",
                ContactInformations = new List<ContactInformation>
                {
                    Information("Phone", "(555) 100-0000", "Home"),
                    Information("Phone", "(555) 200-0000", "Office"),
                    Information("Email", "person@example.com", "Spouse"),
                },
            },
            new()
            {
                Id = Guid.NewGuid(),
                FirstName = "Unrelated",
                ContactInformations = new List<ContactInformation>
                {
                    Information("Phone", "(212) 100-0000", "Home"),
                },
            },
        }.AsQueryable();

        var filtered = ApplyCollectionClause(
            contacts,
            new DynamicFilterClause
            {
                Field = "phones",
                Operator = "contains",
                Value = "555",
            },
            phones);

        var results = filtered.Cast<Contact>().ToList();
        results.Count.ShouldBe(1);
        results.Single().Id.ShouldBe(matchingId);
    }

    private static IQueryable ApplyCollectionClause(
        IQueryable source,
        DynamicFilterClause clause,
        EntityCollectionRegistration collection)
    {
        var method = typeof(DynamicQueryAppService).GetMethod(
            "ApplyCollectionClause",
            BindingFlags.NonPublic | BindingFlags.Static);
        method.ShouldNotBeNull();
        return (IQueryable)method.Invoke(null, new object[] { source, clause, collection });
    }

    private static ContactInformation Information(string type, string value, string label)
    {
        return new ContactInformation
        {
            Id = Guid.NewGuid(),
            Type = type,
            Value = value,
            NormalizedValue = value,
            Label = label,
            IsActive = true,
        };
    }
}
