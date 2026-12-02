namespace vectorapp.Configuration.Dtos;

public class GetHTMLTemplateForViewDto
{
    public HTMLTemplateDto HTMLTemplate { get; set; }

    public string ExportJobName { get; set; }
    public string TemplateRecordTypeName { get; set; }

}