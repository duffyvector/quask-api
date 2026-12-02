using System;
using System.Collections.Generic;

namespace vectorapp.Configuration.Dtos;

/// <summary>
/// Request DTO for image editing operations
/// Supports color changes, feature additions, and element replacement
/// </summary>
public class ImageEditRequestDto
{
    /// <summary>
    /// The base image to edit (base64 encoded)
    /// </summary>
    public string ImageBase64 { get; set; }

    /// <summary>
    /// Original filename for reference
    /// </summary>
    public string FileName { get; set; }

    /// <summary>
    /// Type of edit operation: "modify_color", "add_feature", "replace_element"
    /// </summary>
    public string EditTask { get; set; }

    /// <summary>
    /// The object to target for editing (e.g., "windows", "front_door", "shutters")
    /// </summary>
    public string TargetObject { get; set; }

    /// <summary>
    /// Task-specific parameters as JSON string
    /// For modify_color: { "current_color": "white", "new_color": "navy_blue", "confidence_threshold": 0.85 }
    /// For add_feature: { "feature": "grids", "grid_pattern": "6x6", "line_color": "black" }
    /// For replace_element: { "replacement_source": "stock_photo_url", "blend_seamlessly": true }
    /// </summary>
    public string TaskParameters { get; set; }

    /// <summary>
    /// Additional editing instructions or context
    /// </summary>
    public string EditingInstructions { get; set; }

    /// <summary>
    /// Quality level: "standard", "high", "ultra"
    /// </summary>
    public string QualityLevel { get; set; } = "high";
}

/// <summary>
/// Color modification parameters
/// </summary>
public class ColorModificationParams
{
    public string CurrentColor { get; set; }
    public string NewColor { get; set; }
    public float ConfidenceThreshold { get; set; } = 0.85f;
    public bool PreserveLighting { get; set; } = true;
}

/// <summary>
/// Feature addition parameters
/// </summary>
public class FeatureAdditionParams
{
    public string Feature { get; set; } // "grids", "shutters", "trim", etc.
    public string GridPattern { get; set; } // "6x6", "4x4", "custom"
    public string LineColor { get; set; }
    public float LineThickness { get; set; } = 1.0f;
    public string Style { get; set; } // "modern", "traditional", "contemporary"
}

/// <summary>
/// Element replacement parameters
/// </summary>
public class ElementReplacementParams
{
    public string ReplacementSource { get; set; } // URL to stock photo or reference image
    public bool BlendSeamlessly { get; set; } = true;
    public float BlendingIntensity { get; set; } = 0.8f;
    public string FittingMethod { get; set; } // "scale", "crop", "stretch", "smart_fit"
    public bool AdjustLighting { get; set; } = true;
}
