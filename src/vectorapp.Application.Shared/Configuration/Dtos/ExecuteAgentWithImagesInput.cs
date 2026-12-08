using System;
using System.Collections.Generic;

namespace vectorapp.Configuration.Dtos;

/// <summary>
/// Input for executing an agent with optional image support.
/// Allows passing images along with the user prompt for agents that support image analysis.
/// Images are sent as base64-encoded data with MIME type information.
/// </summary>
public class ExecuteAgentWithImagesInput
{
    /// <summary>
    /// The dataset/agent ID to execute
    /// </summary>
    public Guid DatasetId { get; set; }

    /// <summary>
    /// The user's text prompt/question
    /// </summary>
    public string UserPrompt { get; set; }

    /// <summary>
    /// Optional chat session ID for maintaining conversation continuity.
    /// Used by WebChat agents to access conversation history and context.
    /// </summary>
    public Guid? ChatSessionId { get; set; }

    /// <summary>
    /// Optional contact to associate with this conversation.
    /// Stored only when the dataset UseWithContact flag is true.
    /// </summary>
    public Guid? ContactId { get; set; }

    /// <summary>
    /// Images to include with the prompt.
    /// The agent can use these images to answer questions about them.
    /// </summary>
    public List<ImageInputDto> Images { get; set; } = new();
}

/// <summary>
/// Represents an image being sent to the agent for analysis.
/// Images should be sent as base64-encoded data.
/// </summary>
public class ImageInputDto
{
    /// <summary>
    /// Base64-encoded image data.
    /// Should be the raw base64 string without the "data:image/..." prefix.
    /// Example: "iVBORw0KGgoAAAANSUhEUgAA..."
    /// </summary>
    public string ImageBase64 { get; set; }

    /// <summary>
    /// MIME type of the image.
    /// Supported types: "image/jpeg", "image/png", "image/webp", "image/gif", "image/bmp", "image/tiff"
    /// Example: "image/png"
    /// </summary>
    public string MimeType { get; set; }

    /// <summary>
    /// Original filename of the image (for reference/logging).
    /// Example: "screenshot.png"
    /// </summary>
    public string FileName { get; set; }

    /// <summary>
    /// Image width in pixels (optional, for informational purposes).
    /// If provided, helps the system understand the image dimensions.
    /// </summary>
    public int? Width { get; set; }

    /// <summary>
    /// Image height in pixels (optional, for informational purposes).
    /// If provided, helps the system understand the image dimensions.
    /// </summary>
    public int? Height { get; set; }
}
