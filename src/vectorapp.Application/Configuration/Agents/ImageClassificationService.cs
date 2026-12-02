using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;
using Abp.Dependency;
using Abp.Logging;
using Abp.UI;
using Castle.Core.Logging;
using Microsoft.Extensions.Configuration;
using vectorapp.Configuration.Dtos;

namespace vectorapp.Configuration.Agents;

/// <summary>
/// Handles image classification using Vision AI.
/// Analyzes an image and categorizes it for routing to specific support paths.
/// 
/// Example: Analyzes window problem images and classifies as:
/// - cracked_window, water_leak, seal_failure, wont_slide, draft, etc.
/// 
/// Then routes to the appropriate GuidedFlow topic or declarative logic path.
/// </summary>
public interface IImageClassificationService
{
    /// <summary>
    /// Classifies an image and returns structured results for routing
    /// </summary>
    Task<ImageClassificationResultDto> ClassifyImageAsync(
        string imageBase64,
        string domain,
        List<string> expectedClassifications,
        string analysisPrompt,
        float minimumConfidenceThreshold = 0.70f);
}

/// <summary>
/// Implementation using Claude Vision API for image classification
/// </summary>
public class ImageClassificationService : IImageClassificationService, ITransientDependency
{
    private readonly IConfigurationRoot _appConfiguration;
    public ILogger Logger { get; set; } = NullLogger.Instance;

    public ImageClassificationService(
        IAppConfigurationAccessor appConfigurationAccessor)
    {
        _appConfiguration = appConfigurationAccessor.Configuration;
    }

    public async Task<ImageClassificationResultDto> ClassifyImageAsync(
        string imageBase64,
        string domain,
        List<string> expectedClassifications,
        string analysisPrompt,
        float minimumConfidenceThreshold = 0.70f)
    {
        try
        {
            Logger.Info($"ImageClassificationService: Classifying image for domain '{domain}'");

            if (string.IsNullOrWhiteSpace(imageBase64))
                throw new UserFriendlyException("Image data is required for classification.");

            // Build the classification prompt
            var classificationPrompt = BuildClassificationPrompt(
                domain,
                expectedClassifications,
                analysisPrompt);

            // Call Claude Vision API
            var claudeResponse = await CallClaudeVisionAsync(imageBase64, classificationPrompt);

            // Parse the response
            var classificationResult = ParseClassificationResponse(
                claudeResponse,
                domain,
                minimumConfidenceThreshold);

            Logger.Info($"ImageClassificationService: Classification complete - Type: {classificationResult.ClassificationId}, Confidence: {classificationResult.Confidence}");

            return classificationResult;
        }
        catch (UserFriendlyException)
        {
            throw;
        }
        catch (Exception ex)
        {
            Logger.Error($"ImageClassificationService failed: {ex.Message}", ex);
            throw new UserFriendlyException($"Failed to classify image: {ex.Message}");
        }
    }

    /// <summary>
    /// Builds a structured prompt for Claude to classify the image
    /// </summary>
    private string BuildClassificationPrompt(
        string domain,
        List<string> expectedClassifications,
        string analysisPrompt)
    {
        var classificationOptions = domain switch
        {
            "window_issues" => string.Join(", ", WindowIssueClassifications.ClassificationNames.Values),
            _ => string.Join(", ", expectedClassifications)
        };

        var prompt = $@"You are an expert image classification system for {domain}.

ANALYSIS REQUEST:
{analysisPrompt}

CLASSIFICATION OPTIONS:
{classificationOptions}

RESPONSE FORMAT:
Respond with ONLY a JSON object (no markdown, no explanation, just raw JSON) with this structure:
{{
  ""classificationId"": ""<classification_id_key>"",
  ""classificationName"": ""<human_readable_name>"",
  ""confidence"": <0.0_to_1.0>,
  ""severity"": ""<Critical|High|Medium|Low>"",
  ""description"": ""<2-3 sentence detailed description of the issue>"",
  ""alternatives"": [
    {{
      ""classificationId"": ""<alternative_id>"",
      ""classificationName"": ""<alternative_name>"",
      ""confidence"": <0.0_to_1.0>,
      ""description"": ""<short description>""
    }}
  ],
  ""analysisMetadata"": {{
    ""affected_area"": ""<description of where issue is>"",
    ""estimated_severity_impact"": ""<what's at risk>"",
    ""diy_fixable"": <true_or_false>,
    ""urgency"": ""<Immediate|Soon|Can_Wait>""
  }}
}}

IMPORTANT:
- Only respond with the JSON object
- Set confidence between 0.0 and 1.0
- If you cannot classify with confidence > 0.70, use ""unknown"" as classificationId
- Provide 1-3 alternative classifications if possible
- Be specific in the description";

        return prompt;
    }

