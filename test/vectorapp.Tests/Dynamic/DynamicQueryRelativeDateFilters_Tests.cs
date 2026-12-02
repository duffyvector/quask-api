using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Shouldly;
using vectorapp.Dynamic;
using vectorapp.Dynamic.Dtos;
using Xunit;

namespace vectorapp.Tests.Dynamic;

public class DynamicQueryRelativeDateFilters_Tests
{
    [Fact]
    public void Eq_Filter_With_ThisMonth_Should_Use_CurrentMonth_Range()
    {
        var startOfMonth = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
        var source = new List<DateRecord>
        {
            new() { DateField = startOfMonth.AddDays(1) },
            new() { DateField = startOfMonth.AddDays(-1) },
        }.AsQueryable();

        var filtered = ApplyClause(
            source,
            "DateField",
            new DynamicFilterClause { Field = "dateField", Operator = "eq", Value = "this month" },
            new EntityFieldDto { DataType = "datetime" });

        var results = filtered.Cast<DateRecord>().ToList();
        results.Count.ShouldBe(1);
        results.Single().DateField.ShouldBe(startOfMonth.AddDays(1));
    }

    [Fact]
    public void Eq_Filter_With_ThisYear_Should_Use_CurrentYear_Range()
    {
        var source = new List<DateRecord>
        {
            new() { DateField = new DateTime(DateTime.Today.Year, 6, 15) },
            new() { DateField = new DateTime(DateTime.Today.Year - 1, 6, 15) },
        }.AsQueryable();

        var filtered = ApplyClause(
            source,
            "DateField",
            new DynamicFilterClause { Field = "dateField", Operator = "eq", Value = "this year" },
            new EntityFieldDto { DataType = "datetime" });

        var results = filtered.Cast<DateRecord>().ToList();
        results.Count.ShouldBe(1);
        results.Single().DateField.Year.ShouldBe(DateTime.Today.Year);
    }

    [Fact]
    public void Eq_Filter_With_LastNDays_Literal_Should_Use_Rolling_Range()
    {
        var source = new List<DateRecord>
        {
            new() { DateField = DateTime.Today.AddDays(-5) },
            new() { DateField = DateTime.Today.AddDays(-40) },
        }.AsQueryable();

        var filtered = ApplyClause(
            source,
            "DateField",
            new DynamicFilterClause { Field = "dateField", Operator = "eq", Value = "LAST_N_DAYS:30" },
            new EntityFieldDto { DataType = "datetime" });

        var results = filtered.Cast<DateRecord>().ToList();
        results.Count.ShouldBe(1);
        results.Single().DateField.ShouldBe(DateTime.Today.AddDays(-5));
    }

    [Fact]
    public void Eq_Filter_With_ThisQuarter_Should_Use_CurrentQuarter_Range()
    {
        var quarterStartMonth = ((DateTime.Today.Month - 1) / 3) * 3 + 1;
        var quarterStart = new DateTime(DateTime.Today.Year, quarterStartMonth, 1);

        var source = new List<DateRecord>
        {
            new() { DateField = quarterStart.AddDays(10) },
            new() { DateField = quarterStart.AddDays(-1) },
        }.AsQueryable();

        var filtered = ApplyClause(
            source,
            "DateField",
            new DynamicFilterClause { Field = "dateField", Operator = "eq", Value = "THIS_QUARTER" },
            new EntityFieldDto { DataType = "datetime" });

        var results = filtered.Cast<DateRecord>().ToList();
        results.Count.ShouldBe(1);
        results.Single().DateField.ShouldBe(quarterStart.AddDays(10));
    }

    [Fact]
    public void Generic_Filter_Should_Extract_FieldSpecific_Token_And_Keep_Remaining_Text()
    {
        var accessibleFields = new List<EntityFieldDto>
        {
            new() { Name = "city", DataType = "string", IsFilterable = true },
            new() { Name = "name", DataType = "string", IsFilterable = true },
        };

        var (clauses, remaining) = ExtractFieldSpecificFilterClauses("city:\"New York\" smith", accessibleFields);

        clauses.Count.ShouldBe(1);
        clauses.Single().Field.ShouldBe("city");
        clauses.Single().Operator.ShouldBe("eq");
        clauses.Single().Value.ShouldBe("New York");
        remaining.ShouldBe("smith");
    }

    [Fact]
    public void Eq_Filter_With_FieldSpecific_Wildcard_Should_Behave_Like_Contains()
    {
        var source = new List<SearchRecord>
        {
            new() { City = "Columbus" },
            new() { City = "Cleveland" },
        }.AsQueryable();

        var filtered = ApplyClause(
            source,
            "City",
            new DynamicFilterClause { Field = "city", Operator = "eq", Value = "Col%" },
            new EntityFieldDto { Name = "city", DataType = "string" });

        var results = filtered.Cast<SearchRecord>().ToList();
        results.Count.ShouldBe(1);
        results.Single().City.ShouldBe("Columbus");
    }

    private static IQueryable ApplyClause(
        IQueryable source,
        string columnName,
        DynamicFilterClause clause,
        EntityFieldDto fieldMeta)
    {
        var method = typeof(DynamicQueryAppService).GetMethod(
            "ApplyClause",
            BindingFlags.NonPublic | BindingFlags.Static);

        method.ShouldNotBeNull();
        return (IQueryable)method.Invoke(null, new object[] { source, columnName, clause, fieldMeta });
    }

    private static (List<DynamicFilterClause>, string) ExtractFieldSpecificFilterClauses(
        string filter,
        List<EntityFieldDto> accessibleFields)
    {
        var method = typeof(DynamicQueryAppService).GetMethod(
            "ExtractFieldSpecificFilterClauses",
            BindingFlags.NonPublic | BindingFlags.Static);

        method.ShouldNotBeNull();
        return ((List<DynamicFilterClause>, string))method.Invoke(null, new object[] { filter, accessibleFields });
    }

    private sealed class DateRecord
    {
        public DateTime DateField { get; set; }
    }

    private sealed class SearchRecord
    {
        public string City { get; set; }
    }
}
