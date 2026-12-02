using System;
using System.Collections.Generic;
using System.Text.Json;
using Abp.Dependency;
using Castle.Core.Logging;
using vectorapp.Configuration.Dtos;

namespace vectorapp.Configuration.Agents;

/// <summary>
/// Manages parsing and access to WebChat agent configuration stored in Dataset.
/// Makes the executor metadata-driven instead of hard-coded.
/// </summary>
public interface IWebChatConfigurationManager : ITransientDependency
{
    /// <summary>
    /// Parses JSON configuration string into WebChatAgentConfiguration object
    /// </summary>
    WebChatAgentConfiguration ParseConfiguration(string agentConfigurationJson);

    /// <summary>
    /// Gets a specific configuration value from the Dataset
    /// </summary>
    T GetConfigurationValue<T>(Dataset dataset, string key, T defaultValue = default);

    /// <summary>
    /// Gets the Agent Identity section for prompt building
    /// </summary>
    string GetAgentIdentityContext(WebChatAgentConfiguration config);

    /// <summary>
    /// Gets query expansion mappings from configuration
    /// </summary>
    Dictionary<string, string> GetQueryExpansions(WebChatAgentConfiguration config);

    /// <summary>
    /// Gets appointment scheduling keywords from configuration
    /// </summary>
    List<string> GetAppointmentKeywords(WebChatAgentConfiguration config);
}

public class WebChatConfigurationManager : IWebChatConfigurationManager, ITransientDependency
{
    public ILogger Logger { get; set; } = NullLogger.Instance;

    /// <summary>
    /// Parses JSON configuration string into strongly-typed configuration object
    /// Returns defaults if parsing fails
    /// </summary>
    public WebChatAgentConfiguration ParseConfiguration(string agentConfigurationJson)
    {
        if (string.IsNullOrWhiteSpace(agentConfigurationJson))
        {
            return new WebChatAgentConfiguration();
        }

        try
        {
            var config = JsonSerializer.Deserialize<WebChatAgentConfiguration>(
                agentConfigurationJson,
                new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true,
                    AllowTrailingCommas = true
                }
            ) ?? new WebChatAgentConfiguration();

            return config;
        }
        catch (JsonException ex)
        {
            Logger.Warn($"Failed to parse agent configuration JSON: {ex.Message}. Using defaults.");
            return new WebChatAgentConfiguration();
        }
        catch (Exception ex)
        {
            Logger.Error($"Unexpected error parsing agent configuration: {ex.Message}", ex);
            return new WebChatAgentConfiguration();
        }
    }

    /// <summary>
    /// Gets a specific value from the Dataset's AgentConfiguration JSON
    /// </summary>
    public T GetConfigurationValue<T>(Dataset dataset, string key, T defaultValue = default)
    {
        if (dataset == null || string.IsNullOrWhiteSpace(dataset.AgentConfiguration))
            return defaultValue;

        try
        {
            using var doc = JsonDocument.Parse(dataset.AgentConfiguration);
            if (doc.RootElement.TryGetProperty(key, out var element))
            {
                var value = JsonSerializer.Deserialize<T>(element.GetRawText());
                return value != null ? value : defaultValue;
            }
        }
        catch (Exception ex)
        {
            Logger.Warn($"Error retrieving configuration value '{key}': {ex.Message}");
        }

        return defaultValue;
    }

    /// <summary>
    /// Builds the agent identity context section for the augmented prompt
    /// </summary>
    public string GetAgentIdentityContext(WebChatAgentConfiguration config)
    {
        if (!config.IncludeAgentIdentityContext || string.IsNullOrWhiteSpace(config.AgentIdentity))
            return string.Empty;

        var builder = new System.Text.StringBuilder();
        builder.AppendLine("=== AGENT IDENTITY ===");
        builder.AppendLine(config.AgentIdentity);
        builder.AppendLine("=== END AGENT IDENTITY ===");

        return builder.ToString();
    }

    /// <summary>
    /// Gets query expansion mappings from configuration
    /// Provides sensible defaults if not configured
    /// </summary>
    public Dictionary<string, string> GetQueryExpansions(WebChatAgentConfiguration config)
    {
        if (config?.QueryExpansions != null && config.QueryExpansions.Count > 0)
            return config.QueryExpansions;

        // Return empty dictionary if not configured - executor will handle gracefully
        return new Dictionary<string, string>();
    }

    /// <summary>
    /// Gets appointment scheduling keywords from configuration
    /// </summary>
    public List<string> GetAppointmentKeywords(WebChatAgentConfiguration config)
    {
        if (config?.AppointmentKeywords != null && config.AppointmentKeywords.Count > 0)
            return config.AppointmentKeywords;

        // Return empty list if not configured
        return new List<string>();
    }
}
