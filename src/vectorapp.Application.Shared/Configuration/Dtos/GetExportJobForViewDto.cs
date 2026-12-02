using System;

namespace vectorapp.Configuration.Dtos;

public class GetExportJobForViewDto
{
    public ExportJobDto ExportJob { get; set; }

    public string ConnectionName { get; set; }

    public string ConnectionName2 { get; set; }
    public string EmailTemplateName { get; set; }

}