namespace vectorapp.Configuration.Dtos;

public class GetImportColumnMappingForViewDto
{
    public ImportColumnMappingDto ImportColumnMapping { get; set; }

    public string ImportJobFilename { get; set; }

    public string TemplateColumnDefinitionSourceColumnName { get; set; }

}