    /// <summary>
    /// Calls Claude Vision API with image and classification prompt
    /// </summary>
    private async Task<string> CallClaudeVisionAsync(string imageBase64, string prompt)
    {
        var apiKey = _appConfiguration["AI:Anthropic:ApiKey"];
        var endpointUrl = "https://api.anthropic.com/v1/messages";

        if (string.IsNullOrWhiteSpace(apiKey))
            throw new UserFriendlyException("Anthropic API key not configured.");

        using var httpClient = new HttpClient();
        httpClient.DefaultRequestHeaders.Add("x-api-key", apiKey);
        httpClient.DefaultRequestHeaders.Add("anthropic-version", "2023-06-01");

        var requestPayload = new
        {
            model = "claude-opus-4-20250514",
            max_tokens = 1024,
            messages = new[] { new
            {
                role = "user",
                content = new object[]
                {
                    new
                    {
                        type = "image",
                        source = new
                        {
                            type = "base64",
                            media_type = "image/jpeg",
                            data = imageBase64
                        }
                    },
                    new
                    {
                        type = "text",
                        text = prompt
                    }
                }
            }}
        };

        try
        {
            var response = await httpClient.PostAsJsonAsync(endpointUrl, requestPayload);
            var responseContent = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                Logger.Error($"Claude Vision API error: {response.StatusCode} - {responseContent}");
                throw new UserFriendlyException($"Vision API failed: {response.StatusCode}");
            }

            var anthropicResponse = JsonSerializer.Deserialize<AnthropicApiResponse>(responseContent);
            var messageText = anthropicResponse?.content?.FirstOrDefault()?.text?.Trim();

            if (string.IsNullOrWhiteSpace(messageText))
                throw new UserFriendlyException("Vision API returned empty response.");

            return messageText;
        }
        catch (HttpRequestException ex)
        {
            Logger.Error($"HTTP error calling Vision API: {ex.Message}");
            throw new UserFriendlyException($"Failed to connect to Vision API: {ex.Message}");
        }
    }

    /// <summary>
    /// Parses Claude's classification response into a structured DTO
    /// </summary>
    private ImageClassificationResultDto ParseClassificationResponse(
        string claudeResponse,
        string domain,
        float minimumConfidenceThreshold)
    {
        try
        {
            // Extract JSON from response (Claude might add explanation)
            var jsonStart = claudeResponse.IndexOf('{');
            var jsonEnd = claudeResponse.LastIndexOf('}') + 1;

            if (jsonStart < 0 || jsonEnd <= jsonStart)
                throw new Exception("Could not find JSON in response");

            var jsonString = claudeResponse.Substring(jsonStart, jsonEnd - jsonStart);
            var parsed = JsonSerializer.Deserialize<JsonElement>(jsonString);

            var result = new ImageClassificationResultDto
            {
                ClassificationId = GetJsonString(parsed, "classificationId"),
                ClassificationName = GetJsonString(parsed, "classificationName"),
                Description = GetJsonString(parsed, "description"),
                Confidence = GetJsonFloat(parsed, "confidence"),
                Severity = GetJsonString(parsed, "severity")
            };

            // Handle alternatives
            if (parsed.TryGetProperty("alternatives", out var altElement) && altElement.ValueKind == JsonValueKind.Array)
            {
                foreach (var alt in altElement.EnumerateArray())
                {
                    result.Alternatives.Add(new AlternativeClassificationDto
                    {
                        ClassificationId = GetJsonString(alt, "classificationId"),
                        ClassificationName = GetJsonString(alt, "classificationName"),
                        Confidence = GetJsonFloat(alt, "confidence"),
                        Description = GetJsonString(alt, "description")
                    });
                }
            }

            // Handle metadata
            if (parsed.TryGetProperty("analysisMetadata", out var metaElement) && metaElement.ValueKind == JsonValueKind.Object)
            {
                foreach (var prop in metaElement.EnumerateObject())
                {
                    result.AnalysisMetadata[prop.Name] = prop.Value.GetRawText();
                }
            }

            // Check confidence threshold
            if (result.Confidence < minimumConfidenceThreshold)
            {
                Logger.Info($"Classification confidence {result.Confidence} below threshold {minimumConfidenceThreshold}, returning Unknown");
                result.ClassificationId = WindowIssueClassifications.Unknown;
                result.ClassificationName = WindowIssueClassifications.ClassificationNames[WindowIssueClassifications.Unknown];
                result.Severity = WindowIssueClassifications.SeverityLevels[WindowIssueClassifications.Unknown];
            }

            // Set recommended path
            if (domain == "window_issues" && WindowIssueClassifications.RecommendedPaths.ContainsKey(result.ClassificationId))
            {
                result.RecommendedPath = WindowIssueClassifications.RecommendedPaths[result.ClassificationId];
            }

            // Set routing context
            result.RoutingContext["classification_id"] = result.ClassificationId;
            result.RoutingContext["classification_name"] = result.ClassificationName;
            result.RoutingContext["severity"] = result.Severity;
            result.RoutingContext["confidence"] = result.Confidence.ToString("F2");

            return result;
        }
        catch (Exception ex)
        {
            Logger.Warn($"Failed to parse classification response: {ex.Message}. Response: {claudeResponse}");

            // Return unknown classification
            return new ImageClassificationResultDto
            {
                ClassificationId = WindowIssueClassifications.Unknown,
                ClassificationName = WindowIssueClassifications.ClassificationNames[WindowIssueClassifications.Unknown],
                Description = "Unable to classify the image. Please provide more detail or contact support.",
                Confidence = 0.0f,
                Severity = WindowIssueClassifications.SeverityLevels[WindowIssueClassifications.Unknown],
                RecommendedPath = WindowIssueClassifications.RecommendedPaths[WindowIssueClassifications.Unknown]
            };
        }
    }

    private string GetJsonString(JsonElement element, string propertyName)
    {
        return element.TryGetProperty(propertyName, out var prop)
            ? prop.GetString() ?? string.Empty
            : string.Empty;
    }

    private float GetJsonFloat(JsonElement element, string propertyName)
    {
        if (element.TryGetProperty(propertyName, out var prop))
        {
            return prop.ValueKind == JsonValueKind.Number
                ? prop.GetSingle()
                : 0f;
        }
        return 0f;
    }
}
