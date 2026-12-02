using System;
using System.Collections.Generic;

namespace vectorapp.Configuration.Dtos;

/// <summary>
/// Base response from any AI agent
/// </summary>
public class AgentResponseDto
{
    public string AgentType { get; set; }
    public string UserPrompt { get; set; }
    public DateTime GeneratedAt { get; set; } = DateTime.UtcNow;
    public bool Success { get; set; }
    public string ErrorMessage { get; set; }
}

/// <summary>
/// Response from SQL Query agent
/// </summary>
public class SqlQueryAgentResponseDto : AgentResponseDto
{
    public SqlQueryAgentResponseDto()
    {
        AgentType = "SqlQuery";
    }

    public string Sql { get; set; }
    public List<Dictionary<string, object>> Data { get; set; }
    public int TotalRowCount { get; set; }
    public bool IsExportedToCsv { get; set; }
    public string CsvFileUrl { get; set; }
    public string Message { get; set; }
}

/// <summary>
/// Backward compatibility DTO for existing SQL query endpoint
/// </summary>
public class SqlQueryResultDto
{
    public string Sql { get; set; }
    public List<Dictionary<string, object>> Data { get; set; }
    public int TotalRowCount { get; set; }
    public bool IsExportedToCsv { get; set; }
    public string CsvFileUrl { get; set; }
    public string Message { get; set; }
}

/// <summary>
/// Response from Dashboard agent
/// </summary>
public class DashboardAgentResponseDto : AgentResponseDto
{
    public DashboardAgentResponseDto()
    {
        AgentType = "Dashboard";
    }

    public Guid DashboardId { get; set; }
    public string DashboardName { get; set; }
    public string HtmlContent { get; set; }
    public string PreviewUrl { get; set; }
    public List<DashboardComponentDto> Components { get; set; }
    public string DataEndpoint { get; set; }
}

public class DashboardComponentDto
{
    public string Type { get; set; } // "kpi-card", "bar-chart", "line-chart", "table", "gauge"
    public string Title { get; set; }
    public string SqlQuery { get; set; }
    public Dictionary<string, object> Configuration { get; set; }
    public GridPosition Position { get; set; }
}

public class GridPosition
{
    public int Row { get; set; }
    public int Column { get; set; }
    public int Width { get; set; } = 12; // Bootstrap grid (1-12)
    public int Height { get; set; } = 1; // Grid rows
}

/// <summary>
/// Response from WebChat agent
/// </summary>
public class WebChatAgentResponseDto : AgentResponseDto
{
    public WebChatAgentResponseDto()
    {
        AgentType = "WebChat";
    }

    public string MessageText { get; set; }
    public Guid ChatSessionId { get; set; }
    public List<Dictionary<string, object>> EmbeddedData { get; set; }
    public bool HasData { get; set; }
    public List<string> SuggestedFollowUps { get; set; }
    public string ConversationId { get; set; }

    /// <summary>
    /// Source references for the knowledge chunks used in this response.
    /// Allows users to verify information and access original sources.
    /// </summary>
    public List<SourceReferenceDto> SourceReferences { get; set; } = new();

    /// <summary>
    /// Available locations for appointment scheduling (when applicable)
    /// </summary>
    public List<AvailableLocationDto> AvailableLocations { get; set; } = new();

    /// <summary>
    /// Debug metadata included when debug mode is enabled.
    /// Contains execution traces, condition evaluations, and state information.
    /// </summary>
    public DebugMetadataDto Debug { get; set; }

    /// <summary>
    /// Images included in the user's question/prompt.
    /// Can be used to answer questions about the images.
    /// </summary>
    public List<WebChatImageDto> Images { get; set; } = new();
}

/// <summary>
/// Represents an available location for appointment scheduling
/// </summary>
public class AvailableLocationDto
{
    public int Id { get; set; }
    public string Code { get; set; }
    public string Name { get; set; }
    public string Description { get; set; }
    public string Address { get; set; }
    public string Phone { get; set; }
}

