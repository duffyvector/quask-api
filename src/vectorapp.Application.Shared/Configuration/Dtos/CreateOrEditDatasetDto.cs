using System;
using Abp.Application.Services.Dto;
using System.ComponentModel.DataAnnotations;

namespace vectorapp.Configuration.Dtos;

public class CreateOrEditDatasetDto : EntityDto<Guid?>
{

    [Required]
    [StringLength(DatasetConsts.MaxNameLength, MinimumLength = DatasetConsts.MinNameLength)]
    public string Name { get; set; }

    [Required]
    public string SystemPrompt { get; set; }

    public string ConnectionString { get; set; }

    [Required]
    [StringLength(DatasetConsts.MaxConnectionTypeLength, MinimumLength = DatasetConsts.MinConnectionTypeLength)]
    public string ConnectionType { get; set; }

    [Required]
    [StringLength(DatasetConsts.MaxConnectionTypeLength, MinimumLength = DatasetConsts.MinConnectionTypeLength)]
    public string AIEndPoint { get; set; }
    [Required]
    [StringLength(50)]
    public string AgentType { get; set; } = "SqlQuery"; // Default to backward compatibility

    public string AgentConfiguration { get; set; }

    public string OutputTemplate { get; set; }
    public string PromptHints { get; set; }
    public virtual string AgentLogic { get; set; }

    /// <summary>
    /// Dynamic string replacements for query expansion (stored as JSON).
    /// Array of name-value pairs: [{"name": "your showroom", "value": "showroom locations store"}, ...]
    /// Used by ExpandQuery to dynamically replace terms in user prompts.
    /// </summary>
    public virtual string StringReplacements { get; set; }
    [StringLength(500)]
    public virtual string EmailCC { get; set; }
    public virtual string ReportHeader { get; set; }
    public virtual string ReportFooter { get; set; }
    [StringLength(200)]
    public virtual string ReportFilename { get; set; }

    [StringLength(30)]
    public virtual string AIModel { get; set; }
    public virtual Guid? EmailTemplateId { get; set; }
    [StringLength(500)]
    public virtual string ArchivePathTemplate { get; set; }
    public virtual Guid? StorageConnectionId { get; set; }
    public virtual bool IsActive { get; set; } = true;
    public virtual bool IsHidden { get; set; } = false;
    public virtual bool UseWithContact { get; set; }

}