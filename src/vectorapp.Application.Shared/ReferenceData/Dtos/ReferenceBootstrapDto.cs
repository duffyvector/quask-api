using System;
using System.Collections.Generic;
using vectorapp.Configuration.Dtos;
using vectorapp.Product.Dtos;

namespace vectorapp.ReferenceData.Dtos;

public class ReferenceBootstrapDto
{
    public long Version { get; set; }

    public DateTime GeneratedAtUtc { get; set; }

    public List<ProductCategoryDto> ProductCategories { get; set; } = new();

    public List<LookupListDto> LookupLists { get; set; } = new();

    public List<ReferenceMessageTemplateOptionDto> MessageTemplates { get; set; } = new();

    public List<ReferenceHtmlTemplateOptionDto> HtmlTemplates { get; set; } = new();
}
