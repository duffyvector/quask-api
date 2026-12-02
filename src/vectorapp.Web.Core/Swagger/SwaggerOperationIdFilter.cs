using System.Globalization;
using System.Linq;
using System.Text;
using Microsoft.AspNetCore.Mvc.ApiExplorer;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace vectorapp.Web.Swagger;

public class SwaggerOperationIdFilter : IOperationFilter
{
    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        if (operation == null || context?.ApiDescription == null)
        {
            return;
        }

        operation.OperationId = FriendlyId(context.ApiDescription);
    }

    private static string FriendlyId(ApiDescription apiDescription)
    {
        if (apiDescription == null || string.IsNullOrEmpty(apiDescription.RelativePath))
        {
            return "Unknown";
        }

        var parts = (RelativePathSansQueryString(apiDescription) + "/" + apiDescription.HttpMethod?.ToLower())
            .Split('/');

        var builder = new StringBuilder();
        foreach (var part in parts)
        {
            var trimmed = part.Trim('{', '}');
            builder.AppendFormat("{0}{1}",
                (part.StartsWith("{") ? "By" : string.Empty),
                CultureInfo.InvariantCulture.TextInfo.ToTitleCase(trimmed)
            );
        }

        return builder.ToString();
    }

    private static string RelativePathSansQueryString(ApiDescription apiDescription)
    {
        if (apiDescription?.RelativePath == null)
        {
            return string.Empty;
        }

        return apiDescription.RelativePath.Split('?').First();
    }
}

