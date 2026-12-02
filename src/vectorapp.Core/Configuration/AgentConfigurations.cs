using System.Collections.Generic;

namespace vectorapp.Configuration;

/// <summary>
/// Base configuration for all agent types
/// </summary>
public abstract class AgentConfigurationBase
{
    public string AgentType { get; set; }
    public int MaxTokens { get; set; } = 2048;
    public double Temperature { get; set; } = 0.7;
}

/// <summary>
/// Configuration for SQL Query agents
/// </summary>
public class SqlQueryAgentConfiguration : AgentConfigurationBase
{
    public SqlQueryAgentConfiguration()
    {
        AgentType = AgentTypeConsts.SqlQuery;
    }

    public int MaxRowsInJson { get; set; } = 1000;
    public int CsvExportThreshold { get; set; } = 10000;
    public bool AllowModifyingQueries { get; set; } = false; // INSERT, UPDATE, DELETE
    public List<string> AllowedTables { get; set; }
    public List<string> ForbiddenColumns { get; set; } // PII fields
}

/// <summary>
/// Configuration for Dashboard agents
/// </summary>
public class DashboardAgentConfiguration : AgentConfigurationBase
{
    public DashboardAgentConfiguration()
    {
        AgentType = AgentTypeConsts.Dashboard;
        MaxTokens = 4096; // Dashboards need more tokens
    }

    public string DashboardStyle { get; set; } = "Modern"; // Modern, Classic, Executive, Minimal
    public List<string> PreferredChartTypes { get; set; } = new() { "bar", "line", "pie" };
    public string ColorScheme { get; set; } = "Default"; // Default, Blue, Green, Corporate
    public bool IncludeExportButtons { get; set; } = true;
    public bool EnableDarkMode { get; set; } = true;
    public string ChartLibrary { get; set; } = "ChartJs"; // ChartJs, D3, Plotly
    public int RefreshIntervalSeconds { get; set; } = 0; // 0 = no auto-refresh
}

/// <summary>
/// Configuration for WebChat agents - METADATA-DRIVEN
/// All logic/rules for WebChat come from this configuration (stored as JSON in Dataset.AgentConfiguration)
/// No hard-coded behavior in WebChatAgentExecutor
/// </summary>
public class WebChatAgentConfiguration : AgentConfigurationBase
{
    public WebChatAgentConfiguration()
    {
        AgentType = AgentTypeConsts.WebChat;
        Temperature = 0.8; // More creative for conversation
        QueryExpansions = new Dictionary<string, string>();
        AppointmentKeywords = new List<string>();
        SuggestedFollowUpQuestions = new List<string>();
    }

    // Agent Identity and Personality
    /// <summary>
    /// System message that defines the agent's identity/role
    /// Example: "You are a customer service representative for Window World of Massachusetts"
    /// </summary>
    public string AgentIdentity { get; set; }

    /// <summary>
    /// Conversation style (Professional, Friendly, Technical, etc.)
    /// Used in augmented prompt instructions
    /// </summary>
    public string ConversationStyle { get; set; } = "Professional";

    // RAG Configuration
    /// <summary>
    /// Number of knowledge chunks to retrieve (K-nearest neighbors)
    /// </summary>
    public int TopK { get; set; } = 5;

    /// <summary>
    /// Minimum similarity score threshold for including chunks (0-1)
    /// </summary>
    public float SimilarityThreshold { get; set; } = 0.5f;

    /// <summary>
    /// Query expansion mappings (vague terms to specific terms)
    /// Example: { "your showroom": "showroom locations store addresses" }
    /// </summary>
    public Dictionary<string, string> QueryExpansions { get; set; }

    // Appointment Scheduling
    /// <summary>
    /// Enable appointment scheduling routing based on keywords
    /// </summary>
    public bool EnableAppointmentScheduling { get; set; } = false;

