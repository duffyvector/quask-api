using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;
using Abp.Domain.Repositories;
using Abp.UI;
using Azure.Storage.Blobs;
using Azure.Storage.Sas;
using Microsoft.Extensions.Configuration;
using vectorapp.Configuration.Caching;
using vectorapp.Configuration.Dtos;
using vectorapp.Storage;

namespace vectorapp.Configuration.Agents;

/// <summary>
/// Image Agent Executor
/// Analyzes images using AI and generates insights, descriptions, or classifications
/// Supports various image analysis tasks like object detection, scene understanding, text extraction, etc.
/// </summary>
public class ImageAgentExecutor : vectorappAppServiceBase, IAgentExecutor
{
    private readonly IRepository<Dataset, Guid> _datasetRepository;
    private readonly IConfigurationRoot _appConfiguration;
    private readonly IGenericAgentCacheManager _agentCache;

    public ImageAgentExecutor(
        IRepository<Dataset, Guid> datasetRepository,
        IAppConfigurationAccessor appConfigurationAccessor,
        IGenericAgentCacheManager agentCache)
    {
        _datasetRepository = datasetRepository;
        _appConfiguration = appConfigurationAccessor.Configuration;
        _agentCache = agentCache;
    }

    public bool CanExecute(string agentType)
    {
        return agentType == AgentTypeConsts.Image;
    }

    /// <summary>
    /// Public entry point - executes image analysis
    /// The userPrompt parameter contains the analysis instructions or query about the image
    /// The chatSessionId parameter is ignored (not used for Image agent)
    /// The images parameter contains the image data to analyze (supports single or multiple images)
    /// </summary>
    public async Task<AgentResponseDto> ExecuteAsync(Dataset dataset, string userPrompt, Guid? chatSessionId = null, List<ImageInputDto> images = null)
    {
        try
        {
            // Validate dataset
            if (dataset == null || dataset.AgentType != AgentTypeConsts.Image)
            {
                throw new UserFriendlyException("Invalid dataset or dataset is not configured for Image agent.");
            }

            Logger.Info($"Image Agent ExecuteAsync for dataset '{dataset.Name}' with prompt: {userPrompt}");

            // Check if images are provided
            if (images == null || images.Count == 0)
            {
                return new ImageAgentResponseDto
                {
                    Success = false,
                    ErrorMessage = "Image data is required. Please provide image(s) to analyze.",
                    UserPrompt = userPrompt,
                    AgentType = AgentTypeConsts.Image
                };
            }

            Logger.Info($"Processing {images.Count} image(s)");

            // Handle single vs multiple images
            if (images.Count == 1)
            {
                // Single image analysis
                var image = images[0];
                var imageBytes = Convert.FromBase64String(image.ImageBase64);

                return await ExecuteImageAnalysisAsync(
                    dataset.Id,
                    imageBytes,
                    image.FileName ?? "image",
                    userPrompt
                );
            }
            else
            {
                // Multi-image analysis
                var imagesToAnalyze = images.Select(img => (
                    Convert.FromBase64String(img.ImageBase64),
                    img.FileName ?? "image"
                )).ToList();

                return await ExecuteMultiImageAnalysisAsync(
                    dataset.Id,
                    imagesToAnalyze,
                    userPrompt
                );
            }
        }
        catch (Exception ex)
        {
            Logger.Error($"Image Agent execution failed: {ex.Message}", ex);
            return new ImageAgentResponseDto
            {
                Success = false,
                ErrorMessage = ex.Message,
                UserPrompt = userPrompt,
                AgentType = AgentTypeConsts.Image
            };
        }
    }

