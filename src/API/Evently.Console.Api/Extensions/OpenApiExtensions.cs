using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace Evently.Console.Api.Extensions;

internal static class OpenApiExtensions
{
    internal static void AddOpenApiDocumentation(this IServiceCollection services)
    {
        services.AddOpenApi(options =>
        {
            options.AddDocumentTransformer((document, _, _) =>
            {
                document.Info = new OpenApiInfo
                {
                    Title = "Evently Console API",
                    Version = "v1",
                    Description = "Staff-only API of the Evently Console. Never routed through the public gateway.",
                    Contact = new OpenApiContact
                    {
                        Name = "Evently Support",
                        Email = "support@evently.com",
                        Url = new Uri("https://evently.com/support")
                    },
                    TermsOfService = new Uri("https://evently.com/terms")
                };
                
                document.Components ??= new OpenApiComponents();
                
                document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
                document.Components.SecuritySchemes.Add("Bearer", new OpenApiSecurityScheme
                {
                    Type = SecuritySchemeType.Http,
                    Scheme = "bearer",
                    BearerFormat = "JWT",
                    Description = "JWT Authorization header using the Bearer scheme. Example: 'Bearer {token}'"
                });
                
                document.Security ??= [];
                document.Security.Add(new OpenApiSecurityRequirement
                {
                    [new OpenApiSecuritySchemeReference("Bearer", document)] = []
                });

                return Task.CompletedTask;
            });

            // Every endpoint has a nested type called "Request": name its schema after the endpoint, so that they stay apart.
            options.CreateSchemaReferenceId = typeInfo => typeInfo.Type is { Name: "Request", DeclaringType: { } endpoint }
                ? $"{endpoint.Name.Replace("Endpoint", "", StringComparison.OrdinalIgnoreCase)}Request"
                : OpenApiOptions.CreateDefaultSchemaReferenceId(typeInfo);
        });
    }
}
