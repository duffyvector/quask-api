# Image Agent - Integration Guide

## Overview

This guide shows how to fully integrate the Image Agent into your application.

---

## Step 1: Register the ImageAgentExecutor

The executor should be automatically registered through the dependency injection container. If needed, add to your module:

```csharp
// In vectorappApplicationModule.cs or similar DI configuration

public override void Initialize()
{
    IocManager.RegisterAssemblyByConvention(typeof(ImageAgentExecutor).Assembly);
    // ... other registrations
}
```

**Or explicitly register:**
```csharp
IocManager.Register(
    typeof(IAgentExecutor),
    typeof(ImageAgentExecutor),
    DependencyLifeStyle.Transient);
```

The executor implements `IAgentExecutor`, so it will be available through dependency injection:

```csharp
[Dependency]
public ImageAgentExecutor ImageAgent { get; set; }
```

---

## Step 2: Create API Controller/Endpoint

### Controller Implementation

```csharp
using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Abp.AspNetCore.Mvc.Authorization;
using Abp.UI;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using vectorapp.Configuration.Agents;
using vectorapp.Configuration.Dtos;

namespace vectorapp.Web.Host.Controllers;

/// <summary>
/// API endpoints for image analysis
/// </summary>
[AbpMvcAuthorize]
[ApiController]
[Route("api/[controller]")]
public class ImageAgentController : vectorappControllerBase
{
    private readonly ImageAgentExecutor _imageAgent;
    private readonly IRepository<Dataset, Guid> _datasetRepository;

    public ImageAgentController(
        ImageAgentExecutor imageAgent,
        IRepository<Dataset, Guid> datasetRepository)
    {
        _imageAgent = imageAgent;
        _datasetRepository = datasetRepository;
    }

    /// <summary>
    /// Analyzes a single image with provided prompt
    /// </summary>
    /// <param name="datasetId">Dataset ID for the Image agent</param>
    /// <param name="file">Image file to analyze</param>
    /// <param name="prompt">Analysis prompt/instructions</param>
    /// <returns>Analysis result with metadata and insights</returns>
    [HttpPost("analyze")]
    [ProduceResponseType(typeof(ImageAgentResponseDto), 200)]
    public async Task<IActionResult> AnalyzeSingleImage(
        [FromQuery] Guid datasetId,
        [FromForm] IFormFile file,
        [FromForm] string prompt)
    {
        try
        {
            // Validate inputs
            if (file == null || file.Length == 0)
            {
                return BadRequest(new { error = "Image file is required" });
            }

            if (string.IsNullOrWhiteSpace(prompt))
            {
                return BadRequest(new { error = "Analysis prompt is required" });
            }

            // Read image bytes
            byte[] imageData;
            using (var stream = new MemoryStream())
            {
                await file.CopyToAsync(stream);
                imageData = stream.ToArray();
            }

            // Validate dataset exists and is Image agent type
            var dataset = await _datasetRepository.FirstOrDefaultAsync(datasetId);
            if (dataset == null)
            {
                return NotFound(new { error = "Dataset not found" });
            }

            if (dataset.AgentType != AgentTypeConsts.Image)
            {
                return BadRequest(new { error = "Dataset is not configured for image analysis" });
            }

            // Execute analysis
            var result = await _imageAgent.ExecuteImageAnalysisAsync(
                datasetId,
                imageData,
                file.FileName,
                prompt
            );

            return Ok(result);
        }
        catch (UserFriendlyException ex)
        {
            Logger.Warn($"Image analysis error: {ex.Message}");
            return BadRequest(new { error = ex.Message });
        }
        catch (Exception ex)
        {
            Logger.Error($"Unexpected error in image analysis: {ex.Message}", ex);
            return StatusCode(500, new { error = "An error occurred while analyzing the image" });
        }
    }

    /// <summary>
    /// Analyzes multiple images together for comparative analysis
    /// </summary>
    /// <param name="datasetId">Dataset ID for the Image agent</param>
    /// <param name="files">Array of image files</param>
    /// <param name="prompt">Analysis prompt/instructions</param>
    /// <returns>Combined analysis of all images</returns>
    [HttpPost("analyze-multiple")]
    [ProduceResponseType(typeof(ImageAgentResponseDto), 200)]
    public async Task<IActionResult> AnalyzeMultipleImages(
        [FromQuery] Guid datasetId,
        [FromForm] IFormFileCollection files,
        [FromForm] string prompt)
    {
        try
        {
            // Validate inputs
            if (files == null || files.Count == 0)
            {
                return BadRequest(new { error = "At least one image file is required" });
            }

            if (string.IsNullOrWhiteSpace(prompt))
            {
                return BadRequest(new { error = "Analysis prompt is required" });
            }

            // Validate dataset
            var dataset = await _datasetRepository.FirstOrDefaultAsync(datasetId);
            if (dataset == null)
            {
                return NotFound(new { error = "Dataset not found" });
            }

            if (dataset.AgentType != AgentTypeConsts.Image)
            {
                return BadRequest(new { error = "Dataset is not configured for image analysis" });
            }

            // Read all image bytes
            var imageList = new List<(byte[] Data, string FileName)>();
            foreach (var file in files)
            {
                byte[] imageData;
                using (var stream = new MemoryStream())
                {
                    await file.CopyToAsync(stream);
                    imageData = stream.ToArray();
                }

                imageList.Add((imageData, file.FileName));
            }

            // Execute analysis
            var result = await _imageAgent.ExecuteMultiImageAnalysisAsync(
                datasetId,
                imageList,
                prompt
            );

            return Ok(result);
        }
        catch (UserFriendlyException ex)
        {
            Logger.Warn($"Multi-image analysis error: {ex.Message}");
            return BadRequest(new { error = ex.Message });
        }
        catch (Exception ex)
        {
            Logger.Error($"Unexpected error in multi-image analysis: {ex.Message}", ex);
            return StatusCode(500, new { error = "An error occurred while analyzing the images" });
        }
    }

    /// <summary>
    /// Analyzes an image from a URL
    /// </summary>
    /// <param name="datasetId">Dataset ID</param>
    /// <param name="imageUrl">URL to the image</param>
    /// <param name="prompt">Analysis prompt</param>
    /// <returns>Analysis result</returns>
    [HttpPost("analyze-url")]
    [ProduceResponseType(typeof(ImageAgentResponseDto), 200)]
    public async Task<IActionResult> AnalyzeImageFromUrl(
        [FromQuery] Guid datasetId,
        [FromQuery] string imageUrl,
        [FromQuery] string prompt)
    {
        try
        {
            // Validate inputs
            if (string.IsNullOrWhiteSpace(imageUrl))
            {
                return BadRequest(new { error = "Image URL is required" });
            }

            if (string.IsNullOrWhiteSpace(prompt))
            {
                return BadRequest(new { error = "Analysis prompt is required" });
            }

            // Validate dataset
            var dataset = await _datasetRepository.FirstOrDefaultAsync(datasetId);
            if (dataset == null)
            {
                return NotFound(new { error = "Dataset not found" });
            }

            if (dataset.AgentType != AgentTypeConsts.Image)
            {
                return BadRequest(new { error = "Dataset is not configured for image analysis" });
            }

            // Download image from URL
            using (var httpClient = new HttpClient())
            {
                var response = await httpClient.GetAsync(imageUrl);
                if (!response.IsSuccessStatusCode)
                {
                    return BadRequest(new { error = "Failed to download image from URL" });
                }

                var imageData = await response.Content.ReadAsByteArrayAsync();
                var fileName = Path.GetFileName(new Uri(imageUrl).LocalPath) ?? "image.jpg";

                // Execute analysis (no re-upload since we're using the URL)
                var result = await _imageAgent.ExecuteImageAnalysisAsync(
                    datasetId,
                    imageData,
                    fileName,
                    prompt,
                    imageUrl // Pass the original URL
                );

                return Ok(result);
            }
        }
        catch (UserFriendlyException ex)
        {
            Logger.Warn($"URL image analysis error: {ex.Message}");
            return BadRequest(new { error = ex.Message });
        }
        catch (Exception ex)
        {
            Logger.Error($"Unexpected error analyzing URL image: {ex.Message}", ex);
            return StatusCode(500, new { error = "An error occurred while analyzing the image from URL" });
        }
    }
}
```

