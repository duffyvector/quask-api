using System;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Abp.Domain.Repositories;
using vectorapp.Configuration;
using vectorapp.Web.Controllers;

namespace vectorapp.Web.Host.Controllers;

/// <summary>
/// Controller for serving AI-generated dashboard previews
/// </summary>
[Route("api/[controller]")]
public class DashboardsController : vectorappControllerBase
{
    private readonly IRepository<Prompt, Guid> _promptRepository;

    public DashboardsController(IRepository<Prompt, Guid> promptRepository)
    {
        _promptRepository = promptRepository;
    }

    /// <summary>
    /// Preview an AI-generated dashboard by its ID
    /// </summary>
    /// <param name="id">Dashboard ID (matches the dashboardId from the generation response)</param>
    /// <returns>HTML content</returns>
    [HttpGet("{id}/preview")]
    public async Task<IActionResult> PreviewDashboard(Guid id)
    {
        try
        {
            Logger.Info($"Dashboard preview requested for ID: {id}");

            // Find the prompt that contains this dashboard ID
            var prompt = await _promptRepository.FirstOrDefaultAsync(p =>
                p.ResultSet != null && p.ResultSet.Contains(id.ToString()));

            if (prompt == null || string.IsNullOrEmpty(prompt.ResultSet))
            {
                return Content(GenerateNotFoundHtml(id), "text/html");
            }

            // Deserialize the stored dashboard data
            var dashboardData = JsonSerializer.Deserialize<JsonElement>(prompt.ResultSet);

            // Extract the HTML content
            if (dashboardData.TryGetProperty("htmlContent", out var htmlContentElement))
            {
                var htmlContent = htmlContentElement.GetString();

                if (!string.IsNullOrEmpty(htmlContent))
                {
                    Logger.Info($"Dashboard found and serving HTML for ID: {id}");
                    return Content(htmlContent, "text/html");
                }
            }

            // If we got here, the structure wasn't what we expected
            Logger.Warn($"Dashboard data found but htmlContent is missing or empty for ID: {id}");
            return Content(GenerateInvalidDataHtml(id), "text/html");
        }
        catch (Exception ex)
        {
            Logger.Error($"Error in dashboard preview: {ex.Message}", ex);
            return Content(GenerateErrorHtml(id, ex.Message), "text/html");
        }
    }

    /// <summary>
    /// Get data for a dashboard (placeholder for actual data endpoint)
    /// </summary>
    [HttpGet("{id}/data")]
    public IActionResult GetDashboardData(Guid id)
    {
        Logger.Info($"Dashboard data requested for ID: {id}");

        // TODO: Implement actual data fetching based on the dashboard's SQL queries
        return Json(new
        {
            success = false,
            message = "Data endpoint not yet implemented",
            dashboardId = id,
            hint = "The generated HTML dashboard calls this endpoint to fetch data. You need to execute the SQL queries stored with the dashboard and return the results here.",
            timestamp = DateTime.UtcNow
        });
    }

    /// <summary>
    /// Health check endpoint
    /// </summary>
    [HttpGet("health")]
    public IActionResult Health()
    {
        return Json(new
        {
            status = "healthy",
            controller = "DashboardsController",
            timestamp = DateTime.UtcNow
        });
    }

    private string GenerateNotFoundHtml(Guid id)
    {
        return $@"<!DOCTYPE html>
<html lang=""en"">
<head>
    <meta charset=""UTF-8"">
    <meta name=""viewport"" content=""width=device-width, initial-scale=1.0"">
    <title>Dashboard Not Found</title>
    <link rel=""stylesheet"" href=""https://cdn.jsdelivr.net/npm/bootstrap@5.1.3/dist/css/bootstrap.min.css"">
</head>
<body>
    <div class=""container mt-5"">
        <div class=""alert alert-warning"">
            <h4>?? Dashboard Not Found</h4>
            <p><strong>Dashboard ID:</strong> <code>{id}</code></p>
            <hr>
            <p>This dashboard hasn't been generated yet or has been deleted.</p>
            <p><strong>To generate a dashboard:</strong></p>
            <ol>
                <li>Go to the Custom Dashboard page</li>
                <li>Enter your prompt</li>
                <li>Click ""Generate Dashboard""</li>
            </ol>
            <div class=""mt-3"">
                <a href=""/app/main/configuration/customdashboard"" class=""btn btn-primary"">Generate New Dashboard</a>
            </div>
        </div>
    </div>
</body>
</html>";
    }

    private string GenerateInvalidDataHtml(Guid id)
    {
        return $@"<!DOCTYPE html>
<html lang=""en"">
<head>
    <meta charset=""UTF-8"">
    <meta name=""viewport"" content=""width=device-width, initial-scale=1.0"">
    <title>Invalid Dashboard Data</title>
    <link rel=""stylesheet"" href=""https://cdn.jsdelivr.net/npm/bootstrap@5.1.3/dist/css/bootstrap.min.css"">
</head>
<body>
    <div class=""container mt-5"">
        <div class=""alert alert-danger"">
            <h4>?? Invalid Dashboard Data</h4>
            <p><strong>Dashboard ID:</strong> <code>{id}</code></p>
            <hr>
            <p>The dashboard data was found but is in an invalid format.</p>
            <p>This might happen if the dashboard was partially generated or corrupted.</p>
            <div class=""mt-3"">
                <a href=""/app/main/configuration/customdashboard"" class=""btn btn-primary"">Generate New Dashboard</a>
            </div>
        </div>
    </div>
</body>
</html>";
    }

    private string GenerateErrorHtml(Guid id, string errorMessage)
    {
        return $@"<!DOCTYPE html>
<html lang=""en"">
<head>
    <meta charset=""UTF-8"">
    <meta name=""viewport"" content=""width=device-width, initial-scale=1.0"">
    <title>Error Loading Dashboard</title>
    <link rel=""stylesheet"" href=""https://cdn.jsdelivr.net/npm/bootstrap@5.1.3/dist/css/bootstrap.min.css"">
</head>
<body>
    <div class=""container mt-5"">
        <div class=""alert alert-danger"">
            <h4>? Error Loading Dashboard</h4>
            <p><strong>Dashboard ID:</strong> <code>{id}</code></p>
            <p><strong>Error:</strong> {System.Web.HttpUtility.HtmlEncode(errorMessage)}</p>
            <hr>
            <p><small>Check the application logs for more details.</small></p>
            <div class=""mt-3"">
                <a href=""/app/main/configuration/customdashboard"" class=""btn btn-primary"">Back to Dashboard Generator</a>
            </div>
        </div>
    </div>
</body>
</html>";
    }
}