    /// <summary>
    /// Executes image analysis with provided image data
    /// This is the main method for analyzing images
    /// </summary>
    public async Task<ImageAgentResponseDto> ExecuteImageAnalysisAsync(
        Guid datasetId,
        byte[] imageData,
        string fileName,
        string analysisPrompt,
        string imageUrl = null)
    {
        var startTime = DateTime.UtcNow;

        try
        {
            // Validate dataset
            var dataset = await _datasetRepository.FirstOrDefaultAsync(datasetId);
            if (dataset == null)
            {
                throw new UserFriendlyException("Dataset not found.");
            }

            if (dataset.AgentType != AgentTypeConsts.Image)
            {
                throw new UserFriendlyException("Dataset is not configured for Image agent.");
            }

            Logger.Info($"Image Agent analyzing image: {fileName}");

            // Validate image data
            if (imageData == null || imageData.Length == 0)
            {
                throw new UserFriendlyException("Image data is empty.");
            }

            var imageMediaType = DetectImageMediaType(fileName, imageData);
            if (string.IsNullOrEmpty(imageMediaType))
            {
                throw new UserFriendlyException($"Unsupported image format: {fileName}");
            }

            Logger.Info($"Image format: {imageMediaType}, Size: {imageData.Length} bytes");

            // If no imageUrl provided, upload to blob storage
            if (string.IsNullOrEmpty(imageUrl))
            {
                Logger.Info("Uploading image to blob storage...");
                imageUrl = await UploadImageToBlobStorageAsync(imageData, fileName);
            }

            Logger.Info($"Image URL: {imageUrl}");

            // ┌─────────────────────────────────────────────────────────┐
            // │ CACHE CHECK: Generate cache key and check for cached result │
            // └─────────────────────────────────────────────────────────┘
            var cacheKey = _agentCache.GenerateCacheKey(
                AgentTypeConsts.Image,
                imageData,
                analysisPrompt);

            Logger.Info($"Cache key generated: {cacheKey}");

            if (!string.IsNullOrEmpty(cacheKey))
            {
                var cachedResult = await _agentCache.GetCachedResultAsync(cacheKey);
                if (cachedResult != null)
                {
                    Logger.Info("✓ CACHE HIT - Using cached image analysis result");
                    Logger.Info($"  Cached at: {cachedResult.CreatedAt:O}");
                    Logger.Info($"  Original processing time: {cachedResult.ProcessingTimeMs}ms");

                    // Parse the cached result back into ImageAnalysisResult
                    var analysisResult = ParseAnalysisResponse(cachedResult.ResultData);
                    var cachedProcessingTime = (long)(DateTime.UtcNow - startTime).TotalMilliseconds;

                    return new ImageAgentResponseDto
                    {
                        Success = true,
                        UserPrompt = analysisPrompt,
                        AgentType = AgentTypeConsts.Image,
                        ImageUrl = imageUrl,
                        AnalysisText = analysisResult.AnalysisText,
                        AnalysisMarkdown = GenerateMarkdownSynopsis(analysisResult),
                        ImageMetadata = analysisResult.Metadata,
                        Tags = analysisResult.Tags,
                        Detections = analysisResult.Detections,
                        SuggestedFollowUps = analysisResult.SuggestedFollowUps,
                        ContainsSensitiveContent = analysisResult.ContainsSensitiveContent,
                        ProcessingTimeMs = cachedProcessingTime,
                        RawJsonAnalysis = analysisResult.RawJson
                    };
                }
            }

            Logger.Info("✗ CACHE MISS - Calling AI for image analysis...");
            // Call AI to analyze image
            Logger.Info("Calling AI for image analysis...");
            var analysisResult_AI = await AnalyzeImageWithAiAsync(
                imageUrl,
                analysisPrompt,
                dataset,
                imageMediaType);

            var processingTime = (long)(DateTime.UtcNow - startTime).TotalMilliseconds;

            Logger.Info($"Image analysis completed in {processingTime}ms");

            // ┌─────────────────────────────────────────────────────────┐
            // │ CACHE STORAGE: Store result in cache for future requests │
            // └─────────────────────────────────────────────────────────┘
            if (!string.IsNullOrEmpty(cacheKey))
            {
                try
                {
                    var cacheItem = new GenericAgentCacheItem
                    {
                        ResultData = analysisResult_AI.RawJson,
                        QualityScore = 0.95f,
                        Confidence = 0.95f,
                        Description = analysisResult_AI.AnalysisText,
                        Metadata = analysisResult_AI.Metadata,
                        ProcessingTimeMs = processingTime
                    };

                    await _agentCache.SetCachedResultAsync(
                        AgentTypeConsts.Image,
                        cacheItem,
                        imageData,
                        analysisPrompt);

                    Logger.Info($"✓ Result cached with key: {cacheKey}");
                }
                catch (Exception cacheEx)
                {
                    Logger.Warn($"Failed to cache result (non-critical): {cacheEx.Message}");
                    // Don't fail the entire operation if caching fails
                }
            }

            return new ImageAgentResponseDto
            {
                Success = true,
                UserPrompt = analysisPrompt,
                AgentType = AgentTypeConsts.Image,
                ImageUrl = imageUrl,
                AnalysisText = analysisResult_AI.AnalysisText,
                AnalysisMarkdown = GenerateMarkdownSynopsis(analysisResult_AI),
                ImageMetadata = analysisResult_AI.Metadata,
                Tags = analysisResult_AI.Tags,
                Detections = analysisResult_AI.Detections,
                SuggestedFollowUps = analysisResult_AI.SuggestedFollowUps,
                ContainsSensitiveContent = analysisResult_AI.ContainsSensitiveContent,
                ProcessingTimeMs = processingTime,
                RawJsonAnalysis = analysisResult_AI.RawJson
            };
        }
        catch (Exception ex)
        {
            Logger.Error($"Image analysis failed: {ex.Message}", ex);
            return new ImageAgentResponseDto
            {
                Success = false,
                ErrorMessage = ex.Message,
                UserPrompt = analysisPrompt,
                AgentType = AgentTypeConsts.Image,
                ProcessingTimeMs = (long)(DateTime.UtcNow - startTime).TotalMilliseconds
            };
        }
    }

