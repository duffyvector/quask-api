using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Abp.Dependency;
using Abp.Domain.Repositories;
using Abp.UI;
using Microsoft.AspNetCore.Mvc;
using vectorapp.Configuration.Dtos;

namespace vectorapp.Configuration.Agents;

/// <summary>
/// Orchestrates execution of different AI agent types.
/// Routes requests to the appropriate agent executor based on the dataset's AgentType.
/// This is an internal service used by DatasetsAppService - it is NOT exposed as an API service.
/// </summary>
public interface IAgentOrchestrator
{
    /// <summary>
    /// Executes an agent with optional session context and images.
    /// For WebChat agents, chatSessionId allows maintaining conversation state.
    /// Images are passed through for vision-capable agents.
    /// Other agents ignore the chatSessionId and images parameters.
    /// </summary>
    Task<AgentResponseDto> ExecuteAgentAsync(Guid datasetId, string userPrompt, Guid? chatSessionId = null, List<ImageInputDto> images = null);
}

/// <summary>
/// Internal orchestrator - NOT an AppService, so it won't be exposed in Swagger.
/// The actual API endpoint is DatasetsAppService.ExecuteAgentAsync
/// </summary>
public class AgentOrchestrator : IAgentOrchestrator, ITransientDependency
{
    private readonly IRepository<Dataset, Guid> _datasetRepository;
    private readonly IEnumerable<IAgentExecutor> _agentExecutors;

    public AgentOrchestrator(
        IRepository<Dataset, Guid> datasetRepository,
        IEnumerable<IAgentExecutor> agentExecutors)
    {
        _datasetRepository = datasetRepository;
        _agentExecutors = agentExecutors;
    }

    public async Task<AgentResponseDto> ExecuteAgentAsync(Guid datasetId, string userPrompt, Guid? chatSessionId = null, List<ImageInputDto> images = null)
    {
        // Get the dataset/agent configuration
        var dataset = await _datasetRepository.FirstOrDefaultAsync(datasetId);
        if (dataset == null)
            throw new UserFriendlyException("Dataset/Agent not found.");

        // Find the appropriate executor
        var executor = _agentExecutors.FirstOrDefault(e => e.CanExecute(dataset.AgentType));
        if (executor == null)
        {
            throw new UserFriendlyException($"No executor found for agent type: {dataset.AgentType}");
        }

        // Execute the agent - pass chatSessionId and images to all executors, they'll ignore if not needed
        var result = await executor.ExecuteAsync(dataset, userPrompt, chatSessionId, images);

        return result;
    }
}