/// <summary>
/// Reference to a source document used in the RAG response
/// </summary>
public class SourceReferenceDto
{
    /// <summary>
    /// The URL or path to the original source (e.g., https://example.com/page)
    /// </summary>
    public string Source { get; set; }

    /// <summary>
    /// The type of source (WebCrawl, Manual, FAQ)
    /// </summary>
    public string SourceType { get; set; }

    /// <summary>
    /// The actual chunk text that was used
    /// </summary>
    public string ChunkText { get; set; }

    /// <summary>
    /// Similarity score (0-1) indicating how relevant this chunk is to the query
    /// </summary>
    public float SimilarityScore { get; set; }

    /// <summary>
    /// Display-friendly title for the source (extracted from URL or metadata)
    /// </summary>
    public string SourceTitle { get; set; }
}

/// <summary>
/// Response from Report agent
/// </summary>
public class ReportAgentResponseDto : AgentResponseDto
{
    public ReportAgentResponseDto()
    {
        AgentType = "Report";
    }

    public Guid ReportId { get; set; }
    public string ReportTitle { get; set; }
    public string FileUrl { get; set; }
    public string FileFormat { get; set; } // Html, Pdf, Word
    public List<ReportSectionDto> Sections { get; set; }
}

public class ReportSectionDto
{
    public string Title { get; set; }
    public string Content { get; set; }
    public string SqlQuery { get; set; }
    public List<Dictionary<string, object>> Data { get; set; }
}

/// <summary>
/// Response from API agent
/// </summary>
public class ApiAgentResponseDto : AgentResponseDto
{
    public ApiAgentResponseDto()
    {
        AgentType = "Api";
    }

    public string OpenApiSpec { get; set; }
    public List<ApiEndpointDto> Endpoints { get; set; }
    public string BaseUrl { get; set; }
}

public class ApiEndpointDto
{
    public string Path { get; set; }
    public string Method { get; set; }
    public string Description { get; set; }
    public string SqlQuery { get; set; }
    public Dictionary<string, string> Parameters { get; set; }
}

/// <summary>
/// Response from Analytics agent
/// </summary>
public class AnalyticsAgentResponseDto : AgentResponseDto
{
    public AnalyticsAgentResponseDto()
    {
        AgentType = "Analytics";
    }

    public string AnalysisSummary { get; set; }
    public Dictionary<string, object> Metrics { get; set; }
    public List<TrendDto> Trends { get; set; }
    public List<InsightDto> Insights { get; set; }
    public List<Dictionary<string, object>> RawData { get; set; }
}

public class TrendDto
{
    public string Metric { get; set; }
    public string Direction { get; set; } // "Up", "Down", "Stable"
    public double ChangePercent { get; set; }
    public string Timeframe { get; set; }
}

public class InsightDto
{
    public string Type { get; set; } // "Opportunity", "Risk", "Anomaly"
    public string Description { get; set; }
    public string Severity { get; set; } // "High", "Medium", "Low"
    public List<string> RecommendedActions { get; set; }
}

/// <summary>
/// Response from Image agent
/// Analyzes images and generates AI-driven insights, descriptions, or classifications
/// </summary>
public class ImageAgentResponseDto : AgentResponseDto
{
    public ImageAgentResponseDto()
    {
        AgentType = "Image";
    }

    /// <summary>
    /// The main analysis text from the AI (description only)
    /// Extracted from the JSON response for simple display
    /// </summary>
    public string AnalysisText { get; set; }

    /// <summary>
    /// Human-readable markdown synopsis of the analysis
    /// Includes formatted description, detected objects, tags, and suggested follow-ups
    /// Ideal for displaying in the UI
    /// </summary>
    public string AnalysisMarkdown { get; set; }

    /// <summary>
    /// Raw JSON analysis from the AI
    /// Contains complete structured data including detailed objects, properties, and metadata
    /// Use this for programmatic access to detailed analysis results
    /// </summary>
    public string RawJsonAnalysis { get; set; }