    /// <summary>
    /// Analyzes multiple images and returns combined analysis
    /// </summary>
    public async Task<ImageAgentResponseDto> ExecuteMultiImageAnalysisAsync(
        Guid datasetId,
        List<(byte[] Data, string FileName)> images,
        string analysisPrompt)
    {
        var startTime = DateTime.UtcNow;

        try
        {
            if (images == null || images.Count == 0)
            {
                throw new UserFriendlyException("No images provided for analysis.");
            }

            Logger.Info($"Image Agent analyzing {images.Count} image(s)");

            // Validate dataset
            var dataset = await _datasetRepository.FirstOrDefaultAsync(datasetId);
            if (dataset == null)
            {
                throw new UserFriendlyException("Dataset not found.");
            }

            if (dataset.AgentType != AgentTypeConsts.Image)
            {
                throw new UserFriendlyException("Dataset is not configured for Image agent.");
            }

            // Upload all images and collect URLs
            var imageUrls = new List<string>();
            foreach (var (data, fileName) in images)
            {
                Logger.Info($"Uploading image: {fileName}");
                var url = await UploadImageToBlobStorageAsync(data, fileName);
                imageUrls.Add(url);
            }

            // ┌─────────────────────────────────────────────────────────┐
            // │ CACHE CHECK: Multi-image cache check                    │
            // └─────────────────────────────────────────────────────────┘
            var cacheKey = _agentCache.GenerateCacheKey(
                AgentTypeConsts.Image,
                analysisPrompt,
                images.Count); // Include number of images in cache key

            Logger.Info($"Multi-image cache key generated: {cacheKey}");

            if (!string.IsNullOrEmpty(cacheKey))
            {
                var cachedResult = await _agentCache.GetCachedResultAsync(cacheKey);
                if (cachedResult != null)
                {
                    Logger.Info("✓ CACHE HIT - Using cached multi-image analysis result");
                    Logger.Info($"  Cached at: {cachedResult.CreatedAt:O}");
                    Logger.Info($"  Original processing time: {cachedResult.ProcessingTimeMs}ms");

                    // Parse the cached result back into ImageAnalysisResult
                    var analysisResult = ParseAnalysisResponse(cachedResult.ResultData);
                    var cachedProcessingTime = (long)(DateTime.UtcNow - startTime).TotalMilliseconds;

                    return new ImageAgentResponseDto
                    {
                        Success = true,
                        UserPrompt = analysisPrompt,
                        AgentType = AgentTypeConsts.Image,
                        AnalysisText = analysisResult.AnalysisText,
                        AnalysisMarkdown = GenerateMarkdownSynopsis(analysisResult),
                        ImageMetadata = analysisResult.Metadata,
                        Tags = analysisResult.Tags,
                        Detections = analysisResult.Detections,
                        SuggestedFollowUps = analysisResult.SuggestedFollowUps,
                        ContainsSensitiveContent = analysisResult.ContainsSensitiveContent,
                        ProcessingTimeMs = cachedProcessingTime,
                        RawJsonAnalysis = analysisResult.RawJson
                    };
                }
            }

            Logger.Info("✗ CACHE MISS - Calling AI for multi-image analysis...");
            // Analyze all images together
            var analysisResult_AI = await AnalyzeMultipleImagesWithAiAsync(
                imageUrls,
                analysisPrompt,
                dataset);

            var processingTime = (long)(DateTime.UtcNow - startTime).TotalMilliseconds;

            Logger.Info($"Multi-image analysis completed ({images.Count} images) in {processingTime}ms");

            // ┌─────────────────────────────────────────────────────────┐
            // │ CACHE STORAGE: Store multi-image result in cache        │
            // └─────────────────────────────────────────────────────────┘
            if (!string.IsNullOrEmpty(cacheKey))
            {
                try
                {
                    var cacheItem = new GenericAgentCacheItem
                    {
                        ResultData = analysisResult_AI.RawJson,
                        QualityScore = 0.94f,
                        Confidence = 0.94f,
                        Description = analysisResult_AI.AnalysisText,
                        Metadata = new Dictionary<string, object>
                        {
                            { "imageCount", images.Count }
                        },
                        ProcessingTimeMs = processingTime
                    };

                    if (analysisResult_AI.Metadata != null)
                    {
                        foreach (var kvp in analysisResult_AI.Metadata)
                        {
                            cacheItem.Metadata[kvp.Key] = kvp.Value;
                        }
                    }

                    await _agentCache.SetCachedResultAsync(
                        AgentTypeConsts.Image,
                        cacheItem,
                        analysisPrompt,
                        images.Count);

                    Logger.Info($"✓ Multi-image result cached with key: {cacheKey}");
                }
                catch (Exception cacheEx)
                {
                    Logger.Warn($"Failed to cache multi-image result (non-critical): {cacheEx.Message}");
                    // Don't fail the entire operation if caching fails
                }
            }

            return new ImageAgentResponseDto
            {
                Success = true,
                UserPrompt = analysisPrompt,
                AgentType = AgentTypeConsts.Image,
                AnalysisText = analysisResult_AI.AnalysisText,
                AnalysisMarkdown = GenerateMarkdownSynopsis(analysisResult_AI),
                ImageMetadata = analysisResult_AI.Metadata,
                Tags = analysisResult_AI.Tags,
                Detections = analysisResult_AI.Detections,
                SuggestedFollowUps = analysisResult_AI.SuggestedFollowUps,
                ContainsSensitiveContent = analysisResult_AI.ContainsSensitiveContent,
                ProcessingTimeMs = processingTime,
                RawJsonAnalysis = analysisResult_AI.RawJson
            };
        }
        catch (Exception ex)
        {
            Logger.Error($"Multi-image analysis failed: {ex.Message}", ex);
            return new ImageAgentResponseDto
            {
                Success = false,
                ErrorMessage = ex.Message,
                UserPrompt = analysisPrompt,
                AgentType = AgentTypeConsts.Image,
                ProcessingTimeMs = (long)(DateTime.UtcNow - startTime).TotalMilliseconds
            };
        }
    }

    /// <summary>
    /// Detects the media type of an image based on file extension and magic bytes
    /// </summary>
    private string DetectImageMediaType(string fileName, byte[] imageData)
    {
        if (imageData == null || imageData.Length < 4)
            return null;

        // Check file extension
        var ext = Path.GetExtension(fileName).ToLowerInvariant();

        // Verify magic bytes match extension
        if (imageData.Length >= 4)
        {
            // JPEG: FF D8 FF
            if ((imageData[0] == 0xFF && imageData[1] == 0xD8 && imageData[2] == 0xFF) ||
                ext == ".jpg" || ext == ".jpeg")
                return "image/jpeg";

            // PNG: 89 50 4E 47
            if ((imageData[0] == 0x89 && imageData[1] == 0x50 && imageData[2] == 0x4E && imageData[3] == 0x47) ||
                ext == ".png")
                return "image/png";

            // GIF: 47 49 46
            if ((imageData[0] == 0x47 && imageData[1] == 0x49 && imageData[2] == 0x46) ||
                ext == ".gif")
                return "image/gif";

            // WebP: RIFF ... WEBP
            if ((imageData[0] == 0x52 && imageData[1] == 0x49 && imageData[2] == 0x46 && imageData[3] == 0x46) ||
                ext == ".webp")
                return "image/webp";
        }

        // Fallback to extension
        return ext switch
        {
            ".jpg" or ".jpeg" => "image/jpeg",
            ".png" => "image/png",
            ".gif" => "image/gif",
            ".webp" => "image/webp",
            ".bmp" => "image/bmp",
            ".tiff" or ".tif" => "image/tiff",
            _ => null
        };
    }

