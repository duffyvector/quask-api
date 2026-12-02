using System;

namespace vectorapp.Configuration.Dtos;

public class HTMLTemplateAssetImageDto
{
    public Guid Id { get; set; }

    public string Name { get; set; }

    public string Url { get; set; }

    public string ContentType { get; set; }

    public string Category { get; set; }
}