    /// <summary>
    /// URL or storage path to the input image
    /// </summary>
    public string ImageUrl { get; set; }

    /// <summary>
    /// Optional: URL to an AI-generated image (if image generation was performed)
    /// </summary>
    public string GeneratedImageUrl { get; set; }

    /// <summary>
    /// Metadata extracted from the image analysis
    /// Can include: objects detected, colors, composition, sentiment, etc.
    /// </summary>
    public Dictionary<string, object> ImageMetadata { get; set; } = new();

    /// <summary>
    /// Tags or labels extracted from image analysis
    /// </summary>
    public List<string> Tags { get; set; } = new();

    /// <summary>
    /// Confidence scores for detected elements (0-1)
    /// </summary>
    public List<ImageDetectionDto> Detections { get; set; } = new();

    /// <summary>
    /// AI-generated follow-up prompts for further analysis
    /// </summary>
    public List<string> SuggestedFollowUps { get; set; } = new();

    /// <summary>
    /// Whether the image contains sensitive content
    /// </summary>
    public bool ContainsSensitiveContent { get; set; }

    /// <summary>
    /// Processing time in milliseconds
    /// </summary>
    public long ProcessingTimeMs { get; set; }
}

/// <summary>
/// Represents a detection in an image (object, face, text, etc.)
/// </summary>
public class ImageDetectionDto
{
    /// <summary>
    /// Type of detection: "object", "text", "face", "scene", etc.
    /// </summary>
    public string Type { get; set; }

    /// <summary>
    /// Description of what was detected
    /// </summary>
    public string Label { get; set; }

    /// <summary>
    /// Confidence score (0-1)
    /// </summary>
    public float Confidence { get; set; }

    /// <summary>
    /// Optional bounding box coordinates (x, y, width, height) if applicable
    /// </summary>
    public BoundingBoxDto BoundingBox { get; set; }

    /// <summary>
    /// Additional properties specific to this detection
    /// </summary>
    public Dictionary<string, object> Properties { get; set; } = new();
}

/// <summary>
/// Bounding box for detected objects in images
/// </summary>
public class BoundingBoxDto
{
    public float X { get; set; }
    public float Y { get; set; }
    public float Width { get; set; }
    public float Height { get; set; }
}

/// <summary>
/// Response from Image Edit agent
/// Edits and transforms images using Azure Foundry FLUX.2 Pro
/// Supports single image editing and two-reference image editing
/// </summary>
public class ImageEditResponseDto : AgentResponseDto
{
    public ImageEditResponseDto()
    {
        AgentType = "ImageEdit";
    }

    /// <summary>
    /// URL to the original input image
    /// </summary>
    public string OriginalImageUrl { get; set; }

    /// <summary>
    /// URL to the reference image (for two-reference editing)
    /// </summary>
    public string ReferenceImageUrl { get; set; }

    /// <summary>
    /// URL to the edited/generated image
    /// </summary>
    public string EditedImageUrl { get; set; }

    /// <summary>
    /// Base64-encoded edited image data (if available)
    /// </summary>
    public string EditedImageBase64 { get; set; }

    /// <summary>
    /// Type of edit performed
    /// Examples: "modify_color", "add_feature", "replace_element", "general_edit"
    /// </summary>
    public string EditTaskPerformed { get; set; }

    /// <summary>
    /// Target object that was edited
    /// Examples: "windows", "door", "shutters", "element"
    /// </summary>
    public string EditTargetObject { get; set; }

    /// <summary>
    /// Quality score of the edited image (0-1)
    /// </summary>
    public float EditQualityScore { get; set; }

    /// <summary>
    /// Confidence level in the edit (0-1)
    /// </summary>
    public float EditConfidence { get; set; }

    /// <summary>
    /// Description of what was edited
    /// </summary>
    public string EditDescription { get; set; }

    /// <summary>
    /// Metadata about the editing process
    /// </summary>
    public Dictionary<string, object> EditMetadata { get; set; } = new();

