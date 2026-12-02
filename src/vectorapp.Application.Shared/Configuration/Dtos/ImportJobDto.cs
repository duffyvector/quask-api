using System;
using Abp.Application.Services.Dto;

namespace vectorapp.Configuration.Dtos;

public class ImportJobDto : EntityDto<Guid>
{
    public string Filename { get; set; }

    public string FileType { get; set; }

    public string TargetTableName { get; set; }

    public string ImpportStrategy { get; set; }

    public string Status { get; set; }

    public long TotalRows { get; set; }

    public long InsertedRows { get; set; }

    public long UpdatedRows { get; set; }

    public long FailedRows { get; set; }

    public DateTime StartedDate { get; set; }

    public DateTime CompletedDate { get; set; }

    public string ErrorMessage { get; set; }

    public int VersionNumber { get; set; }

    public string Period { get; set; }

    public Guid? ImportTemplateId { get; set; }

}