using System;
using System.Threading.Tasks;
using Abp.Application.Services;
using vectorapp.Configuration.Dtos;

namespace vectorapp.Configuration;

public interface ICustomDashboardAppService : IApplicationService
{
    Task SaveCustomDashboardContent(SaveCustomDashboardContentInput input);

    /// <summary>
    /// Executes SQL for the dataset linked to the prompt, then runs the dashboard agent with that data in context.
    /// </summary>
    Task<AgentResponseDto> ExecuteCustomDashboard(ExecuteCustomDashboardInput input);

    /// <summary>
    /// Retrieves a previously generated dashboard by its prompt ID.
    /// Used by the Angular frontend to display the dashboard.
    /// </summary>
    Task<GetDashboardByPromptIdOutput> GetDashboardByPromptId(Guid promptId);
}

