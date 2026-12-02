using System;
using Abp.Collections.Extensions;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace vectorapp.Web.Swagger;

public class SwaggerOperationFilter : IOperationFilter
{
    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        try
        {
            if (operation?.Parameters == null || context?.ApiDescription?.ParameterDescriptions == null)
            {
                return;
            }

            for (var i = 0; i < operation.Parameters.Count; ++i)
            {
                try
                {
                    // Check if the parameter description exists at this index
                    if (i >= context.ApiDescription.ParameterDescriptions.Count)
                    {
                        break;
                    }

                    var parameter = operation.Parameters[i];
                    var parameterDescription = context.ApiDescription.ParameterDescriptions[i];

                    if (parameterDescription?.ParameterDescriptor == null)
                    {
                        continue;
                    }

                    var enumType = parameterDescription.ParameterDescriptor.ParameterType;
                    if (!enumType.IsEnum)
                    {
                        continue;
                    }

                    var schema = context.SchemaRepository.Schemas.GetOrAdd($"{enumType.Name}", () =>
                        context.SchemaGenerator.GenerateSchema(enumType, context.SchemaRepository)
                    );

                    if (schema != null && parameter != null)
                    {
                        parameter.Schema = schema;
                    }
                }
                catch (Exception ex)
                {
                    // Log but don't fail the entire operation - continue with next parameter
                    System.Diagnostics.Debug.WriteLine($"Error processing Swagger parameter {i}: {ex.Message}");
                    continue;
                }
            }
        }
        catch (Exception ex)
        {
            // Catch all to prevent Swagger generation from failing
            System.Diagnostics.Debug.WriteLine($"Error in SwaggerOperationFilter: {ex.Message}");
        }
    }
}

