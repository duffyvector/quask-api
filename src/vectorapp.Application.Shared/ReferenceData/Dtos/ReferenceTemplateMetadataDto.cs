using System.Collections.Generic;

namespace vectorapp.ReferenceData.Dtos;

public class ReferenceTemplateMetadataDto
{
    public List<ReferenceMessageTemplateOptionDto> MessageTemplates { get; set; } = new();

    public List<ReferenceHtmlTemplateOptionDto> HtmlTemplates { get; set; } = new();
}