    /// <summary>
    /// Raw API response from Azure Foundry
    /// </summary>
    public string RawApiResponse { get; set; }

    /// <summary>
    /// Processing time in milliseconds
    /// </summary>
    public long ProcessingTimeMs { get; set; }
}

/// <summary>
/// Represents an image included in a WebChat message
/// </summary>
public class WebChatImageDto
{
    /// <summary>
    /// Base64-encoded image data
    /// </summary>
    public string ImageBase64 { get; set; }

    /// <summary>
    /// MIME type of the image (e.g., "image/png", "image/jpeg")
    /// </summary>
    public string MimeType { get; set; }

    /// <summary>
    /// Original filename of the image
    /// </summary>
    public string FileName { get; set; }

    /// <summary>
    /// Storage URL after being saved to Azure Blob Storage
    /// Populated after image is uploaded
    /// </summary>
    public string StorageUrl { get; set; }

    /// <summary>
    /// Width of the image in pixels
    /// </summary>
    public int? Width { get; set; }

    /// <summary>
    /// Height of the image in pixels
    /// </summary>
    public int? Height { get; set; }
}

/// <summary>
/// Response from Vision Mask agent
/// Detects and masks objects in images using Azure Computer Vision API
/// Provides mask coordinates, bounding boxes, confidence scores, and metadata
/// </summary>
public class VisionMaskResponseDto : AgentResponseDto
{
    public VisionMaskResponseDto()
    {
        AgentType = "VisionMask";
    }

    /// <summary>
    /// URL or storage path to the analyzed image
    /// </summary>
    public string ImageUrl { get; set; }

    /// <summary>
    /// List of detected masks (objects with bounding boxes and coordinates)
    /// </summary>
    public List<VisionMaskObjectDto> Masks { get; set; } = new();

    /// <summary>
    /// Metadata about the mask analysis
    /// Can include: image dimensions, object counts, analysis type, etc.
    /// </summary>
    public Dictionary<string, object> Metadata { get; set; } = new();

    /// <summary>
    /// Raw JSON response from Azure Computer Vision API
    /// Contains complete structured data for programmatic access
    /// </summary>
    public string RawJsonAnalysis { get; set; }

    /// <summary>
    /// Processing time in milliseconds
    /// </summary>
    public long ProcessingTimeMs { get; set; }
}

/// <summary>
/// Represents a detected and masked object in an image
/// </summary>
public class VisionMaskObjectDto
{
    /// <summary>
    /// Unique identifier for this mask
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Label or name of the detected object
    /// </summary>
    public string Label { get; set; }

    /// <summary>
    /// Confidence score (0-1) of the detection
    /// </summary>
    public float Confidence { get; set; }

    /// <summary>
    /// Bounding box coordinates for the mask
    /// </summary>
    public VisionMaskCoordinatesDto Coordinates { get; set; }

    /// <summary>
    /// Additional properties specific to this detection
    /// </summary>
    public Dictionary<string, string> Properties { get; set; } = new();

    /// <summary>
    /// Image index (for multi-image analysis)
    /// </summary>
    public int ImageIndex { get; set; } = 0;
}

/// <summary>
/// Bounding box coordinates for a mask
/// </summary>
public class VisionMaskCoordinatesDto
{
    /// <summary>
    /// X coordinate of the top-left corner
    /// </summary>
    public int X { get; set; }

    /// <summary>
    /// Y coordinate of the top-left corner
    /// </summary>
    public int Y { get; set; }

    /// <summary>
    /// Width of the bounding box
    /// </summary>
    public int Width { get; set; }

    /// <summary>
    /// Height of the bounding box
    /// </summary>
    public int Height { get; set; }

    /// <summary>
    /// Center X coordinate
    /// </summary>
    public double CenterX => X + (Width / 2.0);

    /// <summary>
    /// Center Y coordinate
    /// </summary>
    public double CenterY => Y + (Height / 2.0);

    /// <summary>
    /// Area of the bounding box
    /// </summary>
    public double Area => Width * Height;
}
