using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using NSubstitute;
using ShipManagement.Core.Abstractions;

namespace ShipManagement.UnitTests.Api;

/// <summary>Hosts the real API pipeline with substituted repositories, so no database is needed.</summary>
public sealed class ApiFactory : WebApplicationFactory<Program>
{
    public const string ApiKey = "unit-test-api-key-value";

    public IRoleRepository Roles { get; } = Substitute.For<IRoleRepository>();

    public IUserRepository Users { get; } = Substitute.For<IUserRepository>();

    public IUserShipRepository UserShips { get; } = Substitute.For<IUserShipRepository>();

    public IShipRepository Ships { get; } = Substitute.For<IShipRepository>();

    public ICrewRepository Crew { get; } = Substitute.For<ICrewRepository>();

    public IFinancialReportRepository Reports { get; } = Substitute.For<IFinancialReportRepository>();

    public IBudgetRepository Budgets { get; } = Substitute.For<IBudgetRepository>();

    public IAccountTransactionRepository Transactions { get; } = Substitute.For<IAccountTransactionRepository>();

    public HttpClient CreateAuthorisedClient()
    {
        var client = CreateClient();
        client.DefaultRequestHeaders.Add("X-Api-Key", ApiKey);
        return client;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("Authentication:ApiKey", ApiKey);
        builder.UseSetting("Swagger:Enabled", "true");
        builder.ConfigureLogging(logging => logging.ClearProviders());
        builder.ConfigureTestServices(services =>
        {
            services.AddSingleton(Roles);
            services.AddSingleton(Users);
            services.AddSingleton(UserShips);
            services.AddSingleton(Ships);
            services.AddSingleton(Crew);
            services.AddSingleton(Reports);
            services.AddSingleton(Budgets);
            services.AddSingleton(Transactions);
        });
    }
}
