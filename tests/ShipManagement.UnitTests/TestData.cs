using ShipManagement.Core.Models;
using ShipManagement.Core.Responses;

namespace ShipManagement.UnitTests;

internal static class TestData
{
    public static UserResponse User(int userId = 1) => new()
    {
        UserId = userId,
        FullName = "Jane",
        RoleId = 5,
        RoleName = "Accountant",
        CreatedAtUtc = new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc),
    };

    public static ShipResponse Ship(string code = "SHIP01") => new()
    {
        ShipCode = code,
        ShipName = "Flying Dutchman",
        FiscalYearCode = "0112",
        Status = ShipStatus.Active,
    };

    public static CrewListItemResponse CrewMember() => new()
    {
        RankName = "Master",
        CrewMemberId = "CREW001",
        FirstName = "Soka",
        LastName = "Philip",
        Age = 45,
        Nationality = "Greek",
        SignOnDate = new DateOnly(2025, 4, 5),
        SignOnDateText = "05 Apr 2025",
        Status = "Onboard",
    };

    public static FinancialReportResponse Report() => new()
    {
        ShipCode = "SHIP01",
        ShipName = "Flying Dutchman",
        FiscalYearCode = "0112",
        Period = "2025-07",
        YtdFrom = "2025-01",
        Totals = new FinancialReportFigures
        {
            PeriodActual = 1200m,
            PeriodBudget = 1100m,
            PeriodVariance = 100m,
            PeriodVariancePercent = 9.090909m,
            YtdActual = 10.50m,
            YtdBudget = null,
            YtdVariance = 10.50m,
            YtdVariancePercent = null,
        },
        Lines =
        [
            new FinancialReportLine
            {
                AccountDescription = "AWARDS",
                AccountNumber = "7120000",
                AccountType = "Child",
                ParentAccountNumber = "7100000",
                AccountLevel = 3,
                PeriodActual = null,
                PeriodBudget = 0m,
                PeriodVariance = 0m,
                PeriodVariancePercent = null,
                YtdActual = 10.50m,
                YtdBudget = null,
                YtdVariance = 10.50m,
                YtdVariancePercent = null,
            },
        ],
    };

    public static BudgetResponse Budget(decimal value) => new()
    {
        ShipCode = "SHIP01",
        AccountNumber = "7120000",
        Period = "2025-07",
        Value = value,
    };

    public static AccountTransactionResponse Transaction(
        long transactionId = 42, decimal value = 2500m, string? reference = null, string? description = null) => new()
    {
        TransactionId = transactionId,
        ShipCode = "SHIP01",
        AccountNumber = "7120000",
        Period = "2025-07",
        Value = value,
        Reference = reference,
        Description = description,
    };

    public static PagedResult<T> Page<T>(params T[] items) =>
        new() { Items = items, PageNumber = 1, PageSize = 20, TotalCount = items.Length };
}
