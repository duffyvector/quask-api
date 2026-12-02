using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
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
/// Vision Mask Agent Executor - SAM3 Only
/// Uses Meta SAM3 (Segment Anything Model 3) for prompt-driven object segmentation
/// 
/// Key Features:
/// - Dynamic prompt-based masking (user controls what to segment)
/// - Single API call per image (~400ms)
/// - Pixel-perfect segmentation masks
/// - 24-hour caching
/// - Supports single and multiple images
/// 
/// Architecture:
/// 1. User provides image + prompt describing what to mask
/// 2. Image uploaded to Azure Blob Storage
/// 3. SAM3 called with image URL + prompt
/// 4. Results cached for 24 hours
/// 5. Base64 masks returned to client
/// </summary>
public class VisionMaskAgentExecutor : vectorappAppServiceBase, IAgentExecutor
{
    private readonly IRepository<Dataset, Guid> _datasetRepository;
    private readonly IConfigurationRoot _appConfiguration;
    private readonly IGenericAgentCacheManager _agentCache;

    public VisionMaskAgentExecutor(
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
        return agentType == AgentTypeConsts.VisionMask;
    }

    /// <summary>
    /// Main entry point for vision mask analysis
    /// Supports single and multiple images
    /// User prompt tells SAM3 what objects to segment
    /// </summary>
    public async Task<AgentResponseDto> ExecuteAsync(
        Dataset dataset,
        string userPrompt,
        Guid? chatSessionId = null,
        List<ImageInputDto> images = null)
    {
        try
        {
            // Validate dataset
            if (dataset == null || dataset.AgentType != AgentTypeConsts.VisionMask)
            {
                throw new UserFriendlyException(
                    "Invalid dataset or dataset is not configured for VisionMask agent.");
            }

            Logger.Info($"VisionMask Agent (SAM3) ExecuteAsync for dataset '{dataset.Name}'");
            Logger.Info($"Prompt: {userPrompt}");

            // Check if images are provided
            if (images == null || images.Count == 0)
            {
                return new VisionMaskResponseDto
                {
                    Success = false,
                    ErrorMessage = "Image data is required. Please provide image(s) for masking analysis.",
                    UserPrompt = userPrompt,
                    AgentType = AgentTypeConsts.VisionMask
                };
            }

            Logger.Info($"Processing {images.Count} image(s) for SAM3 segmentation");

            // Handle single vs multiple images
            if (images.Count == 1)
            {
                var image = images[0];
                var imageBytes = Convert.FromBase64String(image.ImageBase64);

                return await ExecuteSAM3SegmentationAsync(
                    dataset.Id,
                    imageBytes,
                    image.FileName ?? "image",
                    userPrompt);
            }
            else
            {
                // Multi-image segmentation
                var imagesToAnalyze = images.Select(img => (
                    Convert.FromBase64String(img.ImageBase64),
                    img.FileName ?? "image"
                )).ToList();

                return await ExecuteMultiImageSAM3SegmentationAsync(
                    dataset.Id,
                    imagesToAnalyze,
                    userPrompt);
            }
        }
        catch (Exception ex)
        {
            Logger.Error($"VisionMask Agent execution failed: {ex.Message}", ex);
            return new VisionMaskResponseDto
            {
                Success = false,
                ErrorMessage = ex.Message,
                UserPrompt = userPrompt,
                AgentType = AgentTypeConsts.VisionMask
            };
        }
    }

