namespace vectorapp.Configuration;

/// <summary>
/// Constants for different AI agent types in the system.
/// Each agent type determines how the AI prompt is processed and what type of output is generated.
/// </summary>
public static class AgentTypeConsts
{
    /// <summary>
    /// SQL Query Agent - Generates SQL queries from natural language.
    /// Returns: SQL SELECT statements
    /// Output Format: SqlQueryResultDto with data or CSV export
    /// </summary>
    public const string SqlQuery = "SqlQuery";

    /// <summary>
    /// Dashboard Agent - Generates complete interactive dashboards.
    /// Returns: HTML/CSS/JavaScript with embedded visualizations
    /// Output Format: HTML page with Chart.js/D3.js visualizations
    /// </summary>
    public const string Dashboard = "Dashboard";

    /// <summary>
    /// WebChat Agent - Conversational AI for data exploration.
    /// Returns: Natural language responses with embedded data
    /// Output Format: Chat messages with optional data tables
    /// </summary>
    public const string WebChat = "WebChat";

    /// <summary>
    /// Report Agent - Generates formatted business reports.
    /// Returns: PDF or HTML reports with multiple sections
    /// Output Format: Structured report document
    /// </summary>
    public const string Report = "Report";

    /// <summary>
    /// API Agent - Generates RESTful API endpoints.
    /// Returns: API specification and implementation code
    /// Output Format: OpenAPI spec + endpoint definitions
    /// </summary>
    public const string Api = "Api";

    /// <summary>
    /// Analytics Agent - Performs statistical analysis and predictions.
    /// Returns: Analysis results with insights and recommendations
    /// Output Format: JSON with metrics, trends, and predictions
    /// </summary>
    public const string Analytics = "Analytics";

    /// <summary>
    /// Image Agent - Analyzes images and generates AI-driven insights.
    /// Input: Single image file or multiple images
    /// Returns: AI analysis of the image(s) with descriptions and insights
    /// Output Format: Image analysis with generated insights and metadata
    /// </summary>
    public const string Image = "Image";

    /// <summary>
    /// ImageEdit Agent - Modifies and edits images using AI.
    /// Input: Single image file with editing instructions
    /// Returns: Edited image with applied modifications
    /// Output Format: Edited image URL + quality metrics
    /// </summary>
    public const string ImageEdit = "ImageEdit";

    /// <summary>
    /// VisionMask Agent - Detects and masks objects in images using Azure Computer Vision.
    /// Input: Single image file or multiple images
    /// Returns: Mask coordinates, bounding boxes, and object detection metadata
    /// Output Format: Structured mask data with confidence scores and properties
    /// </summary>
    public const string VisionMask = "VisionMask";

    /// <summary>
    /// All supported agent types
    /// </summary>
    public static readonly string[] AllTypes = new[]
    {
        SqlQuery,
        Dashboard,
        WebChat,
        Report,
        Api,
        Analytics,
        Image,
        ImageEdit,
        VisionMask
    };
}