    /// <summary>
    /// Uploads image to Azure Blob Storage and returns a SAS URL
    /// </summary>
    private async Task<string> UploadImageToBlobStorageAsync(byte[] imageData, string fileName)
    {
        try
        {
            Logger.Info($"Uploading image to blob storage: {fileName}");

            var blobConnectionString = _appConfiguration["AzureBlob:ConnectionString"];
            if (string.IsNullOrWhiteSpace(blobConnectionString))
            {
                throw new UserFriendlyException("Azure Blob Storage connection string not configured");
            }

            var containerClient = new BlobContainerClient(
                new Uri($"https://{_appConfiguration["AzureBlob:AccountName"]}.blob.core.windows.net/images"),
                new Azure.Storage.StorageSharedKeyCredential(
                    _appConfiguration["AzureBlob:AccountName"],
                    _appConfiguration["AzureBlob:AccountKey"]
                )
            );

            // Ensure container exists
            await containerClient.CreateIfNotExistsAsync();

            // Generate unique blob name
            var tenantId = AbpSession.TenantId;
            var uniqueFileName = $"{(tenantId.HasValue ? $"tenant_{tenantId}_" : "host_")}{DateTime.UtcNow:yyyyMMddHHmmss}_{Guid.NewGuid():N}_{fileName}";

            var blobClient = containerClient.GetBlobClient(uniqueFileName);

            // Upload image
            Logger.Info($"Uploading blob: {uniqueFileName}");
            await blobClient.UploadAsync(
                new MemoryStream(imageData),
                overwrite: true
            );

            Logger.Info($"Blob uploaded successfully: {uniqueFileName}");

            // Generate SAS URL with 7-day expiry
            var sasUri = blobClient.GenerateSasUri(
                BlobSasPermissions.Read,
                DateTimeOffset.UtcNow.AddDays(7)
            );

            Logger.Info($"SAS URL generated with 7-day expiry");

            return sasUri.ToString();
        }
        catch (Exception ex)
        {
            Logger.Error($"Failed to upload image to blob storage: {ex.Message}", ex);
            throw new UserFriendlyException("Failed to upload image to storage.");
        }
    }

    /// <summary>
    /// Analyzes a single image using Claude AI with vision capability
    /// </summary>
    private async Task<ImageAnalysisResult> AnalyzeImageWithAiAsync(
        string imageUrl,
        string analysisPrompt,
        Dataset dataset,
        string mediaType)
    {
        var apiKey = _appConfiguration["AI:Anthropic:ApiKey"];
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            throw new UserFriendlyException("Anthropic API key not configured");
        }

        var endpointUrl = "https://api.anthropic.com/v1/messages";

        using var httpClient = new HttpClient();
        httpClient.DefaultRequestHeaders.Add("x-api-key", apiKey);
        httpClient.DefaultRequestHeaders.Add("anthropic-version", "2023-06-01");

        // Build the analysis prompt
        var fullPrompt = $@"{dataset.SystemPrompt}

USER TASK:
{analysisPrompt}
";

        var requestPayload = new
        {
            model = !string.IsNullOrWhiteSpace(dataset.AIModel) ? dataset.AIModel : "claude-haiku-4-5-20251001",
            max_tokens = 4096,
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
                            type = "url",
                            url = imageUrl
                        }
                    },
                    new
                    {
                        type = "text",
                        text = fullPrompt
                    }
                }
            }}
        };

        Logger.Info("Calling Anthropic API for image analysis with vision");

        var response = await httpClient.PostAsJsonAsync(endpointUrl, requestPayload);
        var responseContent = await response.Content.ReadAsStringAsync();

        if (!response.IsSuccessStatusCode)
        {
            throw new UserFriendlyException($"AI API call failed: {response.StatusCode} - {responseContent}");
        }

        var anthropicResponse = JsonSerializer.Deserialize<AnthropicApiResponse>(responseContent);

        Logger.Info($"Anthropic response received:");
        Logger.Info($"  - Content items count: {anthropicResponse?.content?.Length ?? 0}");

        if (anthropicResponse?.content != null && anthropicResponse.content.Length > 0)
        {
            for (int i = 0; i < anthropicResponse.content.Length; i++)
            {
                Logger.Debug($"  - Content[{i}].text length: {anthropicResponse.content[i].text?.Length ?? 0}");
            }
        }

        // Merge all text content blocks into a single string
        var analysisJson = string.Empty;
        if (anthropicResponse?.content != null && anthropicResponse.content.Length > 0)
        {
            var textParts = new System.Collections.Generic.List<string>();
            foreach (var contentBlock in anthropicResponse.content)
            {
                if (!string.IsNullOrWhiteSpace(contentBlock.text))
                {
                    textParts.Add(contentBlock.text.Trim());
                }
            }
            analysisJson = string.Join("\n", textParts);

            if (textParts.Count > 1)
            {
                Logger.Info($"Merged {textParts.Count} content blocks into single response");
            }
        }

        if (string.IsNullOrWhiteSpace(analysisJson))
        {
            throw new UserFriendlyException("AI returned empty response");
        }

        Logger.Info("AI analysis completed");
        Logger.Info($"Raw response from Claude length: {analysisJson.Length} characters");
        Logger.Info($"First 500 chars: {analysisJson.Substring(0, Math.Min(500, analysisJson.Length))}");
        Logger.Info($"Last 500 chars: {analysisJson.Substring(Math.Max(0, analysisJson.Length - 500))}");

        return ParseAnalysisResponse(analysisJson);
    }

    /// <summary>
    /// Analyzes multiple images using Claude AI
    /// </summary>
    private async Task<ImageAnalysisResult> AnalyzeMultipleImagesWithAiAsync(
        List<string> imageUrls,
        string analysisPrompt,
        Dataset dataset)
    {
        var apiKey = _appConfiguration["AI:Anthropic:ApiKey"];
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            throw new UserFriendlyException("Anthropic API key not configured");
        }

        var endpointUrl = "https://api.anthropic.com/v1/messages";

        using var httpClient = new HttpClient();
        httpClient.DefaultRequestHeaders.Add("x-api-key", apiKey);
        httpClient.DefaultRequestHeaders.Add("anthropic-version", "2023-06-01");

        // Build content array with all images
        var contentArray = new List<object>();

        // Add all images
        foreach (var imageUrl in imageUrls)
        {
            contentArray.Add(new
            {
                type = "image",
                source = new
                {
                    type = "url",
                    url = imageUrl
                }
            });
        }

        // Add analysis prompt
        var fullPrompt = $@"{dataset.SystemPrompt}

