namespace vectorapp.Configuration.Dtos;

public class GetDatasetForViewDto
{
    public DatasetDto Dataset { get; set; }
    public string EmailTemplateName { get; set; }
    public string StorageConnectionName { get; set; }

}