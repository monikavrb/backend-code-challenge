using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authorization;
using ShipManagement.Api.Authentication;
using ShipManagement.Api.Caching;
using ShipManagement.Api.ErrorHandling;
using ShipManagement.Api.Health;
using ShipManagement.Api.OpenApi;
using ShipManagement.Core.Services;
using ShipManagement.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddControllers(options =>
        // Required values are marked explicitly. The implicit rule adds a misleading
        // "request field is required" error whenever a body cannot be parsed.
        options.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true)
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(
            new JsonStringEnumConverter(namingPolicy: null, allowIntegerValues: false));

        // Numbers must be JSON numbers. The web default also reads numbers written as text,
        // so {"value":"100"} would be accepted while {"value":" 100 "} was rejected.
        options.JsonSerializerOptions.NumberHandling = JsonNumberHandling.Strict;

        // Serializer messages mention internal type names, so clients get a generic message.
        options.AllowInputFormatterExceptionMessages = false;
    });

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ApiExceptionHandler>();

builder.Services.AddApiKeyAuthentication(builder.Configuration);
builder.Services.AddAuthorizationBuilder()
    .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

builder.Services.AddInfrastructure(provider =>
    provider.GetRequiredService<IConfiguration>().GetConnectionString("ShipManagement")
    ?? throw new InvalidOperationException("Connection string 'ShipManagement' is not configured."));

builder.Services.AddScoped<RoleService>();
builder.Services.AddScoped<UserService>();
builder.Services.AddScoped<ShipService>();
builder.Services.AddScoped<CrewService>();
builder.Services.AddScoped<BudgetService>();
builder.Services.AddScoped<AccountTransactionService>();
builder.Services.AddScoped<FinancialReportService>();

builder.Services.AddHealthChecks().AddCheck<DatabaseHealthCheck>("database");
builder.Services.AddApiDocumentation();

var app = builder.Build();

// First, so it also covers error, 401 and Swagger responses.
app.UseNoStoreByDefault();
app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment() || app.Configuration.GetValue<bool>("Swagger:Enabled"))
{
    app.UseSwagger();
    app.UseSwaggerUI(options => options.SwaggerEndpoint("/swagger/v1/swagger.json", "Ship Management API v1"));
}

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHealthChecks("/health").AllowAnonymous();

app.Run();

/// <summary>Exposed so the test projects can host the application.</summary>
public partial class Program;
