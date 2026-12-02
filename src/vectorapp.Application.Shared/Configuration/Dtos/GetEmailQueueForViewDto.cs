namespace vectorapp.Configuration.Dtos;

public class GetEmailQueueForViewDto
{
    public EmailQueueDto EmailQueue { get; set; }

    public string EmailTemplateName { get; set; }

    public string ExportJobName { get; set; }

    public string DatasetName { get; set; }

    public string ConnectionName { get; set; }

}