using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Abp.Domain.Entities.Auditing;
using Abp.Domain.Entities;
using Abp.Auditing;

namespace vectorapp.Configuration;

[Table("Datasets")]
[Audited]
public class Dataset : FullAuditedEntity<Guid>, IMayHaveTenant
{
    public int? TenantId { get; set; }

    [Required]
    [StringLength(DatasetConsts.MaxNameLength, MinimumLength = DatasetConsts.MinNameLength)]
    public virtual string Name { get; set; }

    [Required]
    public virtual string SystemPrompt { get; set; }

    public virtual string ConnectionString { get; set; }

    [Required]
    [StringLength(DatasetConsts.MaxConnectionTypeLength, MinimumLength = DatasetConsts.MinConnectionTypeLength)]
    public virtual string ConnectionType { get; set; }

    [Required]
    [StringLength(DatasetConsts.MaxConnectionTypeLength, MinimumLength = DatasetConsts.MinConnectionTypeLength)]
    public virtual string AIEndPoint { get; set; }

    /// <summary>
    /// Defines the type of agent and how its output should be interpreted.
    /// Values: "SqlQuery", "Dashboard", "WebChat", "Report", "Api"
    /// </summary>
    [Required]
    [StringLength(50)]
    public virtual string AgentType { get; set; } = "SqlQuery"; // Default to backward compatibility

    /// <summary>
    /// Additional configuration specific to the agent type (stored as JSON).
    /// For Dashboard: chart types, layout preferences
    /// For WebChat: conversation memory, context window
    /// For Api: endpoint templates, response format
    /// </summary>
    public virtual string AgentConfiguration { get; set; }

    /// <summary>
    /// For Dashboard agents: stores the generated HTML/CSS/JS template
    /// For WebChat agents: conversation system prompt
    /// For Api agents: OpenAPI spec or endpoint definitions
    /// </summary>
    public virtual string OutputTemplate { get; set; }

    public virtual string PromptHints { get; set; }

    /// <summary>
    /// Declarative logic configuration for WebChat agents (stored as JSON).
    /// Defines how the agent should process user input and route to different handlers.
    /// This replaces hard-coded C# logic with configuration-driven decision trees.
    /// Example: appointment scheduling, RAG routing, custom business logic
    /// </summary>
    public virtual string AgentLogic { get; set; }

    /// <summary>
    /// Dynamic string replacements for query expansion (stored as JSON).
    /// Array of name-value pairs: [{"name": "your showroom", "value": "showroom locations store"}, ...]
    /// Used by ExpandQuery to dynamically replace terms in user prompts.
    /// </summary>
    public virtual string StringReplacements { get; set; }
    [StringLength(1000)]
    public virtual string EmailCC { get; set; }
    public virtual string ReportHeader { get; set; }
    public virtual string ReportFooter { get; set; }

    [StringLength(200)]
    public virtual string ReportFilename { get; set; }

    [StringLength(30)]
    public virtual string AIModel { get; set; }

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
    /// 
    /// Available variables (from ContextArray):
    /// - {{franchiseNumber}}  - Franchise identifier
    /// - {{reportName}}       - Report name/type
    /// - {{year}}             - Current year (auto)
    /// - {{month}}            - Current month (auto)
    /// - {{quarter}}          - Custom quarter variable
    /// - {{department}}       - Custom department variable
    /// - Any custom context variable
    /// 
    /// If not specified, defaults to: "aireports/{{franchiseNumber}}/{{reportName}}/{{year}}/{{month}}"
    /// </summary>
    [StringLength(500)]
    public virtual string ArchivePathTemplate { get; set; }

    public virtual Guid? StorageConnectionId { get; set; }

    public virtual bool IsActive { get; set; } = true;  
    public virtual bool IsHidden { get; set; } = false;

    /// <summary>
    /// When true, AskAI can associate new conversations for this dataset with a Contact.
    /// </summary>
    public virtual bool UseWithContact { get; set; }
}