ANALYZING {imageUrls.Count} IMAGE(S)

USER TASK:
{analysisPrompt}

For each image, provide:
1. Description
2. Key objects detected
3. Notable features or differences from other images

Then provide an overall analysis across all images:
- Commonalities
- Differences
- Relationships
- Overall insights

Format as JSON with fields:
- imageCount: number of images analyzed
- descriptions: array of descriptions (one per image)
- objects: combined list of unique objects across all images
- commonalities: shared elements
- differences: unique elements in each image
- overallInsights: cross-image analysis
- followUpQuestions: array of suggested follow-up questions";

        contentArray.Add(new
        {
            type = "text",
            text = fullPrompt
        });

        var requestPayload = new
        {
            model = !string.IsNullOrWhiteSpace(dataset.AIModel) ? dataset.AIModel : "claude-haiku-4-5-20251001",
            max_tokens = 2048,
            messages = new[] { new
            {
                role = "user",
                content = contentArray.ToArray()
            }}
        };

        Logger.Info($"Calling Anthropic API for multi-image analysis ({imageUrls.Count} images)");

        var response = await httpClient.PostAsJsonAsync(endpointUrl, requestPayload);
        var responseContent = await response.Content.ReadAsStringAsync();

        if (!response.IsSuccessStatusCode)
        {
            throw new UserFriendlyException($"AI API call failed: {response.StatusCode} - {responseContent}");
        }

        var anthropicResponse = JsonSerializer.Deserialize<AnthropicApiResponse>(responseContent);

        Logger.Info($"Anthropic response received:");
        Logger.Info($"  - Content items count: {anthropicResponse?.content?.Length ?? 0}");

        if (anthropicResponse?.content != null && anthropicResponse.content.Length > 0)
        {
            for (int i = 0; i < anthropicResponse.content.Length; i++)
            {
                Logger.Debug($"  - Content[{i}].text length: {anthropicResponse.content[i].text?.Length ?? 0}");
            }
        }

        // Merge all text content blocks into a single string
        var analysisJson = string.Empty;
        if (anthropicResponse?.content != null && anthropicResponse.content.Length > 0)
        {
            var textParts = new System.Collections.Generic.List<string>();
            foreach (var contentBlock in anthropicResponse.content)
            {
                if (!string.IsNullOrWhiteSpace(contentBlock.text))
                {
                    textParts.Add(contentBlock.text.Trim());
                }
            }
            analysisJson = string.Join("\n", textParts);

            if (textParts.Count > 1)
            {
                Logger.Info($"Merged {textParts.Count} content blocks into single response");
            }
        }

        if (string.IsNullOrWhiteSpace(analysisJson))
        {
            throw new UserFriendlyException("AI returned empty response");
        }

        Logger.Info("Multi-image AI analysis completed");

        return ParseAnalysisResponse(analysisJson);
    }

    /// <summary>
    /// Parses the AI's JSON response into structured analysis results
    /// </summary>
    private ImageAnalysisResult ParseAnalysisResponse(string jsonResponse)
    {
        try
        {
            Logger.Debug("Parsing AI analysis response");
            Logger.Info($"ParseAnalysisResponse input: {jsonResponse.Length} characters");

            // Store the full JSON for reference
            var fullJson = jsonResponse;

            if (string.IsNullOrWhiteSpace(jsonResponse))
            {
                throw new Exception("JSON response is empty");
            }

            // Try to extract JSON from the response (it might have markdown formatting)
            var jsonStart = jsonResponse.IndexOf('{');
            var jsonEnd = jsonResponse.LastIndexOf('}');

            Logger.Debug($"JSON markers - Start at: {jsonStart}, End at: {jsonEnd}");

            if (jsonStart >= 0 && jsonEnd > jsonStart)
            {
                jsonResponse = jsonResponse.Substring(jsonStart, jsonEnd - jsonStart + 1);
                fullJson = jsonResponse; // Update fullJson to the cleaned version
                Logger.Info($"Extracted JSON between positions {jsonStart} and {jsonEnd}, length: {jsonResponse.Length}");
            }

            Logger.Debug($"JSON to parse length: {jsonResponse.Length} characters");
            Logger.Debug($"First 300 chars: {jsonResponse.Substring(0, Math.Min(300, jsonResponse.Length))}");
            Logger.Debug($"Last 300 chars: {jsonResponse.Substring(Math.Max(0, jsonResponse.Length - 300))}");

            // Try to parse without fixing first - see the actual error
            JsonDocument jsonDoc = null;
            try
            {
                jsonDoc = JsonDocument.Parse(jsonResponse);
                Logger.Info("✓ JSON parsed successfully on first attempt");
            }
            catch (JsonException ex)
            {
                Logger.Error($"✗ JSON parse failed: {ex.Message}");
                Logger.Error($"  Line: {ex.LineNumber}, Position: {ex.BytePositionInLine}");
                Logger.Warn("Attempting to fix malformed JSON...");

                // Try to fix common issues
                jsonResponse = FixMalformedJson(jsonResponse);
                Logger.Info($"Fixed JSON length: {jsonResponse.Length}");
                Logger.Debug($"Fixed JSON last 300 chars: {jsonResponse.Substring(Math.Max(0, jsonResponse.Length - 300))}");

                try
                {
                    jsonDoc = JsonDocument.Parse(jsonResponse);
                    Logger.Info("✓ JSON parsed successfully after fixing");
                }
                catch (JsonException ex2)
                {
                    Logger.Error($"✗ Still failed after fix: {ex2.Message}");
                    Logger.Error($"  Line: {ex2.LineNumber}, Position: {ex2.BytePositionInLine}");
                    throw;
                }
            }

            var root = jsonDoc.RootElement;
            Logger.Info($"JSON root element type: {root.ValueKind}");

            // Extract description as the main analysis text
            var description = GetStringValue(root, "description") ?? "Image analysis completed.";
            Logger.Debug($"Extracted description length: {description.Length}");

            var result = new ImageAnalysisResult
            {
                AnalysisText = description,
                RawJson = fullJson,
                Metadata = new Dictionary<string, object>(),
                Tags = new List<string>(),
                Detections = new List<ImageDetectionDto>(),
                SuggestedFollowUps = new List<string>(),
                ContainsSensitiveContent = false
            };

            // Extract metadata
            if (root.TryGetProperty("composition", out var composition))
            {
                result.Metadata["composition"] = composition.GetString();
            }

            if (root.TryGetProperty("scene", out var scene))
            {
                result.Metadata["scene"] = scene.GetString();
            }

            if (root.TryGetProperty("text", out var text))
            {
                result.Metadata["text"] = text.GetString();
            }

            // Extract tags/objects (handles both simple and complex nested structures)
            if (root.TryGetProperty("objects", out var objects))
            {
                try
                {
                    Logger.Debug($"Objects property found, kind: {objects.ValueKind}");

                    if (objects.ValueKind == JsonValueKind.Array)
                    {
                        var objCount = 0;
                        foreach (var obj in objects.EnumerateArray())
                        {
                            objCount++;
                            if (obj.ValueKind == JsonValueKind.Object)
                            {
                                // Try different field names for the item label
                                var label = GetStringValue(obj, "label")
                                    ?? GetStringValue(obj, "name")
                                    ?? GetStringValue(obj, "item")
                                    ?? GetStringValue(obj, "type");

                                // Try different fields for count (for complex objects)
                                var count = GetIntValue(obj, "count") ?? 1;
                                var confidence = GetFloatValue(obj, "confidence") ?? 0.9f;

                                if (!string.IsNullOrWhiteSpace(label))
                                {
                                    // Add the main label
                                    result.Tags.Add(label);
                                    result.Detections.Add(new ImageDetectionDto
                                    {
                                        Type = "object",
                                        Label = label + (count > 1 ? $" ({count})" : ""),
                                        Confidence = confidence
                                    });

                                    // If there are details with descriptions, extract those too
                                    if (obj.TryGetProperty("details", out var details) && details.ValueKind == JsonValueKind.Object)
                                    {
                                        // For single detail object
                                        var detailType = GetStringValue(details, "type") ?? label;
                                        var detailChars = GetStringValue(details, "characteristics");
                                        if (!string.IsNullOrWhiteSpace(detailChars))
                                        {
                                            result.Tags.Add(detailChars);
                                        }
                                    }
                                    else if (obj.TryGetProperty("details", out var detailsArray) && detailsArray.ValueKind == JsonValueKind.Array)
                                    {
                                        // For array of details
                                        foreach (var detail in detailsArray.EnumerateArray())
                                        {
                                            if (detail.ValueKind == JsonValueKind.Object)
                                            {
                                                var detailType = GetStringValue(detail, "type") ?? GetStringValue(detail, "location");
                                                if (!string.IsNullOrWhiteSpace(detailType))
                                                {
                                                    result.Tags.Add(detailType);
                                                }
                                            }
                                        }
                                    }
                                }
                            }
                            else if (obj.ValueKind == JsonValueKind.String)
                            {
                                result.Tags.Add(obj.GetString());
                            }
                        }
                        Logger.Info($"Successfully parsed {objCount} objects");
                    }
                }
                catch (Exception ex)
                {
                    Logger.Warn($"Error parsing objects: {ex.Message}");
                }
            }

            // Extract follow-up questions
            if (root.TryGetProperty("followUpQuestions", out var followUps))
            {
                try
                {
                    if (followUps.ValueKind == JsonValueKind.Array)
                    {
                        var qCount = 0;
                        foreach (var q in followUps.EnumerateArray())
                        {
                            if (q.ValueKind == JsonValueKind.String)
                            {
                                result.SuggestedFollowUps.Add(q.GetString());
                                qCount++;
                            }
                        }
                        Logger.Info($"Successfully parsed {qCount} follow-up questions");
                    }
                }
                catch (Exception ex)
                {
                    Logger.Warn($"Error parsing follow-up questions: {ex.Message}");
                }
            }

            Logger.Info($"Parse complete - Tags: {result.Tags.Count}, Detections: {result.Detections.Count}, FollowUps: {result.SuggestedFollowUps.Count}");
            return result;
        }
        catch (Exception ex)
        {
            Logger.Error($"Error parsing analysis response: {ex.Message}");
            Logger.Error($"Parse error details: {ex.StackTrace}");

            // Return the result with raw JSON - it will be used by fallback extraction
            return new ImageAnalysisResult
            {
                AnalysisText = "Image analysis completed.",
                RawJson = jsonResponse,
                Metadata = new Dictionary<string, object>(),
                Tags = new List<string>(),
                Detections = new List<ImageDetectionDto>(),
                SuggestedFollowUps = new List<string>(),
                ContainsSensitiveContent = false
            };
        }
    }

    /// <summary>
    /// Attempts to fix common JSON formatting issues
    /// </summary>
    private string FixMalformedJson(string json)
    {
        try
        {
            Logger.Debug("Attempting to fix malformed JSON");

            if (string.IsNullOrWhiteSpace(json))
            {
                Logger.Warn("JSON is empty or whitespace");
                return json;
            }

            // First, find the last properly formed complete object before truncation
            var cleaned = json.Trim();

            // Remove any trailing content after the last closing brace/bracket
            var lastBrace = cleaned.LastIndexOf('}');
            var lastBracket = cleaned.LastIndexOf(']');
            var lastClose = Math.Max(lastBrace, lastBracket);

            Logger.Debug($"Last brace at {lastBrace}, last bracket at {lastBracket}, using {lastClose}");

            if (lastClose > 0)
            {
                cleaned = cleaned.Substring(0, lastClose + 1);
                Logger.Debug($"Trimmed to position {lastClose + 1}, length now: {cleaned.Length}");
            }

            // Count braces and brackets to identify imbalance
            int openBraces = cleaned.Count(c => c == '{');
            int closeBraces = cleaned.Count(c => c == '}');
            int openBrackets = cleaned.Count(c => c == '[');
            int closeBrackets = cleaned.Count(c => c == ']');

            Logger.Debug($"Before fix - Braces: open={openBraces}, close={closeBraces}; Brackets: open={openBrackets}, close={closeBrackets}");

            // If we have excess closing braces/brackets, remove them
            if (closeBraces > openBraces)
            {
                var excess = closeBraces - openBraces;
                Logger.Debug($"Removing {excess} excess closing braces");
                for (int i = 0; i < excess && cleaned.Length > 0; i++)
                {
                    int lastCloseBrace = cleaned.LastIndexOf('}');
                    if (lastCloseBrace >= 0)
                    {
                        cleaned = cleaned.Substring(0, lastCloseBrace);
                        closeBraces--;
                    }
                }
            }

            if (closeBrackets > openBrackets)
            {
                var excess = closeBrackets - openBrackets;
                Logger.Debug($"Removing {excess} excess closing brackets");
                for (int i = 0; i < excess && cleaned.Length > 0; i++)
                {
                    int lastCloseBracket = cleaned.LastIndexOf(']');
                    if (lastCloseBracket >= 0)
                    {
                        cleaned = cleaned.Substring(0, lastCloseBracket);
                        closeBrackets--;
                    }
                }
            }

            // Now add missing closing braces/brackets
            while (openBraces > closeBraces)
            {
                cleaned += "}";
                closeBraces++;
                Logger.Debug("Added closing brace");
            }

            while (openBrackets > closeBrackets)
            {
                cleaned += "]";
                closeBrackets++;
                Logger.Debug("Added closing bracket");
            }

            Logger.Debug($"After fix - Braces: open={openBraces}, close={closeBraces}; Brackets: open={openBrackets}, close={closeBrackets}");
            Logger.Debug($"Fixed JSON length: {cleaned.Length}, ends with: ...{cleaned.Substring(Math.Max(0, cleaned.Length - 50))}");

            return cleaned;
        }
        catch (Exception ex)
        {
            Logger.Error($"Error fixing malformed JSON: {ex.Message}");
            return json;
        }
    }

    private string GetStringValue(JsonElement element, string propertyName)
    {
        if (element.TryGetProperty(propertyName, out var prop) && prop.ValueKind == JsonValueKind.String)
            return prop.GetString();
        return null;
    }

    private float? GetFloatValue(JsonElement element, string propertyName)
    {
        if (element.TryGetProperty(propertyName, out var prop))
        {
            if (prop.ValueKind == JsonValueKind.Number && prop.TryGetSingle(out var value))
                return value;
        }
        return null;
    }

    private int? GetIntValue(JsonElement element, string propertyName)
    {
        if (element.TryGetProperty(propertyName, out var prop))
        {
            if (prop.ValueKind == JsonValueKind.Number && prop.TryGetInt32(out var value))
                return value;
        }
        return null;
    }

    /// <summary>
    /// Generates a markdown synopsis from the analysis results
    /// Provides a human-readable summary of the image analysis
    /// </summary>
    private string GenerateMarkdownSynopsis(ImageAnalysisResult result)
    {
        try
        {
            var sb = new System.Text.StringBuilder();

            // Main description/analysis
            if (!string.IsNullOrWhiteSpace(result.AnalysisText))
            {
                sb.AppendLine("## Overview");
                sb.AppendLine();
                sb.AppendLine(result.AnalysisText);
                sb.AppendLine();
            }

            // Scene and composition
            if (result.Metadata?.Count > 0)
            {
                sb.AppendLine("## Context");
                sb.AppendLine();

                if (result.Metadata.TryGetValue("scene", out var scene) && scene != null)
                {
                    sb.AppendLine($"**Scene Type:** {scene}");
                }

                if (result.Metadata.TryGetValue("composition", out var composition) && composition != null)
                {
                    sb.AppendLine($"**Composition:** {composition}");
                }

                if (result.Metadata.TryGetValue("text", out var text) && text != null && !string.IsNullOrWhiteSpace(text.ToString()))
                {
                    sb.AppendLine($"**Text Detected:** {text}");
                }

                if (sb.Length > 0)
                    sb.AppendLine();
            }

            // Detected objects
            if (result.Detections?.Count > 0)
            {
                sb.AppendLine("## Key Elements Identified");
                sb.AppendLine();

                foreach (var detection in result.Detections)
                {
                    var confidence = Math.Round(detection.Confidence * 100, 0);
                    if (confidence >= 80)
                    {
                        sb.AppendLine($"✓ **{detection.Label}** ({confidence}% confidence)");
                    }
                    else
                    {
                        sb.AppendLine($"• **{detection.Label}** ({confidence}% confidence)");
                    }
                }

                sb.AppendLine();
            }

            // Tags
            if (result.Tags?.Count > 0)
            {
                var uniqueTags = result.Tags.Distinct().Take(12).ToList();
                sb.AppendLine("## Tags & Categories");
                sb.AppendLine();
                sb.AppendLine(string.Join(" • ", uniqueTags));
                sb.AppendLine();
            }

            // Suggested follow-ups
            if (result.SuggestedFollowUps?.Count > 0)
            {
                sb.AppendLine("## Suggested Next Steps");
                sb.AppendLine();

                foreach (var question in result.SuggestedFollowUps)
                {
                    sb.AppendLine($"• {question}");
                }

                sb.AppendLine();
            }

            // Sensitive content warning
            if (result.ContainsSensitiveContent)
            {
                sb.AppendLine("---");
                sb.AppendLine("⚠️ **Note:** This image may contain sensitive content.");
                sb.AppendLine();
            }

            var markdown = sb.ToString().TrimEnd();

            // If markdown is empty or too generic, try to extract from raw JSON
            if (string.IsNullOrWhiteSpace(markdown) || markdown.Length < 100)
            {
                return ExtractMarkdownFromRawJson(result.RawJson) ?? markdown;
            }

            return markdown;
        }
        catch (Exception ex)
        {
            Logger.Warn($"Error generating markdown synopsis: {ex.Message}");
            return ExtractMarkdownFromRawJson(result.RawJson) ?? "Image analysis completed. Review the raw JSON for detailed findings.";
        }
    }

    /// <summary>
    /// Extracts a summary directly from raw JSON when structured parsing fails
    /// </summary>
    private string ExtractMarkdownFromRawJson(string rawJson)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(rawJson))
                return null;

            Logger.Debug($"Attempting fallback markdown extraction from raw JSON");

            var jsonDoc = JsonDocument.Parse(rawJson);
            var root = jsonDoc.RootElement;
            var sb = new System.Text.StringBuilder();

            // Try to get description
            if (root.TryGetProperty("description", out var desc) && desc.ValueKind == JsonValueKind.String)
            {
                sb.AppendLine("## Overview");
                sb.AppendLine();
                sb.AppendLine(desc.GetString());
                sb.AppendLine();
            }

            // Try to extract scene
            if (root.TryGetProperty("scene", out var scene) && scene.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(scene.GetString()))
            {
                sb.AppendLine("## Scene Context");
                sb.AppendLine();
                sb.AppendLine(scene.GetString());
                sb.AppendLine();
            }

            // Extract objects summary
            if (root.TryGetProperty("objects", out var objects) && objects.ValueKind == JsonValueKind.Array)
            {
                var objectsList = new List<(string Name, int Count, double Confidence)>();

                foreach (var obj in objects.EnumerateArray())
                {
                    if (obj.ValueKind == JsonValueKind.Object)
                    {
                        var item = GetStringValue(obj, "item") ?? GetStringValue(obj, "label") ?? GetStringValue(obj, "name");
                        var count = GetIntValue(obj, "count") ?? 1;
                        var confidence = GetFloatValue(obj, "confidence") ?? 0.9f;

                        if (!string.IsNullOrWhiteSpace(item))
                        {
                            objectsList.Add((item, count, confidence));
                            Logger.Debug($"Extracted object: {item} (count={count}, confidence={confidence})");
                        }
                    }
                }

                if (objectsList.Count > 0)
                {
                    sb.AppendLine("## Key Elements Identified");
                    sb.AppendLine();

                    foreach (var (name, count, conf) in objectsList.Take(20))
                    {
                        var confPercent = Math.Round(conf * 100, 0);
                        var countStr = count > 1 ? $" ({count})" : "";
                        var icon = confPercent >= 90 ? "✓" : "•";
                        sb.AppendLine($"{icon} **{name}{countStr}** – {confPercent}% confidence");
                    }
                    sb.AppendLine();
                }
            }

            // Extract composition details
            if (root.TryGetProperty("composition", out var comp) && comp.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(comp.GetString()))
            {
                sb.AppendLine("## Composition & Style");
                sb.AppendLine();
                sb.AppendLine(comp.GetString());
                sb.AppendLine();
            }

            // Extract text if found
            if (root.TryGetProperty("text", out var text) && text.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(text.GetString()))
            {
                sb.AppendLine("## Text Detected");
                sb.AppendLine();
                sb.AppendLine(text.GetString());
                sb.AppendLine();
            }

            // Extract follow-up questions
            if (root.TryGetProperty("followUpQuestions", out var followUps) && followUps.ValueKind == JsonValueKind.Array)
            {
                var questions = new List<string>();
                foreach (var q in followUps.EnumerateArray())
                {
                    if (q.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(q.GetString()))
                        questions.Add(q.GetString());
                }

                if (questions.Count > 0)
                {
                    sb.AppendLine("## Suggested Questions");
                    sb.AppendLine();
                    foreach (var q in questions.Take(10))
                    {
                        sb.AppendLine($"• {q}");
                    }
                    sb.AppendLine();
                }
            }

            var result = sb.ToString().TrimEnd();

            if (!string.IsNullOrWhiteSpace(result))
            {
                Logger.Debug($"Fallback extraction successful, generated {result.Length} characters of markdown");
                return result;
            }

            Logger.Warn("Fallback extraction returned empty result");
            return null;
        }
        catch (Exception ex)
        {
            Logger.Error($"Error extracting markdown from raw JSON: {ex.Message}, Stack: {ex.StackTrace}");
            return null;
        }
    }

    /// <summary>
    /// Internal class to hold intermediate analysis results
    /// </summary>
    private class ImageAnalysisResult
    {
        public string AnalysisText { get; set; }
        public string RawJson { get; set; }
        public Dictionary<string, object> Metadata { get; set; }
        public List<string> Tags { get; set; }
        public List<ImageDetectionDto> Detections { get; set; }
        public List<string> SuggestedFollowUps { get; set; }
        public bool ContainsSensitiveContent { get; set; }
    }
}
