using Microsoft.Extensions.DependencyInjection;
using ShipManagement.Core.Abstractions;
using ShipManagement.Infrastructure.Data;
using ShipManagement.Infrastructure.Repositories;

namespace ShipManagement.Infrastructure;

public static class DependencyInjection
{
    /// <param name="connectionString">Resolved lazily so tests and hosts can replace configuration.</param>
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services, Func<IServiceProvider, string> connectionString)
    {
        services.AddSingleton(provider => new SqlConnectionFactory(connectionString(provider)));
        services.AddSingleton<StoredProcedureExecutor>();
        services.AddScoped<IRoleRepository, RoleRepository>();
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IShipRepository, ShipRepository>();
        services.AddScoped<IUserShipRepository, UserShipRepository>();
        services.AddScoped<ICrewRepository, CrewRepository>();
        services.AddScoped<IBudgetRepository, BudgetRepository>();
        services.AddScoped<IAccountTransactionRepository, AccountTransactionRepository>();
        services.AddScoped<IFinancialReportRepository, FinancialReportRepository>();
        return services;
    }
}
