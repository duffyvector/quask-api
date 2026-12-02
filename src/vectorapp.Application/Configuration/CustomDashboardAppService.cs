using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Threading.Tasks;
using Abp.Authorization;
using Abp.Domain.Repositories;
using Abp.UI;
using vectorapp.Configuration.Agents;
using vectorapp.Configuration.Dtos;

namespace vectorapp.Configuration;

/// <summary>
/// Stores custom dashboard HTML/CSS/JS on the linked <see cref="Prompt"/> entity (<see cref="Prompt.ResultSet"/> as JSON).
/// </summary>
[AbpAuthorize]
public class CustomDashboardAppService : vectorappAppServiceBase, ICustomDashboardAppService
{
    private readonly IRepository<Prompt, Guid> _promptRepository;
    private readonly IRepository<Dataset, Guid> _datasetRepository;
    private readonly SqlQueryAgentExecutor _sqlQueryAgentExecutor;
    private readonly DashboardAgentExecutor _dashboardAgentExecutor;

    public CustomDashboardAppService(
        IRepository<Prompt, Guid> promptRepository,
        IRepository<Dataset, Guid> datasetRepository,
        SqlQueryAgentExecutor sqlQueryAgentExecutor,
        DashboardAgentExecutor dashboardAgentExecutor)
    {
        _promptRepository = promptRepository;
        _datasetRepository = datasetRepository;
        _sqlQueryAgentExecutor = sqlQueryAgentExecutor;
        _dashboardAgentExecutor = dashboardAgentExecutor;
    }

    public virtual async Task<AgentResponseDto> ExecuteCustomDashboard(ExecuteCustomDashboardInput input)
    {
        if (input == null)
        {
            throw new UserFriendlyException("Invalid input.");
        }

        if (input.PromptId == Guid.Empty)
        {
            throw new UserFriendlyException("Prompt is required.");
        }

        if (string.IsNullOrWhiteSpace(input.UserPrompt))
        {
            throw new UserFriendlyException("Please enter a question.");
        }

        var prompt = await _promptRepository.GetAsync(input.PromptId);
        if (prompt.TenantId != AbpSession.TenantId)
        {
            throw new UserFriendlyException("You are not allowed to use this prompt.");
        }

        if (!prompt.DatasetId.HasValue)
        {
            throw new UserFriendlyException("This prompt is not linked to a dataset.");
        }

        var dataset = await _datasetRepository.GetAsync(prompt.DatasetId.Value);

        // Step 1: Execute SQL query
        var sqlStep = await _sqlQueryAgentExecutor.ExecuteWithoutPersistingPromptAsync(dataset, input.UserPrompt);
        if (!sqlStep.Success)
        {
            return sqlStep;
        }

        if (sqlStep is not SqlQueryAgentResponseDto sqlOk)
        {
            throw new UserFriendlyException("Unexpected response from the SQL step.");
        }

        // Step 2: Generate dashboard with SQL context
        var dashboardResult = await _dashboardAgentExecutor.ExecuteWithSqlContextAsync(dataset, input.UserPrompt, sqlOk);

        if (dashboardResult is DashboardAgentResponseDto dashboardResponse && dashboardResponse.Success)
        {
            // Override the preview URL to include the actual promptId
            var correctPreviewUrl = $"/app/main/configuration/dashboard/preview/{input.PromptId}";

            // Step 3: Store the generated dashboard HTML in the prompt's ResultSet
            var dashboardData = new
            {
                dashboardId = dashboardResponse.DashboardId,
                dashboardName = dashboardResponse.DashboardName,
                htmlContent = dashboardResponse.HtmlContent,
                previewUrl = correctPreviewUrl, // ? Use promptId-based URL
                components = dashboardResponse.Components,
                dataEndpoint = dashboardResponse.DataEndpoint,
                generatedAt = DateTime.UtcNow,
                userPrompt = input.UserPrompt,
                promptId = input.PromptId // ? Store promptId for reference
            };

            prompt.ResultSet = JsonSerializer.Serialize(dashboardData);
            prompt.Command = sqlOk.Sql; // Store the SQL query that was executed
            await _promptRepository.UpdateAsync(prompt);

            Logger.Info($"Dashboard saved successfully. ID: {dashboardResponse.DashboardId}, Prompt ID: {input.PromptId}");

            // Update the response to return the correct preview URL
            dashboardResponse.PreviewUrl = correctPreviewUrl;
        }

        return dashboardResult;
    }

