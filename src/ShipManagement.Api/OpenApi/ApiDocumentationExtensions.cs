using Microsoft.OpenApi;
using ShipManagement.Api.Authentication;
using ShipManagement.Api.Controllers;
using ShipManagement.Core.Responses;

namespace ShipManagement.Api.OpenApi;

public static class ApiDocumentationExtensions
{
    /// <summary>Serves the documentation outside Development too, as the tests and Docker do.</summary>
    private const string EnabledSetting = "Swagger:Enabled";

    private const string DocumentName = ApiRoutes.Version;
    private const string Title = "Ship Management API";

    // UseSwagger's default route, swagger/{documentName}/swagger.json.
    private const string DocumentPath = "/swagger/" + DocumentName + "/swagger.json";

    private const string XmlDocumentationExtension = ".xml";

    public static IServiceCollection AddApiDocumentation(this IServiceCollection services)
    {
        services.AddSwaggerGen(options =>
        {
            options.SwaggerDoc(DocumentName, new OpenApiInfo
            {
                Title = Title,
                Version = ApiRoutes.Version,
                Description = "Users, ships, crew lists and financial reports.",
            });

            options.AddSecurityDefinition(ApiKeyDefaults.Scheme, new OpenApiSecurityScheme
            {
                Type = SecuritySchemeType.ApiKey,
                In = ParameterLocation.Header,
                Name = ApiKeyDefaults.HeaderName,
                Description = "API key sent with every request.",
            });

            options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
            {
                [new OpenApiSecuritySchemeReference(ApiKeyDefaults.Scheme, document)] = [],
            });

            // The API's comments describe the endpoints; Core's describe the requests and responses.
            foreach (var assembly in new[] { typeof(ApiControllerBase).Assembly, typeof(BudgetResponse).Assembly })
            {
                var documentation = Path.Combine(
                    AppContext.BaseDirectory, assembly.GetName().Name + XmlDocumentationExtension);

                if (File.Exists(documentation))
                {
                    options.IncludeXmlComments(documentation);
                }
            }
        });

        return services;
    }

    /// <summary>Serves the document and Swagger UI in Development, or when Swagger:Enabled is true.</summary>
    public static WebApplication UseApiDocumentation(this WebApplication app)
    {
        if (app.Environment.IsDevelopment() || app.Configuration.GetValue<bool>(EnabledSetting))
        {
            app.UseSwagger();
            app.UseSwaggerUI(options => options.SwaggerEndpoint(DocumentPath, $"{Title} {DocumentName}"));
        }

        return app;
    }
}
