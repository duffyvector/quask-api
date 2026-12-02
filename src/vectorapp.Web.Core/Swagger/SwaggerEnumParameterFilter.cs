using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Abp.Collections.Extensions;
using Microsoft.OpenApi.Any;
using Microsoft.OpenApi.Interfaces;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace vectorapp.Web.Swagger;

public class SwaggerEnumParameterFilter : IParameterFilter
{
    public void Apply(OpenApiParameter parameter, ParameterFilterContext context)
    {
        try
        {
            if (context?.ApiParameterDescription == null)
            {
                return;
            }

            var type = Nullable.GetUnderlyingType(context.ApiParameterDescription.Type) ?? context.ApiParameterDescription.Type;
            if (type.IsEnum)
            {
                AddEnumParamSpec(parameter, type, context);
                parameter.Required = type == context.ApiParameterDescription.Type;
            }
            else if (type.IsArray || (type.IsGenericType && type.GetInterfaces().Contains(typeof(IEnumerable))))
            {
                var itemType = type.GetElementType() ?? type.GenericTypeArguments.FirstOrDefault();
                if (itemType != null)
                {
                    AddEnumSpec(itemType, context);
                }
            }
        }
        catch (Exception ex)
        {
            // Log but don't fail Swagger generation
            System.Diagnostics.Debug.WriteLine($"Error in SwaggerEnumParameterFilter: {ex.Message}");
        }
    }

    private static void AddEnumSpec(Type type, ParameterFilterContext context)
    {
        try
        {
            if (type == null || !type.IsEnum)
            {
                return;
            }

            var schema = context.SchemaRepository.Schemas.GetOrAdd($"{type.Name}", () =>
                context.SchemaGenerator.GenerateSchema(type, context.SchemaRepository)
            );

            if (schema?.Reference == null || !type.IsEnum)
            {
                return;
            }

            var enumNames = new OpenApiArray();
            enumNames.AddRange(Enum.GetNames(type).Select(_ => new OpenApiString(_)));

            if (schema.Extensions.ContainsKey("x-enumNames"))
            {
                var existingEnums = schema.Extensions["x-enumNames"] as OpenApiArray;
                if (existingEnums != null)
                {
                    foreach (var enumName in enumNames)
                    {
                        existingEnums.AddIfNotContains(enumName);
                    }

                    schema.Extensions["x-enumNames"] = existingEnums;
                }
            }
            else
            {
                schema.Extensions.Add("x-enumNames", enumNames);
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error in AddEnumSpec: {ex.Message}");
        }
    }

    private static void AddEnumParamSpec(OpenApiParameter parameter, Type type, ParameterFilterContext context)
    {
        try
        {
            if (parameter?.Schema == null || type == null)
            {
                return;
            }

            var schema = context.SchemaGenerator.GenerateSchema(type, context.SchemaRepository);
            if (schema?.Reference == null)
            {
                return;
            }

            parameter.Schema = schema;

            var enumNames = new OpenApiArray();
            enumNames.AddRange(Enum.GetNames(type).Select(_ => new OpenApiString(_)));

            if (!schema.Extensions.ContainsKey("x-enumNames"))
            {
                schema.Extensions.Add("x-enumNames", enumNames);
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error in AddEnumParamSpec: {ex.Message}");
        }
    }
}

