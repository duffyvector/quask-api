using System;
using System.Collections.Generic;

namespace vectorapp.Configuration.Dtos;

/// <summary>
/// Represents the result of AI image classification.
/// Used when Vision AI analyzes an image and categorizes it for routing.
/// </summary>
public class ImageClassificationResultDto
{
    /// <summary>
    /// The primary classification/issue type identified in the image
    /// Examples: "cracked_window", "leak", "seal_failure", "wont_slide", "draft"
    /// </summary>
    public string ClassificationId { get; set; }

    /// <summary>
    /// Human-readable name of the classification
    /// Examples: "Window is Cracked", "Water Leak", "Seal Failure", "Window Won't Slide"
    /// </summary>
    public string ClassificationName { get; set; }

    /// <summary>
    /// Detailed description of the issue found
    /// </summary>
    public string Description { get; set; }

    /// <summary>
    /// Confidence score (0-1) for this classification
    /// Example: 0.92 means 92% confident this is a cracked window
    /// </summary>
    public float Confidence { get; set; }

    /// <summary>
    /// Alternative classifications if the AI detected multiple possible issues
    /// Sorted by confidence (highest first)
    /// </summary>
    public List<AlternativeClassificationDto> Alternatives { get; set; } = new();

    /// <summary>
    /// Severity level of the issue (Critical, High, Medium, Low)
    /// Used to prioritize routing and response
    /// </summary>
    public string Severity { get; set; }

    /// <summary>
    /// URL to the uploaded/analyzed image
    /// </summary>
    public string ImageUrl { get; set; }

    /// <summary>
    /// Metadata from the image analysis
    /// Can include: area of damage, estimated size, location on window, etc.
    /// </summary>
    public Dictionary<string, object> AnalysisMetadata { get; set; } = new();

    /// <summary>
    /// Recommended next steps or path to route to
    /// Examples: "schedule_repair", "faq_window_cracks", "warranty_claim"
    /// </summary>
    public string RecommendedPath { get; set; }

    /// <summary>
    /// Context variables for routing to the correct GuidedFlow topic or Logic path
    /// Example: { "issue_type": "cracked", "location": "frame", "size": "large" }
    /// </summary>
    public Dictionary<string, string> RoutingContext { get; set; } = new();
}

/// <summary>
/// Represents an alternative classification if multiple issues detected
/// </summary>
public class AlternativeClassificationDto
{
    public string ClassificationId { get; set; }
    public string ClassificationName { get; set; }
    public float Confidence { get; set; }
    public string Description { get; set; }
}

/// <summary>
/// Window-specific issue classifications
/// </summary>
public static class WindowIssueClassifications
{
    public const string CrackedWindow = "cracked_window";
    public const string WaterLeak = "water_leak";
    public const string SealFailure = "seal_failure";
    public const string WontSlide = "wont_slide";
    public const string Draft = "draft";
    public const string FoggedGlass = "fogged_glass";
    public const string BrokenHardware = "broken_hardware";
    public const string FrameDamage = "frame_damage";
    public const string Unknown = "unknown";

    public static readonly Dictionary<string, string> ClassificationNames = new()
    {
        { CrackedWindow, "Window is Cracked" },
        { WaterLeak, "Water Leak" },
        { SealFailure, "Seal Failure" },
        { WontSlide, "Window Won't Slide" },
        { Draft, "Air Draft / Infiltration" },
        { FoggedGlass, "Fogged/Condensed Glass" },
        { BrokenHardware, "Broken Hardware" },
        { FrameDamage, "Frame Damage" },
        { Unknown, "Unable to Classify" }
    };

    public static readonly Dictionary<string, string> SeverityLevels = new()
    {
        { CrackedWindow, "High" },
        { WaterLeak, "Critical" },
        { SealFailure, "Medium" },
        { WontSlide, "Medium" },
        { Draft, "Low" },
        { FoggedGlass, "Low" },
        { BrokenHardware, "Medium" },
        { FrameDamage, "High" },
        { Unknown, "Medium" }
    };

    /// <summary>
    /// Maps classifications to recommended GuidedFlow topics or Logic paths
    /// </summary>
    public static readonly Dictionary<string, string> RecommendedPaths = new()
    {
        { CrackedWindow, "window_crack_troubleshooting" },
        { WaterLeak, "window_leak_repair" },
        { SealFailure, "window_seal_replacement" },
        { WontSlide, "window_operation_fix" },
        { Draft, "window_weatherization" },
        { FoggedGlass, "fogged_glass_replacement" },
        { BrokenHardware, "hardware_replacement" },
        { FrameDamage, "frame_repair_assessment" },
        { Unknown, "general_window_support" }
    };
}

/// <summary>
/// Input for image classification action
/// Tells Vision AI what to look for in the image
/// </summary>
public class ImageClassificationInputDto
{
    /// <summary>
    /// The image to classify (base64 encoded)
    /// </summary>
    public string ImageBase64 { get; set; }

    /// <summary>
    /// MIME type of the image
    /// </summary>
    public string MimeType { get; set; }

    /// <summary>
    /// Custom prompt for classification
    /// If null, uses default window issue analysis prompt
    /// </summary>
    public string ClassificationPrompt { get; set; }

    /// <summary>
    /// List of possible classifications to look for
    /// If specified, narrows AI analysis scope
    /// </summary>
    public List<string> ExpectedClassifications { get; set; } = new();

    /// <summary>
    /// Minimum confidence threshold to accept a classification (0-1)
    /// If confidence below this, returns "Unknown"
    /// </summary>
    public float MinimumConfidenceThreshold { get; set; } = 0.70f;
}
