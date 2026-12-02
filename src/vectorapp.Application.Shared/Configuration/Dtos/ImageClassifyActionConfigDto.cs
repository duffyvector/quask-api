using System;
using System.Collections.Generic;

namespace vectorapp.Configuration.Dtos;

/// <summary>
/// Configuration for image_classify action in declarative logic
/// Routes based on AI-detected image classification
/// </summary>
public class ImageClassifyActionConfigDto
{
    /// <summary>
    /// Domain for classification (e.g., "window_issues", "product_defects", "damage_assessment")
    /// Determines what AI should look for in the image
    /// </summary>
    public string ClassificationDomain { get; set; }

    /// <summary>
    /// List of possible classifications to look for
    /// Narrows the AI's classification scope
    /// Example: ["cracked_window", "water_leak", "seal_failure", "wont_slide"]
    /// </summary>
    public List<string> ExpectedClassifications { get; set; } = new();

    /// <summary>
    /// Minimum confidence threshold (0-1) to accept a classification
    /// If AI confidence below this, returns "unknown"
    /// Default: 0.70 (70% confidence required)
    /// </summary>
    public float MinimumConfidenceThreshold { get; set; } = 0.70f;

    /// <summary>
    /// Custom prompt for the Vision AI
    /// If null, uses default domain-specific prompt
    /// Example: "Analyze this window image. Is it cracked, leaking, has seal failure, or won't slide?"
    /// </summary>
    public string AnalysisPrompt { get; set; }

    /// <summary>
    /// Output variable name to store classification result
    /// Gets populated with ImageClassificationResultDto
    /// </summary>
    public string OutputVar { get; set; } = "classificationResult";

    /// <summary>
    /// If true, stops action execution if classification fails
    /// If false, returns "unknown" classification and continues
    /// </summary>
    public bool StopOnError { get; set; } = false;
}
