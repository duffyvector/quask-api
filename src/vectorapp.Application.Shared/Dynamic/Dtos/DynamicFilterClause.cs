using System.Collections.Generic;

namespace vectorapp.Dynamic.Dtos;

/// <summary>
/// A single filter clause for use in a dynamic query.
/// Operator values: "eq", "contains", "gt", "lt", "in"
/// </summary>
public class DynamicFilterClause
{
    /// <summary>Field name as it appears in the entity registry (camelCase).</summary>
    public string Field { get; set; }

    /// <summary>
    /// Filter operator. Supported values:
    /// - "eq"       : exact match (all types)
    /// - "contains" : substring match (string only)
    /// - "gt"       : greater than (number, datetime)
    /// - "lt"       : less than (number, datetime)
    /// - "in"       : value is in the provided Values list (all types)
    /// </summary>
    public string Operator { get; set; }

    /// <summary>
    /// Single value — used for eq, contains, gt, lt.
    /// For datetime fields, eq/gt/lt also support relative values like
    /// "today", "yesterday", "tomorrow", "this week", "last week", "next week",
    /// "this month", "last month", "next month", "this quarter", "last quarter",
    /// "next quarter", "this year", "last year", "next year",
    /// and Salesforce-style literals like "LAST_N_DAYS:30", "NEXT_N_DAYS:7", "N_DAYS_AGO:14".
    /// </summary>
    public string Value { get; set; }

    /// <summary>List of values — used for the "in" operator.</summary>
    public List<string> Values { get; set; } = new();
}
