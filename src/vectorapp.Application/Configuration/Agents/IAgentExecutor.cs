using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using vectorapp.Configuration.Dtos;

namespace vectorapp.Configuration.Agents;

/// <summary>
/// Interface for executing different types of AI agents
/// </summary>
public interface IAgentExecutor
{
    /// <summary>
    /// Determines if this executor can handle the given agent type
    /// </summary>
    bool CanExecute(string agentType);

    /// <summary>
    /// Executes the agent with the given prompt and optional session context and images.
    /// For WebChat agents, chatSessionId allows providing a ChatSession to maintain conversation state.
    /// Images can be passed for vision-capable agents.
    /// Other agents ignore the chatSessionId and images parameters.
    /// </summary>
    Task<AgentResponseDto> ExecuteAsync(Dataset dataset, string userPrompt, Guid? chatSessionId = null, List<ImageInputDto> images = null);
}
