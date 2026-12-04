using System.Data;
using Dapper;
using ShipManagement.Core.Responses;
using ShipManagement.IntegrationTests.Support;

namespace ShipManagement.IntegrationTests.Finance;

/// <summary>Reading, listing and deleting budgets. Setting them is covered with the constraints.</summary>
public class BudgetTests(DatabaseFixture database)
{
    private const int NotFound = 50404;
    private const string Awards = "7120000";
    private const string Scholarships = "7135000";

    // The case that needed DELETE: a budget entered for the wrong month. Setting it to 0
    // would report "budgeted 0"; deleting it reports no budget at all.
    [Fact]
    public async Task Deleting_a_budget_makes_it_missing_in_the_report_not_zero()
    {
        var ship = await database.AddShipAsync();
        await database.SetBudgetAsync(ship, Awards, "2025-08", 5000);
        await database.AddActualAsync(ship, Awards, "2025-08", 300);

        await DeleteAsync(ship, Awards, "2025-08-01");

        var line = await LineAsync(ship, Awards, "2025-08-01");
        Assert.Null(line.PeriodBudget);
        Assert.Null(line.YtdBudget);
        Assert.Equal(300m, line.PeriodVariance);
        Assert.Equal(
            [5000m],
            await database.QueryAsync<decimal>(
                "SELECT BudgetValue FROM dbo.BudgetsHistory WHERE ShipCode = @ship AND AccountNumber = @Awards;",
                new { ship, Awards }));
    }

    [Fact]
    public async Task A_deleted_budget_is_not_found_and_can_be_set_again()
    {
        var ship = await database.AddShipAsync();
        await database.SetBudgetAsync(ship, Awards, "2025-07", 100);

        await DeleteAsync(ship, Awards, "2025-07-01");

        Assert.Equal(NotFound, await ErrorAsync("EXEC api.Budget_Get @ship, @Awards, '2025-07-01';", ship));
        Assert.Equal(NotFound, await ErrorAsync("EXEC api.Budget_Delete @ship, @Awards, '2025-07-01';", ship));
        Assert.True(await database.SetBudgetAsync(ship, Awards, "2025-07", 200));
        Assert.Equal(200m, (await GetAsync(ship, Awards, "2025-07-01")).BudgetValue);
    }

    // The report leaves out accounts whose values are all zero, so this is the only way to see one.
    [Fact]
    public async Task A_zero_budget_can_be_read_back()
    {
        var ship = await database.AddShipAsync();
        await database.SetBudgetAsync(ship, Awards, "2025-07", 0);

        var budget = await GetAsync(ship.ToLowerInvariant(), Awards, "2025-07-01");

        Assert.Equal((ship, Awards, new DateTime(2025, 7, 1), 0m),
            (budget.ShipCode, budget.AccountNumber, budget.AccountPeriod, budget.BudgetValue));
    }

    [Fact]
    public async Task Budgets_of_an_inactive_ship_can_be_listed()
    {
        var ship = await database.AddShipAsync(status: "Inactive");
        await database.SetBudgetAsync(ship, Awards, "2025-07", 750);

        var budget = Assert.Single(await ListAsync(ship));

        Assert.Equal(750m, budget.BudgetValue);
    }

    [Fact]
    public async Task The_list_is_filtered_by_period_and_account_and_paged()
    {
        var ship = await database.AddShipAsync();
        var other = await database.AddShipAsync();
        await database.SetBudgetAsync(ship, Scholarships, "2025-07", 1);
        await database.SetBudgetAsync(ship, Awards, "2025-07", 2);
        await database.SetBudgetAsync(ship, Awards, "2025-06", 3);
        await database.SetBudgetAsync(other, Awards, "2025-07", 4);

        // Ordered by period, then account. Another ship's budgets are never listed.
        Assert.Equal([3m, 2m, 1m], (await ListAsync(ship)).Select(budget => budget.BudgetValue));
        Assert.Equal([2m, 1m], (await ListAsync(ship, period: "2025-07-01")).Select(budget => budget.BudgetValue));
        Assert.Equal([3m, 2m], (await ListAsync(ship, account: Awards)).Select(budget => budget.BudgetValue));

        var (page, total) = await ListPageAsync(ship, pageNumber: 2, pageSize: 2);
        Assert.Equal([1m], page.Select(budget => budget.BudgetValue));
        Assert.Equal(3, total);
    }

    [Fact]
    public async Task Deleting_one_budget_leaves_the_others_unchanged()
    {
        var ship = await database.AddShipAsync();
        await database.SetBudgetAsync(ship, Awards, "2025-06", 10);
        await database.SetBudgetAsync(ship, Awards, "2025-07", 20);
        await database.SetBudgetAsync(ship, Scholarships, "2025-07", 30);

        await DeleteAsync(ship, Awards, "2025-07-01");

        Assert.Equal([10m, 30m], (await ListAsync(ship)).Select(budget => budget.BudgetValue));
    }

    private Task DeleteAsync(string ship, string account, string period) =>
        database.ExecuteAsync("EXEC api.Budget_Delete @ship, @account, @period;", new { ship, account, period });

    private async Task<Row> GetAsync(string ship, string account, string period) =>
        Assert.Single(await database.QueryAsync<Row>(
            "EXEC api.Budget_Get @ship, @account, @period;", new { ship, account, period }));

    private Task<int> ErrorAsync(string sql, string ship) =>
        database.ErrorNumberAsync(sql, new { ship, Awards });

    private async Task<IReadOnlyList<Row>> ListAsync(string ship, string? period = null, string? account = null) =>
        (await ListPageAsync(ship, period, account)).Rows;

    private async Task<(IReadOnlyList<Row> Rows, int Total)> ListPageAsync(
        string ship, string? period = null, string? account = null, int pageNumber = 1, int pageSize = 100)
    {
        var parameters = new DynamicParameters(new
        {
            ShipCode = ship, AccountPeriod = period, AccountNumber = account, PageNumber = pageNumber, PageSize = pageSize,
        });
        parameters.Add("TotalCount", dbType: DbType.Int32, direction: ParameterDirection.Output);

        await using var connection = await database.OpenAsync();
        var rows = (await connection.QueryAsync<Row>(
            "api.Budget_List", parameters, commandType: CommandType.StoredProcedure)).AsList();
        return (rows, parameters.Get<int>("TotalCount"));
    }

    private async Task<FinancialReportLine> LineAsync(string ship, string account, string period)
    {
        await using var connection = await database.OpenAsync();
        await using var results = await connection.QueryMultipleAsync(
            "api.FinancialReport_GetDetail",
            new { ShipCode = ship, AccountPeriod = period },
            commandType: CommandType.StoredProcedure);

        await results.ReadSingleAsync();
        return (await results.ReadAsync<FinancialReportLine>()).Single(line => line.AccountNumber == account);
    }

    private sealed class Row
    {
        public required string ShipCode { get; init; }

        public required string AccountNumber { get; init; }

        public required DateTime AccountPeriod { get; init; }

        public required decimal BudgetValue { get; init; }
    }
}
