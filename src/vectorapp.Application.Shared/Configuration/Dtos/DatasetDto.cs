using System;
using System.ComponentModel.DataAnnotations;
using Abp.Application.Services.Dto;

namespace vectorapp.Configuration.Dtos;

public class DatasetDto : EntityDto<Guid>
{
    public string Name { get; set; }

    public string ConnectionType { get; set; }
    public string AIEndPoint { get; set; }
    public string AgentType { get; set; } = "SqlQuery"; // Default to backward compatibility

    public string AgentConfiguration { get; set; }

    public string OutputTemplate { get; set; }
    public string PromptHints { get; set; }
    public string AgentLogic { get; set; }

    /// <summary>
    /// Dynamic string replacements for query expansion (stored as JSON).
    /// Array of name-value pairs: [{"name": "your showroom", "value": "showroom locations store"}, ...]
    /// Used by ExpandQuery to dynamically replace terms in user prompts.
    /// </summary>
    public string StringReplacements { get; set; }
    public string EmailCC { get; set; }
    public string ReportHeader { get; set; }
    public string ReportFooter { get; set; }
    public string ReportFilename { get; set; }
    public string AIModel { get; set; }
    public virtual Guid? EmailTemplateId { get; set; }

    /// <summary>
    /// Dynamic archive path template for HTML reports in Blob Storage.
    /// Supports context variable substitution using {{variableName}} format.
    /// 
    /// Default: "aireports/{{franchiseNumber}}/{{reportName}}/{{year}}/{{month}}"
    /// 
    /// Examples:
    /// - "aireports/{{franchiseNumber}}/{{reportName}}/{{year}}/{{month}}"
    ///   Result: /aireports/F001/SalesReport/2025/06/
    /// 
    /// - "reports/{{year}}/{{month}}/{{franchiseNumber}}"
    ///   Result: /reports/2025/06/F001/
    /// 
    /// - "archives/{{department}}/{{reportName}}/{{quarter}}"
    ///   Result: /archives/Sales/SalesReport/Q2/
    /// </summary>
    public string ArchivePathTemplate { get; set; }
    public Guid? StorageConnectionId { get; set; }
    public virtual bool IsActive { get; set; } = true;
    public virtual bool IsHidden { get; set; } = false;
    public virtual bool UseWithContact { get; set; }

}