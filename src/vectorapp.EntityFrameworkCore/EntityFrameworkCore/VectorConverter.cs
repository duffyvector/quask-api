using System;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace vectorapp.EntityFrameworkCore;

/// <summary>
/// EF Core value converter for VECTOR type in Azure SQL.
/// Handles conversion between float[] (C# representation) and string (database vector format).
/// Azure SQL stores vectors as a string representation for compatibility.
/// This converter enables transparent round-trip conversion so application code works with plain float[] throughout.
/// </summary>
public class VectorConverter : ValueConverter<float[], string>
{
    public VectorConverter() : base(
        // float[] -> string representation for VECTOR (write to DB)
        v => FloatsToString(v),
        // string -> float[] (read from DB)
        s => StringToFloats(s))
    { }

    private static string FloatsToString(float[] floats)
    {
        if (floats == null || floats.Length == 0)
            return string.Empty;

        return "[" + string.Join(",", floats) + "]";
    }

    private static float[] StringToFloats(string str)
    {
        if (string.IsNullOrWhiteSpace(str))
            return Array.Empty<float>();

        // Remove brackets if present
        str = str.Trim('[', ']').Trim();

        if (string.IsNullOrEmpty(str))
            return Array.Empty<float>();

        var parts = str.Split(',');
        var floats = new float[parts.Length];

        for (int i = 0; i < parts.Length; i++)
        {
            if (float.TryParse(parts[i].Trim(), out var value))
                floats[i] = value;
        }

        return floats;
    }
}