    public virtual async Task SaveCustomDashboardContent(SaveCustomDashboardContentInput input)
    {
        if (input == null)
        {
            throw new UserFriendlyException("Invalid input.");
        }

        if (input.PromptId == Guid.Empty)
        {
            throw new UserFriendlyException("Prompt id is required.");
        }

        var html = input.Html?.Trim() ?? string.Empty;
        var css = input.Css?.Trim() ?? string.Empty;
        var js = input.Javascript?.Trim() ?? string.Empty;
        if (string.IsNullOrEmpty(html) && string.IsNullOrEmpty(css) && string.IsNullOrEmpty(js))
        {
            throw new UserFriendlyException("At least one of HTML, CSS, or JavaScript must be provided.");
        }

        var prompt = await _promptRepository.GetAsync(input.PromptId);
        if (prompt.TenantId != AbpSession.TenantId)
        {
            throw new UserFriendlyException("You are not allowed to update this prompt.");
        }

        var bundle = new
        {
            html,
            css,
            javascript = js,
            sourceUserPrompt = input.SourceUserPrompt,
            savedAtUtc = DateTime.UtcNow,
        };

        prompt.ResultSet = JsonSerializer.Serialize(bundle);
        await _promptRepository.UpdateAsync(prompt);
    }

    public virtual async Task<GetDashboardByPromptIdOutput> GetDashboardByPromptId(Guid promptId)
    {
        if (promptId == Guid.Empty)
        {
            throw new UserFriendlyException("Prompt ID is required.");
        }

        var prompt = await _promptRepository.GetAsync(promptId);

        // Security check - ensure user has access to this prompt
        if (prompt.TenantId != AbpSession.TenantId)
        {
            throw new UserFriendlyException("You are not allowed to access this dashboard.");
        }

        // Check if dashboard data exists
        if (string.IsNullOrEmpty(prompt.ResultSet))
        {
            throw new UserFriendlyException("No dashboard has been generated for this prompt yet.");
        }

        try
        {
            // Deserialize the stored dashboard data
            var dashboardData = JsonSerializer.Deserialize<DashboardStoredData>(prompt.ResultSet);

            if (dashboardData == null)
            {
                throw new UserFriendlyException("Dashboard data is invalid or corrupted.");
            }

            return new GetDashboardByPromptIdOutput
            {
                DashboardId = dashboardData.DashboardId,
                DashboardName = dashboardData.DashboardName,
                HtmlContent = dashboardData.HtmlContent,
                PreviewUrl = dashboardData.PreviewUrl,
                DataEndpoint = dashboardData.DataEndpoint,
                Components = dashboardData.Components,
                GeneratedAt = dashboardData.GeneratedAt,
                UserPrompt = dashboardData.UserPrompt
            };
        }
        catch (JsonException ex)
        {
            Logger.Error($"Failed to deserialize dashboard data for prompt {promptId}: {ex.Message}", ex);
            throw new UserFriendlyException("Failed to load dashboard data. The dashboard may be corrupted.");
        }
    }

    /// <summary>
    /// Helper class for deserializing stored dashboard data
    /// </summary>
    private class DashboardStoredData
    {
        public Guid DashboardId { get; set; }
        public string DashboardName { get; set; }
        public string HtmlContent { get; set; }
        public string PreviewUrl { get; set; }
        public string DataEndpoint { get; set; }
        public List<DashboardComponentDto> Components { get; set; }
        public DateTime GeneratedAt { get; set; }
        public string UserPrompt { get; set; }
        public Guid PromptId { get; set; } // ? Added for reference
    }
}