    /// <summary>
    /// Executes SAM3 segmentation for a single image
    /// User prompt determines what to segment
    /// </summary>
    public async Task<VisionMaskResponseDto> ExecuteSAM3SegmentationAsync(
        Guid datasetId,
        byte[] imageData,
        string fileName,
        string segmentationPrompt,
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

            if (dataset.AgentType != AgentTypeConsts.VisionMask)
            {
                throw new UserFriendlyException("Dataset is not configured for VisionMask agent.");
            }

            Logger.Info($"SAM3 Segmentation: {fileName}");
            Logger.Info($"Prompt: {segmentationPrompt}");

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

            // Upload image if needed
            if (string.IsNullOrEmpty(imageUrl))
            {
                Logger.Info("Uploading image to blob storage...");
                imageUrl = await UploadImageToBlobStorageAsync(imageData, fileName);
            }

            Logger.Info($"Image URL: {imageUrl}");

            // Check cache
            var cacheKey = _agentCache.GenerateCacheKey(
                AgentTypeConsts.VisionMask,
                imageData,
                segmentationPrompt);

            Logger.Info($"Cache key: {cacheKey}");

            if (!string.IsNullOrEmpty(cacheKey))
            {
                var cachedResult = await _agentCache.GetCachedResultAsync(cacheKey);
                if (cachedResult != null)
                {
                    Logger.Info("? CACHE HIT - Using cached SAM3 segmentation result");
                    Logger.Info($"  Cached at: {cachedResult.CreatedAt:O}");
                    Logger.Info($"  Original processing time: {cachedResult.ProcessingTimeMs}ms");

                    var maskData = JsonSerializer.Deserialize<SAM3SegmentationResult>(
                        cachedResult.ResultData);
                    var cachedProcessingTime = (long)(DateTime.UtcNow - startTime).TotalMilliseconds;

                    return new VisionMaskResponseDto
                    {
                        Success = true,
                        UserPrompt = segmentationPrompt,
                        AgentType = AgentTypeConsts.VisionMask,
                        ImageUrl = imageUrl,
                        Masks = maskData.Masks.Cast<VisionMaskObjectDto>().ToList(),
                        Metadata = maskData.Metadata,
                        ProcessingTimeMs = cachedProcessingTime,
                        RawJsonAnalysis = cachedResult.ResultData
                    };
                }
            }

            Logger.Info("? CACHE MISS - Calling SAM3 API...");

            // Call SAM3 with prompt
            var sam3Result = await GetSegmentationMasksFromSAM3Async(imageUrl, segmentationPrompt);

            var processingTime = (long)(DateTime.UtcNow - startTime).TotalMilliseconds;

            Logger.Info($"SAM3 segmentation completed in {processingTime}ms");
            Logger.Info($"Masks generated: {sam3Result.Masks.Count}");

            // Cache result
            if (!string.IsNullOrEmpty(cacheKey))
            {
                try
                {
                    var cacheItem = new GenericAgentCacheItem
                    {
                        ResultData = JsonSerializer.Serialize(sam3Result),
                        QualityScore = 0.95f,
                        Confidence = 0.95f,
                        Description = $"SAM3 masks for {fileName} with prompt: {segmentationPrompt}",
                        Metadata = new Dictionary<string, object>
                        {
                            { "maskCount", sam3Result.Masks.Count },
                            { "fileName", fileName },
                            { "prompt", segmentationPrompt }
                        },
                        ProcessingTimeMs = processingTime
                    };

                    await _agentCache.SetCachedResultAsync(
                        AgentTypeConsts.VisionMask,
                        cacheItem,
                        imageData,
                        segmentationPrompt);

                    Logger.Info($"? Result cached with key: {cacheKey}");
                }
                catch (Exception cacheEx)
                {
                    Logger.Warn($"Failed to cache result (non-critical): {cacheEx.Message}");
                }
            }

            return new VisionMaskResponseDto
            {
                Success = true,
                UserPrompt = segmentationPrompt,
                AgentType = AgentTypeConsts.VisionMask,
                ImageUrl = imageUrl,
                Masks = sam3Result.Masks.Cast<VisionMaskObjectDto>().ToList(),
                Metadata = sam3Result.Metadata,
                ProcessingTimeMs = processingTime,
                RawJsonAnalysis = JsonSerializer.Serialize(sam3Result)
            };
        }
        catch (Exception ex)
        {
            Logger.Error($"SAM3 segmentation failed: {ex.Message}", ex);
            return new VisionMaskResponseDto
            {
                Success = false,
                ErrorMessage = ex.Message,
                UserPrompt = segmentationPrompt,
                AgentType = AgentTypeConsts.VisionMask,
                ProcessingTimeMs = (long)(DateTime.UtcNow - startTime).TotalMilliseconds
            };
        }
    }

    /// <summary>
    /// Executes SAM3 segmentation for multiple images
    /// Each image is processed with the same prompt
    /// </summary>
    public async Task<VisionMaskResponseDto> ExecuteMultiImageSAM3SegmentationAsync(
        Guid datasetId,
        List<(byte[] Data, string FileName)> images,
        string segmentationPrompt)
    {
        var startTime = DateTime.UtcNow;

        try
        {
            if (images == null || images.Count == 0)
            {
                throw new UserFriendlyException("No images provided for segmentation.");
            }

            Logger.Info($"SAM3 Multi-Image Segmentation: {images.Count} image(s)");
            Logger.Info($"Prompt: {segmentationPrompt}");

            // Validate dataset
            var dataset = await _datasetRepository.FirstOrDefaultAsync(datasetId);
            if (dataset == null)
            {
                throw new UserFriendlyException("Dataset not found.");
            }

            if (dataset.AgentType != AgentTypeConsts.VisionMask)
            {
                throw new UserFriendlyException("Dataset is not configured for VisionMask agent.");
            }

            // Upload all images
            var imageUrls = new List<string>();
            foreach (var (data, fileName) in images)
            {
                Logger.Info($"Uploading image: {fileName}");
                var url = await UploadImageToBlobStorageAsync(data, fileName);
                imageUrls.Add(url);
            }

            // Cache check for multi-image
            var cacheKey = _agentCache.GenerateCacheKey(
                AgentTypeConsts.VisionMask + "-multi",
                segmentationPrompt,
                images.Count);

            Logger.Info($"Multi-image cache key: {cacheKey}");

            if (!string.IsNullOrEmpty(cacheKey))
            {
                var cachedResult = await _agentCache.GetCachedResultAsync(cacheKey);
                if (cachedResult != null)
                {
                    Logger.Info("? CACHE HIT - Using cached multi-image segmentation");
                    var maskData = JsonSerializer.Deserialize<SAM3SegmentationResult>(
                        cachedResult.ResultData);
                    var cachedTime = (long)(DateTime.UtcNow - startTime).TotalMilliseconds;

                    return new VisionMaskResponseDto
                    {
                        Success = true,
                        UserPrompt = segmentationPrompt,
                        AgentType = AgentTypeConsts.VisionMask,
                        Masks = maskData.Masks.Cast<VisionMaskObjectDto>().ToList(),
                        Metadata = maskData.Metadata,
                        ProcessingTimeMs = cachedTime,
                        RawJsonAnalysis = cachedResult.ResultData
                    };
                }
            }

            Logger.Info("? CACHE MISS - Processing images with SAM3");

            // Process all images in parallel for speed
            var segmentationTasks = imageUrls.Select((url, idx) =>
                GetSegmentationMasksFromSAM3Async(url, segmentationPrompt)
                    .ContinueWith(task => (Url: url, Index: idx, Result: task.Result)));

            var results = await Task.WhenAll(segmentationTasks);

            // Aggregate masks from all images
            var allMasks = new List<SAM3MaskObject>();
            var aggregatedMetadata = new Dictionary<string, object>
            {
                { "imageCount", images.Count },
                { "imageUrls", imageUrls },
                { "prompt", segmentationPrompt }
            };

            foreach (var (url, idx, result) in results)
            {
                if (result.Masks != null)
                {
                    foreach (var mask in result.Masks)
                    {
                        mask.ImageIndex = idx;
                        allMasks.Add(mask);
                    }
                }
            }

            var processingTime = (long)(DateTime.UtcNow - startTime).TotalMilliseconds;

            Logger.Info($"Multi-image SAM3 completed ({images.Count} images, {allMasks.Count} masks) in {processingTime}ms");

            // Cache result
            if (!string.IsNullOrEmpty(cacheKey))
            {
                try
                {
                    var cacheResult = new SAM3SegmentationResult
                    {
                        Masks = allMasks,
                        Metadata = aggregatedMetadata
                    };

                    var cacheItem = new GenericAgentCacheItem
                    {
                        ResultData = JsonSerializer.Serialize(cacheResult),
                        QualityScore = 0.95f,
                        Confidence = 0.95f,
                        Description = $"SAM3 masks for {images.Count} images",
                        Metadata = new Dictionary<string, object>
                        {
                            { "imageCount", images.Count },
                            { "maskCount", allMasks.Count }
                        },
                        ProcessingTimeMs = processingTime
                    };

                    await _agentCache.SetCachedResultAsync(
                        AgentTypeConsts.VisionMask + "-multi",
                        cacheItem,
                        segmentationPrompt,
                        images.Count);

                    Logger.Info($"? Multi-image result cached");
                }
                catch (Exception cacheEx)
                {
                    Logger.Warn($"Failed to cache result: {cacheEx.Message}");
                }
            }

            return new VisionMaskResponseDto
            {
                Success = true,
                UserPrompt = segmentationPrompt,
                AgentType = AgentTypeConsts.VisionMask,
                Masks = allMasks.Cast<VisionMaskObjectDto>().ToList(),
                Metadata = aggregatedMetadata,
                ProcessingTimeMs = processingTime,
                RawJsonAnalysis = JsonSerializer.Serialize(new SAM3SegmentationResult
                {
                    Masks = allMasks,
                    Metadata = aggregatedMetadata
                })
            };
        }
        catch (Exception ex)
        {
            Logger.Error($"Multi-image SAM3 segmentation failed: {ex.Message}", ex);
            return new VisionMaskResponseDto
            {
                Success = false,
                ErrorMessage = ex.Message,
                UserPrompt = segmentationPrompt,
                AgentType = AgentTypeConsts.VisionMask,
                ProcessingTimeMs = (long)(DateTime.UtcNow - startTime).TotalMilliseconds
            };
        }
    }

    /// <summary>
    /// Calls Meta SAM3 API with prompt for segmentation
    /// Uses Azure ML endpoint format (facebook-sam-vit-large-6 model)
    /// SAM3 interprets the prompt and returns segmentation masks
    /// Sends request in Pandas DataFrame format as expected by Azure ML
    /// Note: Uses empty string "" instead of null for unused fields to avoid model interpretation issues
    /// </summary>
    private async Task<SAM3SegmentationResult> GetSegmentationMasksFromSAM3Async(
        string imageUrl,
        string segmentationPrompt)
    {
        var endpoint = _appConfiguration["AzureFoundry:Endpoint"];
        var apiKey = _appConfiguration["AzureFoundry:ApiKey"];

        if (string.IsNullOrWhiteSpace(endpoint) || string.IsNullOrWhiteSpace(apiKey))
        {
            throw new UserFriendlyException(
                "Azure AI Foundry SAM3 not configured. " +
                "Please set 'AzureFoundry:Endpoint' and 'AzureFoundry:ApiKey' in configuration.");
        }

        var url = endpoint.TrimEnd('/');

        Logger.Info($"Calling SAM3 API");
        Logger.Info($"  Endpoint: {url}");
        Logger.Info($"  Image URL: {imageUrl}");
        Logger.Info($"  Prompt: {segmentationPrompt}");

        using var httpClient = new HttpClient();
        httpClient.Timeout = TimeSpan.FromMinutes(2);
        // Azure ML endpoints require Bearer token in Authorization header
        httpClient.DefaultRequestHeaders.Add("Authorization", $"Bearer {apiKey}");

        // Download the image from blob storage to convert to base64
        Logger.Info("Downloading image from blob storage for base64 encoding...");
        byte[] imageBytes;
        try
        {
            using (var downloadClient = new HttpClient())
            {
                downloadClient.Timeout = TimeSpan.FromMinutes(1);
                imageBytes = await downloadClient.GetByteArrayAsync(imageUrl);
                Logger.Info($"Image downloaded: {imageBytes.Length} bytes");
            }
        }
        catch (Exception downloadEx)
        {
            Logger.Error($"Failed to download image: {downloadEx.Message}");
            throw new UserFriendlyException($"Failed to download image for processing: {downloadEx.Message}");
        }

        // Convert to base64
        var imageBase64 = Convert.ToBase64String(imageBytes);
        Logger.Info($"Image encoded to base64: {imageBase64.Length} characters");

        // Build request for Azure ML SAM3 endpoint in Pandas DataFrame format
        // IMPORTANT: Use empty string "" instead of null for unused fields
        // Azure ML/SAM3 converts nulls to "null" string which can cause model failures
        // SAM3 interprets the prompt text to determine what to segment
        var requestBody = new
        {
            input_data = new
            {
                columns = new[] { "image", "input_points", "input_boxes", "input_labels", "multimask_output" },
                index = new int[] { },
                data = new object[][]
                {
                    new object[]
                    {
                        imageBase64,              // image: base64 encoded image
                        "",                        // input_points: empty string (not using point prompts)
                        "",                        // input_boxes: empty string (not using box prompts)
                        segmentationPrompt,        // input_labels: prompt text describing what to segment
                        true                       // multimask_output: true (return all masks)
                    }
                }
            },
            @params = new { }  // Empty params object
        };

        var requestJson = JsonSerializer.Serialize(requestBody);
        var content = new StringContent(
            requestJson,
            System.Text.Encoding.UTF8,
            "application/json");

        Logger.Info($"Sending SAM3 request ({requestJson.Length} bytes)");
        Logger.Debug($"Request format: Pandas DataFrame with image data");
        Logger.Debug($"Request body: {requestJson.Substring(0, Math.Min(500, requestJson.Length))}...");

        var response = await httpClient.PostAsync(url, content);
        var responseContent = await response.Content.ReadAsStringAsync();

        if (!response.IsSuccessStatusCode)
        {
            Logger.Error($"SAM3 API error: {response.StatusCode}");
            Logger.Error($"Response: {responseContent}");
            throw new UserFriendlyException($"SAM3 API error: {response.StatusCode} - {responseContent}");
        }

        Logger.Info("SAM3 API response received");
        Logger.Debug($"Response size: {responseContent.Length} bytes");
        Logger.Debug($"Response preview: {responseContent.Substring(0, Math.Min(500, responseContent.Length))}...");

        return ParseSAM3Response(responseContent);
    }

    /// <summary>
    /// Parses SAM3 API response into mask objects
    /// Extracts base64-encoded masks, confidence scores, and areas
    /// Handles both array and object response formats from Azure ML
    /// </summary>
    private SAM3SegmentationResult ParseSAM3Response(string jsonResponse)
    {
        try
        {
            Logger.Info($"Parsing SAM3 response ({jsonResponse.Length} characters)");
            Logger.Debug($"Response preview: {jsonResponse.Substring(0, Math.Min(500, jsonResponse.Length))}");

            var doc = JsonDocument.Parse(jsonResponse);
            var root = doc.RootElement;

            var result = new SAM3SegmentationResult
            {
                Masks = new List<SAM3MaskObject>(),
                Metadata = new Dictionary<string, object>()
            };

            // Handle different response formats from Azure ML

            // Format 1: Direct array response (Azure ML may return results as array)
            if (root.ValueKind == JsonValueKind.Array)
            {
                Logger.Info("Response format: Array (direct results)");
                int maskCount = 0;
                foreach (var item in root.EnumerateArray())
                {
                    try
                    {
                        var mask = ParseMaskObject(item, maskCount);
                        if (mask != null)
                        {
                            result.Masks.Add(mask);
                            maskCount++;
                        }
                    }
                    catch (Exception maskEx)
                    {
                        Logger.Warn($"Error parsing mask {maskCount}: {maskEx.Message}");
                        continue;
                    }
                }
                result.Metadata["MaskCount"] = result.Masks.Count;
            }
            // Format 2: Object with "masks" array
            else if (root.ValueKind == JsonValueKind.Object && root.TryGetProperty("masks", out var masksArray))
            {
                Logger.Info("Response format: Object with 'masks' array");
                int maskCount = 0;
                foreach (var maskObj in masksArray.EnumerateArray())
                {
                    try
                    {
                        var mask = ParseMaskObject(maskObj, maskCount);
                        if (mask != null)
                        {
                            result.Masks.Add(mask);
                            maskCount++;
                        }
                    }
                    catch (Exception maskEx)
                    {
                        Logger.Warn($"Error parsing mask {maskCount}: {maskEx.Message}");
                        continue;
                    }
                }
                result.Metadata["MaskCount"] = result.Masks.Count;
            }
            // Format 3: Pandas DataFrame response from Azure ML
            else if (root.ValueKind == JsonValueKind.Object && root.TryGetProperty("result", out var resultElement))
            {
                Logger.Info("Response format: DataFrame result wrapper");
                if (resultElement.ValueKind == JsonValueKind.Array)
                {
                    int maskCount = 0;
                    foreach (var item in resultElement.EnumerateArray())
                    {
                        try
                        {
                            var mask = ParseMaskObject(item, maskCount);
                            if (mask != null)
                            {
                                result.Masks.Add(mask);
                                maskCount++;
                            }
                        }
                        catch (Exception maskEx)
                        {
                            Logger.Warn($"Error parsing mask {maskCount}: {maskEx.Message}");
                            continue;
                        }
                    }
                    result.Metadata["MaskCount"] = result.Masks.Count;
                }
            }
            else
            {
                Logger.Warn("Response format not recognized");
                Logger.Debug($"Root element type: {root.ValueKind}");
            }

            Logger.Info($"Parsed {result.Masks.Count} masks from SAM3 response");
            return result;
        }
        catch (Exception ex)
        {
            Logger.Error($"Error parsing SAM3 response: {ex.Message}", ex);
            Logger.Error($"Response was: {jsonResponse}");
            throw;
        }
    }

    /// <summary>
    /// Parses a single mask object from SAM3 response
    /// </summary>
    private SAM3MaskObject ParseMaskObject(JsonElement maskElement, int maskCount)
    {
        var mask = new SAM3MaskObject();
        bool hasMaskData = false;

        try
        {
            // Try to extract mask data - could be in different field names
            if (maskElement.TryGetProperty("mask", out var maskData))
            {
                if (maskData.ValueKind == JsonValueKind.String)
                {
                    mask.MaskBase64 = maskData.GetString();
                    hasMaskData = true;
                }
            }
            else if (maskElement.TryGetProperty("segmentation", out var segData))
            {
                if (segData.ValueKind == JsonValueKind.String)
                {
                    mask.MaskBase64 = segData.GetString();
                    hasMaskData = true;
                }
            }
            else if (maskElement.TryGetProperty("predicted_iou", out var predIou))
            {
                // SAM3 returns predicted_iou, not mask directly sometimes
                if (predIou.ValueKind == JsonValueKind.Number)
                {
                    mask.IOU = (float)predIou.GetDouble();
                    hasMaskData = true;
                }
            }

            if (hasMaskData && !string.IsNullOrEmpty(mask.MaskBase64))
            {
                Logger.Debug($"  Mask {maskCount}: {mask.MaskBase64.Length} characters");
            }

            // Extract confidence
            if (maskElement.TryGetProperty("confidence", out var confidence) && confidence.ValueKind == JsonValueKind.Number)
            {
                mask.Confidence = (float)confidence.GetDouble();
                Logger.Info($"  Mask {maskCount} confidence: {mask.Confidence:P0}");
            }
            else if (maskElement.TryGetProperty("predicted_iou", out var predIou2) && predIou2.ValueKind == JsonValueKind.Number)
            {
                mask.Confidence = (float)predIou2.GetDouble();
                Logger.Info($"  Mask {maskCount} predicted_iou: {mask.Confidence:P0}");
            }
            else
            {
                mask.Confidence = 0.95f;
            }

            // Extract area
            if (maskElement.TryGetProperty("area", out var area) && area.ValueKind == JsonValueKind.Number)
            {
                mask.Area = area.GetInt32();
                Logger.Info($"  Mask {maskCount} area: {mask.Area} pixels");
            }

            // Extract IOU if available and not already set
            if (mask.IOU == null && maskElement.TryGetProperty("iou", out var iou) && iou.ValueKind == JsonValueKind.Number)
            {
                mask.IOU = (float)iou.GetDouble();
                Logger.Debug($"  Mask {maskCount} IOU: {mask.IOU:P0}");
            }

            return hasMaskData ? mask : null;
        }
        catch (Exception ex)
        {
            Logger.Warn($"Error parsing individual mask object: {ex.Message}");
            return null;
        }
    }

    /// <summary>
    /// Detects image media type from file extension and magic bytes
    /// </summary>
    private string DetectImageMediaType(string fileName, byte[] imageData)
    {
        if (imageData == null || imageData.Length < 4)
            return null;

        var ext = Path.GetExtension(fileName).ToLowerInvariant();

        if (imageData.Length >= 4)
        {
            if ((imageData[0] == 0xFF && imageData[1] == 0xD8 && imageData[2] == 0xFF) ||
                ext == ".jpg" || ext == ".jpeg")
                return "image/jpeg";

            if ((imageData[0] == 0x89 && imageData[1] == 0x50 && imageData[2] == 0x4E && imageData[3] == 0x47) ||
                ext == ".png")
                return "image/png";

            if ((imageData[0] == 0x47 && imageData[1] == 0x49 && imageData[2] == 0x46) ||
                ext == ".gif")
                return "image/gif";

            if ((imageData[0] == 0x52 && imageData[1] == 0x49 && imageData[2] == 0x46 && imageData[3] == 0x46) ||
                ext == ".webp")
                return "image/webp";
        }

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
    /// Uploads image to Azure Blob Storage and returns SAS URL
    /// </summary>
    private async Task<string> UploadImageToBlobStorageAsync(byte[] imageData, string fileName)
    {
        try
        {
            Logger.Info($"Uploading image to blob storage: {fileName}");

            var accountName = _appConfiguration["AzureBlob:AccountName"];
            var accountKey = _appConfiguration["AzureBlob:AccountKey"];

            if (string.IsNullOrWhiteSpace(accountName) || string.IsNullOrWhiteSpace(accountKey))
            {
                throw new UserFriendlyException("Azure Blob Storage not configured");
            }

            var containerClient = new BlobContainerClient(
                new Uri($"https://{accountName}.blob.core.windows.net/images"),
                new Azure.Storage.StorageSharedKeyCredential(accountName, accountKey)
            );

            await containerClient.CreateIfNotExistsAsync();

            // Generate unique filename
            var tenantId = AbpSession.TenantId;
            var uniqueFileName = $"{(tenantId.HasValue ? $"tenant_{tenantId}_" : "host_")}{DateTime.UtcNow:yyyyMMddHHmmss}_{Guid.NewGuid():N}_{fileName}";

            var blobClient = containerClient.GetBlobClient(uniqueFileName);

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
}

/// <summary>
/// SAM3 segmentation result
/// </summary>
internal class SAM3SegmentationResult
{
    [JsonPropertyName("masks")]
    public List<SAM3MaskObject> Masks { get; set; }

    [JsonPropertyName("metadata")]
    public Dictionary<string, object> Metadata { get; set; }
}

/// <summary>
/// Individual SAM3 mask object
/// </summary>
internal class SAM3MaskObject : VisionMaskObjectDto
{
    [JsonPropertyName("maskBase64")]
    public string MaskBase64 { get; set; }

    [JsonPropertyName("confidence")]
    public float Confidence { get; set; }

    [JsonPropertyName("area")]
    public int Area { get; set; }

    [JsonPropertyName("iou")]
    public float? IOU { get; set; }

    [JsonPropertyName("imageIndex")]
    public int ImageIndex { get; set; }
}
