using System;
using System.Threading.Tasks;
using Abp.Application.Services;
using Abp.Application.Services.Dto;
using vectorapp.Configuration.Dtos;
using vectorapp.Dto;

using System.Collections.Generic;

namespace vectorapp.Configuration;

public interface IDatasetsAppService : IApplicationService
{
    Task<PagedResultDto<GetDatasetForViewDto>> GetAll(GetAllDatasetsInput input);

    Task<GetDatasetForViewDto> GetDatasetForView(EntityDto<Guid> input);

    Task<GetDatasetForEditOutput> GetDatasetForEdit(EntityDto<Guid> input);

    Task<List<string>> GetDatasetExcelColumnsToExcel();

    Task CreateOrEdit(CreateOrEditDatasetDto input);

    Task Delete(EntityDto<Guid> input);

    Task<FileDto> GetDatasetsToExcel(GetAllDatasetsForExcelInput input);

    /// <summary>
    /// Executes the appropriate agent for the dataset.
    /// Unified endpoint that supports both text-only and text+images queries.
    /// Routes to SqlQuery, Dashboard, or other agents based on Dataset.AgentType.
    /// For WebChat agents, accepts an optional chatSessionId for conversation continuity.
    /// Images parameter is optional and can be null for text-only queries.
    /// </summary>
    Task<AgentResponseDto> ExecuteAgentAsync(ExecuteAgentWithImagesInput input);

    /// <summary>
    /// Executes a prompt's stored SQL and sends results + user prompt to Claude for analysis.
    /// The prompt must already have a SQL command stored (from a previous execution).
    /// </summary>
    Task<AgentResponseDto> ExecuteWithDataContext(Guid promptId, string userPrompt);

    /// <summary>
    /// Adds a role to a dataset, granting that role access to the dataset.
    /// </summary>
    Task AddRoleToDataset(AddRoleToDatasetInput input);

    /// <summary>
    /// Removes a role from a dataset, revoking that role's access.
    /// </summary>
    Task RemoveRoleFromDataset(RemoveRoleFromDatasetInput input);

    /// <summary>
    /// Gets all roles assigned to a specific dataset.
    /// </summary>
    Task<List<DatasetRoleDto>> GetDatasetRoles(GetDatasetRolesInput input);

    /// <summary>
    /// Gets all available roles for assignment to datasets.
    /// </summary>
    Task<List<DatasetRoleDto>> GetAvailableRolesForDataset(Guid datasetId);

    /// <summary>
    /// Generates a report from CSV data using the Report Agent.
    /// Enqueues a background job to:
    /// 1. Merge context array into system prompt using Handlebars
    /// 2. Call AI to generate HTML report from CSV data
    /// 3. Convert HTML to PDF
    /// 4. Email PDF to recipients
    /// </summary>
    Task<GenerateReportOutput> GenerateReportAsync(Guid datasetId, GenerateReportInput input);

    /// <summary>
    /// Generates a report with uploaded CSV file (internal method).
    /// Called after file upload is processed by the API endpoint.
    /// Supports passing custom email recipients (TO, CC, BCC) and MailChimp integration.
    /// </summary>
    Task<GenerateReportOutput> GenerateReportWithFileAsync(
        Guid datasetId,
        byte[] csvFileContent,
        string csvFileName,
        Dictionary<string, string> contextArray,
        List<string> toEmails = null,
        List<string> ccEmails = null,
        List<string> bccEmails = null,
        bool addToMailchimp = false);
}
