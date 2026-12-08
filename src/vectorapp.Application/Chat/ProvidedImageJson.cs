using System.Collections.Generic;
using System.Text.Json;
using vectorapp.Dto;

namespace vectorapp.Chat;

public static class ProvidedImageJson
{
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public static string Serialize(IReadOnlyList<ProvidedImageDto> images)
    {
        if (images == null || images.Count == 0)
        {
            return null;
        }

        return JsonSerializer.Serialize(images, Options);
    }

    public static List<ProvidedImageDto> Deserialize(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return new List<ProvidedImageDto>();
        }

        try
        {
            return JsonSerializer.Deserialize<List<ProvidedImageDto>>(json, Options) ?? new List<ProvidedImageDto>();
        }
        catch (JsonException)
        {
            return new List<ProvidedImageDto>();
        }
    }

    public static string Merge(string existingJson, IReadOnlyList<ProvidedImageDto> more)
    {
        if (more == null || more.Count == 0)
        {
            return existingJson;
        }

        var images = Deserialize(existingJson);
        images.AddRange(more);
        return Serialize(images);
    }
}
