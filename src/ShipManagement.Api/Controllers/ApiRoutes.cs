namespace ShipManagement.Api.Controllers;

/// <summary>The controllers' base routes.</summary>
public static class ApiRoutes
{
    /// <summary>
    /// The ship code route parameter. Actions bind it by their parameter name, and
    /// <see cref="BudgetRoute"/> binds it by this name.
    /// </summary>
    public const string ShipCode = "shipCode";

    /// <summary>The API version, in every route and in the Swagger document name.</summary>
    public const string Version = "v1";

    public const string Root = "api/" + Version;

    public const string Roles = Root + "/roles";

    public const string Users = Root + "/users";

    public const string Ships = Root + "/ships";

    /// <summary>One ship, the parent of its crew, budgets, transactions and reports.</summary>
    public const string Ship = Ships + "/{" + ShipCode + "}";

    public const string Crew = Ship + "/crew";

    public const string Budgets = Ship + "/budgets";

    public const string AccountTransactions = Ship + "/account-transactions";

    public const string FinancialReports = Ship + "/financial-reports";
}