---

## Step 3: Register the Controller

In your ASP.NET Core startup:

```csharp
// In Startup.cs or Program.cs
public void ConfigureServices(IServiceCollection services)
{
    // ... existing services
    
    services.AddControllers()
        .AddApplicationPart(typeof(ImageAgentController).Assembly);
}
```

Or in your module configuration:

```csharp
// In vectorappWebCoreModule.cs
Configuration.Modules.AbpAspNetCore()
    .CreateControllersForAppServices(
        typeof(ImageAgentController).Assembly,
        typeof(vectorappApplicationModule).Assembly
    );
```

---

## Step 4: Create Razor Page

### Upload and Analysis Page

```csharp
// Pages/ImageAnalysis.cshtml.cs

using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Abp.AspNetCore.Mvc.Authorization;
using Abp.Domain.Repositories;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using vectorapp.Authorization;
using vectorapp.Configuration.Agents;
using vectorapp.Configuration.Dtos;

namespace vectorapp.Web.Pages;

[AbpMvcAuthorize]
public class ImageAnalysisModel : vectorappPageModelBase
{
    private readonly ImageAgentExecutor _imageAgent;
    private readonly IRepository<Dataset, Guid> _datasetRepository;

    public ImageAnalysisModel(
        ImageAgentExecutor imageAgent,
        IRepository<Dataset, Guid> datasetRepository)
    {
        _imageAgent = imageAgent;
        _datasetRepository = datasetRepository;
    }

    [BindProperty]
    public IFormFile ImageFile { get; set; }

    [BindProperty]
    public string AnalysisPrompt { get; set; }

    [BindProperty]
    public Guid DatasetId { get; set; }

    public ImageAgentResponseDto AnalysisResult { get; set; }
    public string ErrorMessage { get; set; }
    public List<Dataset> AvailableDatasets { get; set; } = new();

    public async Task OnGetAsync(Guid? datasetId)
    {
        // Load available Image agent datasets
        var datasets = await _datasetRepository.GetAllListAsync(
            d => d.AgentType == AgentTypeConsts.Image && !d.IsDeleted
        );

        AvailableDatasets = datasets;

        if (datasetId.HasValue)
        {
            DatasetId = datasetId.Value;
        }
    }

    public async Task<IActionResult> OnPostAsync()
    {
        // Validate inputs
        if (ImageFile == null || ImageFile.Length == 0)
        {
            ModelState.AddModelError("ImageFile", "Please select an image file");
            await OnGetAsync(DatasetId);
            return Page();
        }

        if (string.IsNullOrWhiteSpace(AnalysisPrompt))
        {
            ModelState.AddModelError("AnalysisPrompt", "Please enter an analysis prompt");
            await OnGetAsync(DatasetId);
            return Page();
        }

        if (DatasetId == Guid.Empty)
        {
            ModelState.AddModelError("DatasetId", "Please select a dataset");
            await OnGetAsync(DatasetId);
            return Page();
        }

        try
        {
            // Validate dataset
            var dataset = await _datasetRepository.FirstOrDefaultAsync(DatasetId);
            if (dataset == null)
            {
                ErrorMessage = "Dataset not found";
                await OnGetAsync(DatasetId);
                return Page();
            }

            if (dataset.AgentType != AgentTypeConsts.Image)
            {
                ErrorMessage = "Invalid dataset for image analysis";
                await OnGetAsync(DatasetId);
                return Page();
            }

            // Read image bytes
            byte[] imageData;
            using (var stream = new MemoryStream())
            {
                await ImageFile.CopyToAsync(stream);
                imageData = stream.ToArray();
            }

            // Analyze image
            AnalysisResult = await _imageAgent.ExecuteImageAnalysisAsync(
                DatasetId,
                imageData,
                ImageFile.FileName,
                AnalysisPrompt
            );

            if (!AnalysisResult.Success)
            {
                ErrorMessage = AnalysisResult.ErrorMessage;
            }
        }
        catch (Exception ex)
        {
            Logger.Error($"Error analyzing image: {ex.Message}", ex);
            ErrorMessage = "An error occurred while analyzing the image";
        }

        await OnGetAsync(DatasetId);
        return Page();
    }
}
```

