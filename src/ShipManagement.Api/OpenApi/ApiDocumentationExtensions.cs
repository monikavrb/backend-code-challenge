using Microsoft.OpenApi;
using ShipManagement.Api.Authentication;

namespace ShipManagement.Api.OpenApi;

public static class ApiDocumentationExtensions
{
    public static IServiceCollection AddApiDocumentation(this IServiceCollection services)
    {
        services.AddSwaggerGen(options =>
        {
            options.SwaggerDoc("v1", new OpenApiInfo
            {
                Title = "Ship Management API",
                Version = "v1",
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
            foreach (var assembly in new[] { "ShipManagement.Api", "ShipManagement.Core" })
            {
                var documentation = Path.Combine(AppContext.BaseDirectory, assembly + ".xml");

                if (File.Exists(documentation))
                {
                    options.IncludeXmlComments(documentation);
                }
            }
        });

        return services;
    }
}