    /// <summary>
    /// Keywords that trigger appointment scheduling flow
    /// Example: ["schedule", "appointment", "book", "reserve"]
    /// </summary>
    public List<string> AppointmentKeywords { get; set; }

    /// <summary>
    /// Appointment scheduling prompt template name
    /// </summary>
    public string AppointmentPromptTemplate { get; set; } = "default";

    // RAG Context Formatting
    /// <summary>
    /// Header text for RAG context section
    /// Default: "=== COMPANY KNOWLEDGE BASE ==="
    /// </summary>
    public string RagContextHeaderFormat { get; set; } = "=== KNOWLEDGE BASE ===";

    /// <summary>
    /// Footer text for RAG context section
    /// Default: "=== END KNOWLEDGE BASE ==="
    /// </summary>
    public string RagContextFooterFormat { get; set; } = "=== END KNOWLEDGE BASE ===";

    /// <summary>
    /// Whether to include source references in the response
    /// </summary>
    public bool IncludeSourceReferences { get; set; } = true;

    // Prompt Building
    /// <summary>
    /// Whether to include agent identity context in the prompt
    /// </summary>
    public bool IncludeAgentIdentityContext { get; set; } = true;

    /// <summary>
    /// Custom prompt template for augmented prompts
    /// Placeholders: {SystemPrompt}, {AgentContext}, {KnowledgeBase}, {UserPrompt}, {Instructions}
    /// </summary>
    public string PromptTemplate { get; set; }

    // Conversation Memory and Follow-ups
    public int ConversationMemoryLimit { get; set; } = 10; // Last N messages
    public bool ShowDataInChat { get; set; } = true;
    public bool AllowFollowUpQuestions { get; set; } = true;

    /// <summary>
    /// Suggested follow-up questions for the user
    /// If empty, executor will use defaults
    /// </summary>
    public List<string> SuggestedFollowUpQuestions { get; set; }

    [System.Obsolete("Use SuggestedFollowUpQuestions instead", false)]
    public List<string> SuggestedQuestions { get; set; }

    public string Personality { get; set; } = "Professional"; // Professional, Friendly, Technical
}

/// <summary>
/// Configuration for Report agents
/// </summary>
public class ReportAgentConfiguration : AgentConfigurationBase
{
    public ReportAgentConfiguration()
    {
        AgentType = AgentTypeConsts.Report;
        MaxTokens = 8192; // Reports need lots of tokens
    }

    public string OutputFormat { get; set; } = "Html"; // Html, Pdf, Word
    public bool IncludeSummary { get; set; } = true;
    public bool IncludeCharts { get; set; } = true;
    public bool IncludeRawData { get; set; } = false;
    public string ReportTemplate { get; set; } // Path to template
    public List<string> Sections { get; set; } // Executive Summary, Details, Appendix
}

/// <summary>
/// Configuration for API agents
/// </summary>
public class ApiAgentConfiguration : AgentConfigurationBase
{
    public ApiAgentConfiguration()
    {
        AgentType = AgentTypeConsts.Api;
    }

    public string ApiVersion { get; set; } = "1.0";
    public bool GenerateOpenApiSpec { get; set; } = true;
    public bool IncludeAuthentication { get; set; } = true;
    public List<string> AllowedHttpMethods { get; set; } = new() { "GET" };
    public string ResponseFormat { get; set; } = "Json"; // Json, Xml, Csv
}

/// <summary>
/// Configuration for Analytics agents
/// </summary>
public class AnalyticsAgentConfiguration : AgentConfigurationBase
{
    public AnalyticsAgentConfiguration()
    {
        AgentType = AgentTypeConsts.Analytics;
    }

    public bool PerformTrendAnalysis { get; set; } = true;
    public bool GeneratePredictions { get; set; } = false;
    public bool IncludeStatistics { get; set; } = true;
    public string AnalysisDepth { get; set; } = "Standard"; // Basic, Standard, Deep
    public List<string> MetricsOfInterest { get; set; }
}