### Razor Page View

```html
@page "/image-analysis/{datasetId:guid?}"
@model ImageAnalysisModel
@{
    ViewData["Title"] = "Image Analysis";
}

<div class="container mt-5">
    <h1>@ViewData["Title"]</h1>

    @if (!string.IsNullOrEmpty(Model.ErrorMessage))
    {
        <div class="alert alert-danger alert-dismissible fade show" role="alert">
            @Model.ErrorMessage
            <button type="button" class="btn-close" data-bs-dismiss="alert"></button>
        </div>
    }

    <div class="row">
        <div class="col-md-6">
            <form method="post" enctype="multipart/form-data" class="card">
                <div class="card-body">
                    <h5 class="card-title">Upload and Analyze</h5>

                    <div class="mb-3">
                        <label for="datasetSelect" class="form-label">Select Dataset</label>
                        <select id="datasetSelect" name="DatasetId" class="form-select" required>
                            <option value="">-- Choose a dataset --</option>
                            @foreach (var dataset in Model.AvailableDatasets)
                            {
                                <option value="@dataset.Id" 
                                    @(Model.DatasetId == dataset.Id ? "selected" : "")>
                                    @dataset.Name
                                </option>
                            }
                        </select>
                    </div>

                    <div class="mb-3">
                        <label for="imageFile" class="form-label">Select Image</label>
                        <input type="file" id="imageFile" name="ImageFile" 
                            class="form-control" accept="image/*" required />
                        <small class="text-muted">
                            Supported: JPEG, PNG, WebP, GIF, BMP, TIFF
                        </small>
                    </div>

                    <div class="mb-3">
                        <label for="prompt" class="form-label">Analysis Prompt</label>
                        <textarea id="prompt" name="AnalysisPrompt" class="form-control" 
                            rows="5" required placeholder="Describe what you want to analyze..."></textarea>
                    </div>

                    <button type="submit" class="btn btn-primary">
                        <i class="fa fa-search"></i> Analyze Image
                    </button>
                </div>
            </form>
        </div>

        @if (Model.AnalysisResult != null)
        {
            <div class="col-md-6">
                <div class="card">
                    <div class="card-body">
                        <h5 class="card-title">Analysis Result</h5>

                        @if (Model.AnalysisResult.Success)
                        {
                            <div class="mb-3">
                                <label class="form-label font-weight-bold">Analysis</label>
                                <p>@Model.AnalysisResult.AnalysisText</p>
                            </div>

                            @if (Model.AnalysisResult.Tags.Count > 0)
                            {
                                <div class="mb-3">
                                    <label class="form-label font-weight-bold">Tags</label>
                                    <div>
                                        @foreach (var tag in Model.AnalysisResult.Tags)
                                        {
                                            <span class="badge bg-info">@tag</span>
                                        }
                                    </div>
                                </div>
                            }

                            @if (Model.AnalysisResult.SuggestedFollowUps.Count > 0)
                            {
                                <div class="mb-3">
                                    <label class="form-label font-weight-bold">Suggested Follow-ups</label>
                                    <ul>
                                        @foreach (var followUp in Model.AnalysisResult.SuggestedFollowUps)
                                        {
                                            <li>@followUp</li>
                                        }
                                    </ul>
                                </div>
                            }

                            <small class="text-muted">
                                Processing time: @Model.AnalysisResult.ProcessingTimeMs ms
                            </small>
                        }
                        else
                        {
                            <div class="alert alert-warning">
                                @Model.AnalysisResult.ErrorMessage
                            </div>
                        }
                    </div>
                </div>
            </div>
        }
    </div>
</div>

<style>
    .card {
        box-shadow: 0 0.125rem 0.25rem rgba(0, 0, 0, 0.075);
    }
    
    .badge {
        margin-right: 5px;
        margin-bottom: 5px;
    }
</style>
```

