using System;
using System.Data;
using System.Text.Json.Nodes;
using System.Text.Json;
using Abp.AspNetCore.Mvc.Authorization;
using Abp.Authorization;
using Castle.Core.Logging;
using Microsoft.AspNetCore.Mvc;
using vectorapp.Configuration.SemanticJson.Abstractions;
using vectorapp.Configuration.SemanticJson.Api;
using vectorapp.Configuration.SemanticJson.Definitions;
using vectorapp.Configuration.SemanticJson.Exceptions;
using vectorapp.Configuration.SemanticJson.Validation;
using vectorapp.Web.Controllers;

namespace vectorapp.Web.Host.Controllers;

/// <summary>
/// API endpoint for semantic JSON transformations.
/// Supports transforming data according to semantic JSON definitions.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public sealed class SemanticJsonController : vectorappControllerBase
{
    private readonly ISemanticJsonTransformer _transformer;

    public SemanticJsonController(ISemanticJsonTransformer transformer)
    {
        _transformer = transformer ?? throw new ArgumentNullException(nameof(transformer));
    }

    /// <summary>
    /// Transforms input tables according to a semantic JSON definition.
    /// </summary>
    /// <param name="request">Request containing definition and table data.</param>
    /// <returns>Transformed semantic JSON result.</returns>
    /// <response code="200">Transformation successful.</response>
    /// <response code="400">Definition or input validation failed.</response>
    /// <response code="500">Transformation execution error.</response>
    [HttpPost("transform")]
    public ActionResult<SemanticTransformResponse> Transform([FromBody] SemanticTransformRequest request)
    {
        try
        {
            if (request == null)
            {
                return BadRequest(new SemanticTransformResponse
                {
                    Success = false,
                    Error = "Request body is required."
                });
            }

            if (request.Definition == null)
            {
                return BadRequest(new SemanticTransformResponse
                {
                    Success = false,
                    Error = "Definition is required in request."
                });
            }

            if (request.Tables == null || request.Tables.Count == 0)
            {
                return BadRequest(new SemanticTransformResponse
                {
                    Success = false,
                    Error = "At least one table is required in request."
                });
            }

            Logger.Info("Semantic JSON transformation request received");
            Logger.Debug($"Definition: {request.Definition.ToJsonString()}");
            Logger.Debug($"Tables: {request.Tables.Count}");

            // Convert request tables to DataSet
            DataSet dataSet = SemanticTableConverter.ToDataSet(request.Tables);

            Logger.Debug($"DataSet created with {dataSet.Tables.Count} table(s)");

            // Perform transformation
            JsonNode result = _transformer.Transform(dataSet, request.Definition.ToJsonString());

            Logger.Info("Semantic JSON transformation completed successfully");

            return Ok(new SemanticTransformResponse
            {
                Success = true,
                Result = result
            });
        }
        catch (SemanticDefinitionException ex)
        {
            Logger.Warn($"Definition validation error: {ex.Message}", ex);
            return BadRequest(new SemanticTransformResponse
            {
                Success = false,
                Error = ex.Message,
                ErrorPath = ex.DefinitionPath
            });
        }
        catch (SemanticSourceException ex)
        {
            Logger.Warn($"Source data error: {ex.Message}", ex);
            return BadRequest(new SemanticTransformResponse
            {
                Success = false,
                Error = ex.Message,
                ErrorPath = ex.DefinitionPath
            });
        }
        catch (SemanticJsonException ex)
        {
            Logger.Error($"Semantic JSON transformation error: {ex.Message}", ex);
            return StatusCode(500, new SemanticTransformResponse
            {
                Success = false,
                Error = ex.Message,
                ErrorPath = ex.DefinitionPath
            });
        }
        catch (Exception ex)
        {
            Logger.Error($"Unexpected error during semantic JSON transformation: {ex.Message}", ex);
            return StatusCode(500, new SemanticTransformResponse
            {
                Success = false,
                Error = "An unexpected error occurred during transformation.",
                ErrorPath = null
            });
        }
    }

    /// <summary>
    /// Validates a semantic JSON definition without performing transformation.
    /// Useful for testing definitions before use.
    /// </summary>
    /// <param name="request">Request containing definition and table data.</param>
    /// <returns>Validation result.</returns>
    /// <response code="200">Validation completed (check response.Success).</response>
    /// <response code="400">Request validation failed.</response>
    [HttpPost("validate")]
    public ActionResult<SemanticTransformResponse> Validate([FromBody] SemanticTransformRequest request)
    {
        try
        {
            if (request == null)
            {
                return BadRequest(new SemanticTransformResponse
                {
                    Success = false,
                    Error = "Request body is required."
                });
            }

            if (request.Definition == null)
            {
                return BadRequest(new SemanticTransformResponse
                {
                    Success = false,
                    Error = "Definition is required in request."
                });
            }

            if (request.Tables == null || request.Tables.Count == 0)
            {
                return BadRequest(new SemanticTransformResponse
                {
                    Success = false,
                    Error = "At least one table is required in request."
                });
            }

            Logger.Info("Semantic JSON definition validation request received");

            // Convert request tables to DataSet
            DataSet dataSet = SemanticTableConverter.ToDataSet(request.Tables);

            // Validate definition
            var validator = new SemanticDefinitionValidator(dataSet);

            // Parse the definition first
            var definition = JsonSerializer.Deserialize<SemanticDefinition>(
                request.Definition.ToJsonString())
                ?? throw new SemanticDefinitionException("Definition JSON is empty or invalid.");

            validator.Validate(definition);

            Logger.Info("Semantic JSON definition validation completed successfully");

            return Ok(new SemanticTransformResponse
            {
                Success = true,
                Error = null
            });
        }
        catch (SemanticDefinitionException ex)
        {
            Logger.Warn($"Definition validation failed: {ex.Message}", ex);
            return Ok(new SemanticTransformResponse
            {
                Success = false,
                Error = ex.Message,
                ErrorPath = ex.DefinitionPath
            });
        }
        catch (SemanticSourceException ex)
        {
            Logger.Warn($"Source data validation error: {ex.Message}", ex);
            return Ok(new SemanticTransformResponse
            {
                Success = false,
                Error = ex.Message,
                ErrorPath = ex.DefinitionPath
            });
        }
        catch (Exception ex)
        {
            Logger.Error($"Unexpected error during validation: {ex.Message}", ex);
            return StatusCode(500, new SemanticTransformResponse
            {
                Success = false,
                Error = "An unexpected error occurred during validation."
            });
        }
    }

    /// <summary>
    /// Health check endpoint for semantic JSON service.
    /// </summary>
    /// <returns>Service status.</returns>
    [HttpGet("health")]
    public ActionResult<object> Health()
    {
        return Ok(new
        {
            status = "healthy",
            service = "Semantic JSON Transformation Engine",
            version = "1.0"
        });
    }
}
