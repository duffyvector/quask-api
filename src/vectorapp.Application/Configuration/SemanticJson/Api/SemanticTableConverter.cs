using System;
using System.Collections.Generic;
using System.Data;
using System.Text.Json.Nodes;
using vectorapp.Configuration.SemanticJson.Exceptions;

namespace vectorapp.Configuration.SemanticJson.Api;

/// <summary>
/// Converts SemanticTableInput list to a DataSet.
/// </summary>
public static class SemanticTableConverter
{
    /// <summary>
    /// Converts a list of SemanticTableInput objects to a DataSet.
    /// </summary>
    public static DataSet ToDataSet(List<SemanticTableInput> tableInputs)
    {
        if (tableInputs == null || tableInputs.Count == 0)
        {
            throw new SemanticSourceException("No tables provided in request.");
        }

        var dataSet = new DataSet();

        foreach (var tableInput in tableInputs)
        {
            var table = ConvertTableInput(tableInput);
            dataSet.Tables.Add(table);
        }

        return dataSet;
    }

    private static DataTable ConvertTableInput(SemanticTableInput tableInput)
    {
        if (string.IsNullOrWhiteSpace(tableInput.Name))
        {
            throw new SemanticSourceException("Table name is required.");
        }

        var table = new DataTable(tableInput.Name);

        if (tableInput.Rows == null || tableInput.Rows.Count == 0)
        {
            // Empty table - at least create columns from first row if available
            return table;
        }

        // Get column names from first row
        var firstRow = tableInput.Rows[0];
        if (firstRow == null || firstRow.Count == 0)
        {
            throw new SemanticSourceException($"Table '{tableInput.Name}' has empty rows.");
        }

        // Create columns
        foreach (var columnName in firstRow.Keys)
        {
            table.Columns.Add(columnName, typeof(object));
        }

        // Add rows
        foreach (var rowData in tableInput.Rows)
        {
            var values = new List<object?>();

            foreach (DataColumn column in table.Columns)
            {
                if (rowData.TryGetValue(column.ColumnName, out var jsonValue))
                {
                    values.Add(ConvertJsonNodeToObject(jsonValue));
                }
                else
                {
                    values.Add(DBNull.Value);
                }
            }

            table.Rows.Add(values.ToArray());
        }

        return table;
    }

    private static object? ConvertJsonNodeToObject(JsonNode? node)
    {
        if (node == null)
        {
            return null;
        }

        if (node is JsonValue value)
        {
            // Try to get the underlying value
            if (value.TryGetValue<string>(out var str))
                return str;

            if (value.TryGetValue<long>(out var lng))
                return lng;

            if (value.TryGetValue<int>(out var i))
                return i;

            if (value.TryGetValue<double>(out var d))
                return d;

            if (value.TryGetValue<decimal>(out var dec))
                return dec;

            if (value.TryGetValue<bool>(out var b))
                return b;

            if (value.TryGetValue<Guid>(out var guid))
                return guid;

            // Fall back to string representation
            return node.ToJsonString();
        }

        // For complex types, return JSON string
        return node.ToJsonString();
    }
}