---

## Step 5: Database Setup

### Create Image Dataset

```sql
-- Create an Image agent dataset
INSERT INTO [Datasets] (
    [Id],
    [TenantId],
    [Name],
    [AgentType],
    [AIEndPoint],
    [AIModel],
    [SystemPrompt],
    [ConnectionString],
    [ConnectionType],
    [CreationTime],
    [CreatorUserId],
    [IsDeleted]
)
VALUES (
    NEWID(),
    1,
    'Product Image Analyzer',
    'Image',
    'Anthropic',
    'claude-opus-4-20250514',
    'You are an expert product image analyzer. Analyze product images and provide detailed insights including type, features, quality assessment, and recommendations.',
    NULL,
    NULL,
    GETUTCDATE(),
    NULL,
    0
)
```

---

## Step 6: Configure Application Settings

```json
{
  "AI": {
    "Anthropic": {
      "ApiKey": "sk-ant-your-api-key-here"
    }
  },
  "AzureBlob": {
    "ConnectionString": "DefaultEndpointsProtocol=https;AccountName=yourstorage;AccountKey=yourkey;EndpointSuffix=core.windows.net",
    "AccountName": "yourstorage",
    "AccountKey": "yourkey",
    "QueryResultsContainer": "query-results",
    "ImagesContainer": "images"
  }
}
```

