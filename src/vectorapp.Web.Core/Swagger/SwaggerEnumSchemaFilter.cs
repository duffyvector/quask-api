using System;
using System.Linq;
using Microsoft.OpenApi.Any;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace vectorapp.Web.Swagger;

public class SwaggerEnumSchemaFilter : ISchemaFilter
{
    public void Apply(OpenApiSchema schema, SchemaFilterContext context)
    {
        try
        {
            if (schema == null || context == null)
                return;

            var type = Nullable.GetUnderlyingType(context.Type) ?? context.Type;

            if (!type.IsEnum || schema.Extensions.ContainsKey("x-enumNames"))
            {
                return;
            }

            var enumNames = new OpenApiArray();
            enumNames.AddRange(Enum.GetNames(type).Select(_ => new OpenApiString(_)));

            if (!schema.Extensions.ContainsKey("x-enumNames"))
            {
                schema.Extensions.Add("x-enumNames", enumNames);
            }
        }
        catch (Exception ex)
        {
            // Log but don't fail Swagger generation
            System.Diagnostics.Debug.WriteLine($"Error in SwaggerEnumSchemaFilter: {ex.Message}");
        }
    }
}


