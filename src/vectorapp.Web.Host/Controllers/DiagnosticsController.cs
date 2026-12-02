using System;
using System.Threading.Tasks;
using Abp.AspNetCore.Mvc.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using vectorapp.Configuration;
using vectorapp.Configuration.Agents;
using vectorapp.Web.Controllers;

namespace vectorapp.Web.Controllers;

/// <summary>
/// Diagnostic controller for testing Azure Foundry FLUX.2 Pro endpoint
/// Use this to debug 404 errors and other connectivity issues
/// Access: /api/diagnostics/test-flux-endpoint
/// </summary>
[AbpMvcAuthorize]
[ApiController]
[Route("api/diagnostics")]
public class DiagnosticsController : vectorappControllerBase
{
    private readonly IConfigurationRoot _configuration;

    public DiagnosticsController(IAppConfigurationAccessor appConfigurationAccessor)
    {
        _configuration = appConfigurationAccessor.Configuration;
    }

    /// <summary>
    /// Test Azure Foundry FLUX.2 Pro endpoint connectivity
    /// GET /api/diagnostics/test-flux-endpoint
    /// </summary>
    [HttpGet("test-flux-endpoint")]
    public async Task<IActionResult> TestFluxEndpoint()
    {
        try
        {
            var endpoint = _configuration["AzureFoundry:Flux2Pro:Endpoint"];
            var apiKey = _configuration["AzureFoundry:Flux2Pro:ApiKey"];

            if (string.IsNullOrWhiteSpace(endpoint) || string.IsNullOrWhiteSpace(apiKey))
            {
                return BadRequest(new
                {
                    success = false,
                    error = "Azure Foundry configuration is missing",
                    details = new
                    {
                        endpointConfigured = !string.IsNullOrWhiteSpace(endpoint),
                        apiKeyConfigured = !string.IsNullOrWhiteSpace(apiKey)
                    }
                });
            }

            // Run diagnostic
            var result = await AzureFoundryDiagnostics.TestEndpointAsync(endpoint, apiKey);

            return Ok(new
            {
                success = result.Success,
                endpoint = result.Endpoint,
                timestamp = result.Timestamp,
                tests = new
                {
                    test1_MinimalRequest = new
                    {
                        endpoint = result.Test1_MinimalRequest?.Endpoint,
                        statusCode = result.Test1_MinimalRequest?.StatusCode,
                        status = result.Test1_MinimalRequest?.StatusCodeName,
                        success = result.Test1_MinimalRequest?.Success,
                        responseLength = result.Test1_MinimalRequest?.ResponseContent?.Length ?? 0,
                        error = result.Test1_MinimalRequest?.ErrorMessage,
                        responseSample = result.Test1_MinimalRequest?.ResponseContent?.Substring(0, Math.Min(200, result.Test1_MinimalRequest?.ResponseContent?.Length ?? 0))
                    },
                    test2_AltEndpoint = new
                    {
                        endpoint = result.Test2_AltEndpoint1?.Endpoint,
                        statusCode = result.Test2_AltEndpoint1?.StatusCode,
                        status = result.Test2_AltEndpoint1?.StatusCodeName,
                        success = result.Test2_AltEndpoint1?.Success,
                        error = result.Test2_AltEndpoint1?.ErrorMessage
                    },
                    test3_InferEndpoint = new
                    {
                        endpoint = result.Test3_InferEndpoint?.Endpoint,
                        statusCode = result.Test3_InferEndpoint?.StatusCode,
                        status = result.Test3_InferEndpoint?.StatusCodeName,
                        success = result.Test3_InferEndpoint?.Success,
                        error = result.Test3_InferEndpoint?.ErrorMessage
                    },
                    test4_CompletionsEndpoint = new
                    {
                        endpoint = result.Test4_CompletionsEndpoint?.Endpoint,
                        statusCode = result.Test4_CompletionsEndpoint?.StatusCode,
                        status = result.Test4_CompletionsEndpoint?.StatusCodeName,
                        success = result.Test4_CompletionsEndpoint?.Success,
                        error = result.Test4_CompletionsEndpoint?.ErrorMessage
                    },
                    test5_HeadRequest = new
                    {
                        statusCode = result.Test5_HeadRequest?.StatusCode,
                        status = result.Test5_HeadRequest?.StatusCodeName,
                        success = result.Test5_HeadRequest?.Success,
                        error = result.Test5_HeadRequest?.ErrorMessage
                    }
                },
                errorDetails = result.ErrorMessage
            });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new
            {
                success = false,
                error = "Diagnostic test failed",
                message = ex.Message,
                stackTrace = ex.StackTrace
            });
        }
    }

    /// <summary>
    /// Get current Azure Foundry configuration (without secrets)
    /// GET /api/diagnostics/flux-config
    /// </summary>
    [HttpGet("flux-config")]
    public IActionResult GetFluxConfig()
    {
        try
        {
            var endpoint = _configuration["AzureFoundry:Flux2Pro:Endpoint"];
            var apiKey = _configuration["AzureFoundry:Flux2Pro:ApiKey"];

            return Ok(new
            {
                endpointConfigured = !string.IsNullOrWhiteSpace(endpoint),
                endpoint = endpoint,
                apiKeyConfigured = !string.IsNullOrWhiteSpace(apiKey),
                apiKeyLength = apiKey?.Length ?? 0,
                apiKeyPreview = $"{apiKey?.Substring(0, Math.Min(20, apiKey?.Length ?? 0))}...",
                environment = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") ?? "Production"
            });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new
            {
                success = false,
                error = ex.Message
            });
        }
    }
}