---

## Step 7: Test the Integration

### Test via Swagger

1. Navigate to `/swagger`
2. Expand the `ImageAgent` controller
3. Click on `/api/image-agent/analyze`
4. Click "Try it out"
5. Select a file and enter a prompt
6. Click "Execute"

### Test via Razor Page

1. Navigate to `/image-analysis`
2. Select a dataset
3. Choose an image file
4. Enter an analysis prompt
5. Click "Analyze Image"

### Test Programmatically

```csharp
// In a test or service
var result = await _imageAgent.ExecuteImageAnalysisAsync(
    datasetId: Guid.Parse("your-dataset-id"),
    imageData: File.ReadAllBytes("path/to/image.jpg"),
    fileName: "image.jpg",
    analysisPrompt: "Analyze this product image"
);

if (result.Success)
{
    Console.WriteLine(result.AnalysisText);
    Console.WriteLine($"Tags: {string.Join(", ", result.Tags)}");
}
```

---

## Step 8: Error Handling

Ensure proper error handling in your controllers:

```csharp
try
{
    var result = await _imageAgent.ExecuteImageAnalysisAsync(...);
    
    if (!result.Success)
    {
        // Log the error
        Logger.Warn($"Image analysis failed: {result.ErrorMessage}");
        
        // Return user-friendly error
        return BadRequest(new { 
            error = result.ErrorMessage,
            timestamp = DateTime.UtcNow
        });
    }
    
    return Ok(result);
}
catch (UserFriendlyException ex)
{
    // Expected business errors
    Logger.Warn($"Business error: {ex.Message}");
    return BadRequest(new { error = ex.Message });
}
catch (Exception ex)
{
    // Unexpected errors
    Logger.Error($"Unexpected error: {ex.Message}", ex);
    return StatusCode(500, new { error = "An unexpected error occurred" });
}
```

---

## Summary

The Image Agent is now fully integrated with:
- ? API Controller with 3 endpoints
- ? Razor Page for web UI
- ? Database dataset
- ? Configuration
- ? Error handling
- ? Authorization
- ? Logging

You can now start analyzing images in your application! ??
