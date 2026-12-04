using System.Data;
using Dapper;
using ShipManagement.Core.Responses;
using ShipManagement.IntegrationTests.Support;

namespace ShipManagement.IntegrationTests.Finance;

public class FinancialReportTests(DatabaseFixture database)
{
    private const string Awards = "7120000";
    private const string Scholarships = "7135000";
    private const string TrainingGrants = "7140000";
    private const string Stipends = "7150000";
    private const string Group = "7100000";
    private const string Root = "7000000";

    [Fact]
    public async Task The_example_in_the_brief_is_reproduced()
    {
        var ship = await database.AddShipAsync("0112");

        // January to June totals, then July. As in the sample data, January's actuals are split
        // over several rows and its budget is revised from 0 to 1000.
        await PostAsync(ship, Scholarships, "2025-01", budgets: [0, 1000], actuals: [300, 0, 700]);
        await PostAsync(ship, Scholarships, "2025-02", budgets: [1200], actuals: [700]);
        await PostAsync(ship, Scholarships, "2025-06", budgets: [1900], actuals: [2400]);
        await PostAsync(ship, Scholarships, "2025-07", budgets: [2200], actuals: [2300]);
        await PostAsync(ship, Awards, "2025-03", budgets: [2200], actuals: [2200]);
        await PostAsync(ship, Awards, "2025-07", budgets: [1100], actuals: [1000]);

        // Outside the year-to-date range.
        await PostAsync(ship, Awards, "2024-12", budgets: [999], actuals: [999]);
        await PostAsync(ship, Awards, "2025-08", budgets: [999], actuals: [999]);

        var (totals, lines) = await DetailWithTotalsAsync(ship, "2025-07");

        Assert.Equal([Root, Group, Awards, Scholarships], lines.Select(line => line.AccountNumber));
        AssertLine(lines[0], 3300, 3300, 0, 9600, 9600, 0);
        AssertLine(lines[1], 3300, 3300, 0, 9600, 9600, 0);
        AssertLine(lines[2], 1000, 1100, -100, 3200, 3300, -100);
        AssertLine(lines[3], 2300, 2200, 100, 6400, 6300, 100);
        Assert.Equal("OPERATING EXPENSES", lines[0].AccountDescription);

        // Variance as a percentage of budget, not rounded: -100 / 1100 = -9.090909 %. SQL Server's
        // division stops at six decimal places and cuts off the rest: 100 / 2200 gives 4.545454.
        Assert.Equal(
            [(0m, 0m), (0m, 0m), (-9.090909m, -3.030303m), (4.545454m, 1.587301m)],
            lines.Select(line => (line.PeriodVariancePercent, line.YtdVariancePercent)));

        // One root, so the totals are its figures.
        Assert.Equal(
            (3300m, 3300m, 0m, 0m, 9600m, 9600m, 0m, 0m),
            (totals.TotalPeriodActual, totals.TotalPeriodBudget, totals.TotalPeriodVariance, totals.TotalPeriodVariancePercent,
             totals.TotalYtdActual, totals.TotalYtdBudget, totals.TotalYtdVariance, totals.TotalYtdVariancePercent));
    }

    [Fact]
    public async Task Totals_add_up_the_root_accounts_and_not_every_line()
    {
        await database.ExecuteAsync(
            """
            INSERT INTO dbo.ChartOfAccounts (AccountNumber, AccountDescription, AccountType, ParentAccountNumber)
            VALUES ('9500000', N'SECOND ROOT', 'Parent', NULL);
            INSERT INTO dbo.ChartOfAccounts (AccountNumber, AccountDescription, AccountType, ParentAccountNumber)
            VALUES ('9510000', N'SECOND ROOT CHILD', 'Child', '9500000');
            """);
        var ship = await database.AddShipAsync();
        await PostAsync(ship, Awards, "2025-07", budgets: [200], actuals: [100]);
        await PostAsync(ship, "9510000", "2025-07", actuals: [50]);

        var (detailTotals, detail) = await DetailWithTotalsAsync(ship, "2025-07");
        var (summaryTotals, summary) = await ReportWithTotalsAsync("api.FinancialReport_GetSummary", ship, "2025-07-01");

        // 7000000 > 7100000 > 7120000 and 9500000 > 9510000: adding up every line would give 400.
        Assert.Equal(400m, detail.Sum(line => line.PeriodActual ?? 0));
        Assert.Equal(
            (150m, 200m, -50m, -25.00m),
            (detailTotals.TotalPeriodActual, detailTotals.TotalPeriodBudget, detailTotals.TotalPeriodVariance,
             detailTotals.TotalPeriodVariancePercent));
        AssertTotalsAreTheRootLines(detailTotals, detail);
        AssertTotalsAreTheRootLines(summaryTotals, summary);
        Assert.Equivalent(detailTotals, summaryTotals);
    }

    [Fact]
    public async Task Variance_percent_is_null_without_a_budget_or_with_a_zero_budget()
    {
        var ship = await database.AddShipAsync();
        await PostAsync(ship, Awards, "2025-07", actuals: [50]);
        await PostAsync(ship, Scholarships, "2025-07", budgets: [0], actuals: [70]);
        await PostAsync(ship, TrainingGrants, "2025-07", budgets: [30]);

        var lines = (await DetailAsync(ship, "2025-07")).ToDictionary(line => line.AccountNumber);

        Assert.Null(lines[Awards].PeriodVariancePercent);
        Assert.Null(lines[Scholarships].PeriodVariancePercent);
        Assert.Equal(-100m, lines[TrainingGrants].PeriodVariancePercent);
        Assert.Equal(300m, lines[Group].PeriodVariancePercent); // (120 - 30) / 30
    }

    // One unit of actual and two of budget are posted every month, so YTD equals the month count.
    [Theory]
    [InlineData("0112", "2025-01", 1)]
    [InlineData("0112", "2025-07", 7)]
    [InlineData("0112", "2025-12", 12)]
    [InlineData("0403", "2025-01", 10)]
    [InlineData("0403", "2025-03", 12)]
    [InlineData("0403", "2025-04", 1)]
    [InlineData("0403", "2025-12", 9)]
    [InlineData("0706", "2025-06", 12)]
    [InlineData("0706", "2025-07", 1)]
    [InlineData("1211", "2025-11", 12)]
    [InlineData("1211", "2025-12", 1)]
    public async Task Year_to_date_starts_with_the_fiscal_year(string fiscalYearCode, string period, int months)
    {
        var ship = await database.AddShipAsync(fiscalYearCode);

        for (var month = new DateOnly(2023, 1, 1); month <= new DateOnly(2026, 6, 1); month = month.AddMonths(1))
        {
            await PostAsync(ship, Awards, $"{month:yyyy-MM}", budgets: [2], actuals: [1]);
        }

        var line = (await DetailAsync(ship, period)).Single(line => line.AccountNumber == Awards);

        AssertLine(line, 1, 2, -1, months, months * 2, -months);
    }

    [Theory]
    [InlineData("0112", "2025-02-01", "2025-01-01")]
    [InlineData("0403", "2025-03-01", "2024-04-01")]
    [InlineData("0403", "2025-04-01", "2025-04-01")]
    [InlineData("1211", "2025-11-01", "2024-12-01")]
    [InlineData("1211", "2025-12-01", "2025-12-01")]
    public async Task Fiscal_year_start_is_returned_in_the_header(string fiscalYearCode, string period, string expected)
    {
        var start = await database.ScalarAsync<DateTime>(
            "SELECT dbo.fn_FiscalYearStart(@fiscalYearCode, @period);", new { fiscalYearCode, period });

        Assert.Equal(expected, start.ToString("yyyy-MM-dd"));
    }

    [Fact]
    public async Task Missing_values_are_null_and_recorded_zeros_are_zero()
    {
        var ship = await database.AddShipAsync();
        await PostAsync(ship, Awards, "2025-07", actuals: [50]);
        await PostAsync(ship, Scholarships, "2025-07", budgets: [0], actuals: [70]);
        await PostAsync(ship, TrainingGrants, "2025-07", budgets: [30]);

        var lines = (await DetailAsync(ship, "2025-07")).ToDictionary(line => line.AccountNumber);

        AssertLine(lines[Awards], 50, null, 50, 50, null, 50);
        AssertLine(lines[Scholarships], 70, 0, 70, 70, 0, 70);
        AssertLine(lines[TrainingGrants], null, 30, -30, null, 30, -30);
        AssertLine(lines[Group], 120, 30, 90, 120, 30, 90);
    }

    [Fact]
    public async Task A_revised_budget_replaces_the_previous_one()
    {
        var ship = await database.AddShipAsync();
        await PostAsync(ship, Awards, "2025-06", budgets: [300]);
        await PostAsync(ship, Awards, "2025-07", budgets: [500, 800], actuals: [700]);

        var line = (await DetailAsync(ship, "2025-07")).Single(line => line.AccountNumber == Awards);

        AssertLine(line, 700, 800, -100, 700, 1100, -400);
    }

    [Fact]
    public async Task An_account_with_only_year_to_date_values_is_included()
    {
        var ship = await database.AddShipAsync();
        await PostAsync(ship, Awards, "2025-07", budgets: [1100], actuals: [1000]);
        await PostAsync(ship, TrainingGrants, "2025-03", budgets: [600], actuals: [500]);

        var lines = (await DetailAsync(ship, "2025-07")).ToDictionary(line => line.AccountNumber);

        AssertLine(lines[TrainingGrants], null, null, null, 500, 600, -100);
        Assert.Equal(lines[Group].YtdActual, lines[Awards].YtdActual + lines[TrainingGrants].YtdActual);
    }

    // Each case has exactly one kind of non-zero value, so each inclusion rule is tested alone.
    [Theory]
    [InlineData(500, 0)]
    [InlineData(0, 600)]
    [InlineData(500, null)]
    [InlineData(null, 600)]
    public async Task One_non_zero_year_to_date_value_is_enough_to_include_an_account(int? actual, int? budget)
    {
        var ship = await database.AddShipAsync();
        await PostAsync(
            ship,
            TrainingGrants,
            "2025-03",
            budgets: budget is { } budgetValue ? [budgetValue] : [],
            actuals: actual is { } actualValue ? [actualValue] : []);

        var lines = (await DetailAsync(ship, "2025-07")).ToDictionary(line => line.AccountNumber);

        Assert.Equal([Root, Group, TrainingGrants], lines.Keys.Order());
        AssertLine(lines[TrainingGrants], null, null, null, actual, budget, (actual ?? 0) - (budget ?? 0));
    }

    [Fact]
    public async Task Accounts_with_only_zeros_or_no_data_are_left_out()
    {
        var ship = await database.AddShipAsync();
        await PostAsync(ship, Stipends, "2025-06", budgets: [0], actuals: [0]);
        await PostAsync(ship, Stipends, "2025-07", budgets: [0], actuals: [0]);

        Assert.Empty(await DetailAsync(ship, "2025-07"));

        await PostAsync(ship, Awards, "2025-07", actuals: [1]);

        Assert.Equal(
            [Root, Group, Awards],
            (await DetailAsync(ship, "2025-07")).Select(line => line.AccountNumber));
    }

    [Fact]
    public async Task Other_ships_are_not_included()
    {
        var ship = await database.AddShipAsync();
        var other = await database.AddShipAsync();
        await PostAsync(ship, Awards, "2025-07", budgets: [10], actuals: [10]);
        await PostAsync(other, Awards, "2025-07", budgets: [500], actuals: [500]);

        var line = (await DetailAsync(ship, "2025-07")).Single(line => line.AccountNumber == Awards);

        AssertLine(line, 10, 10, 0, 10, 10, 0);
    }

    [Fact]
    public async Task A_deeper_hierarchy_rolls_up_through_every_level()
    {
        await database.ExecuteAsync(
            """
            INSERT INTO dbo.ChartOfAccounts (AccountNumber, AccountDescription, AccountType, ParentAccountNumber)
            VALUES ('9000000', N'ROOT', 'Parent', NULL);
            INSERT INTO dbo.ChartOfAccounts (AccountNumber, AccountDescription, AccountType, ParentAccountNumber)
            VALUES ('9300000', N'LEVEL 2', 'Parent', '9000000'), ('9100000', N'LEAF AT LEVEL 2', 'Child', '9000000');
            INSERT INTO dbo.ChartOfAccounts (AccountNumber, AccountDescription, AccountType, ParentAccountNumber)
            VALUES ('9200000', N'LEVEL 3', 'Parent', '9300000');
            INSERT INTO dbo.ChartOfAccounts (AccountNumber, AccountDescription, AccountType, ParentAccountNumber)
            VALUES ('9250000', N'LEAF AT LEVEL 4', 'Child', '9200000');
            """);
        var ship = await database.AddShipAsync();
        await PostAsync(ship, "9100000", "2025-07", actuals: [1]);
        await PostAsync(ship, "9250000", "2025-07", actuals: [10]);

        var lines = await DetailAsync(ship, "2025-07");

        // 9200000 sits below 9300000: the order follows the tree, not the account number.
        Assert.Equal(
            ["9000000", "9100000", "9300000", "9200000", "9250000"],
            lines.Select(line => line.AccountNumber));
        Assert.Equal([1, 2, 2, 3, 4], lines.Select(line => line.AccountLevel));
        Assert.Equal([11m, 1m, 10m, 10m, 10m], lines.Select(line => line.PeriodActual));
    }

    [Theory]
    [InlineData("SHIP01", "2024-06")]
    [InlineData("SHIP01", "2025-07")]
    [InlineData("SHIP02", "2025-02")]
    [InlineData("SHIP02", "2025-04")]
    [InlineData("SHIP03", "2025-12")]
    [InlineData("SHIP04", "2024-01")]
    public async Task Children_add_up_to_their_parent_at_every_level(string ship, string period)
    {
        var (totals, lines) = await DetailWithTotalsAsync(ship, period);
        var parents = lines.Where(line => line.AccountType == "Parent").ToList();

        AssertTotalsAreTheRootLines(totals, lines);

        Assert.NotEmpty(parents);

        foreach (var parent in parents)
        {
            var children = lines.Where(line => line.ParentAccountNumber == parent.AccountNumber).ToList();

            Assert.NotEmpty(children);
            Assert.Equal(parent.PeriodActual ?? 0, children.Sum(child => child.PeriodActual ?? 0));
            Assert.Equal(parent.PeriodBudget ?? 0, children.Sum(child => child.PeriodBudget ?? 0));
            Assert.Equal(parent.YtdActual ?? 0, children.Sum(child => child.YtdActual ?? 0));
            Assert.Equal(parent.YtdBudget ?? 0, children.Sum(child => child.YtdBudget ?? 0));
            Assert.Equal(parent.YtdVariance ?? 0, children.Sum(child => child.YtdVariance ?? 0));
        }
    }

    // Recalculates every child account in C# from the raw rows and compares with the procedure.
    [Theory]
    [InlineData("SHIP01", 1)]
    [InlineData("SHIP02", 4)]
    [InlineData("SHIP04", 7)]
    public async Task Every_month_of_2024_and_2025_matches_an_independent_calculation(string ship, int fiscalStartMonth)
    {
        var actuals = await database.QueryAsync<Posting>(
            "SELECT AccountNumber, AccountPeriod, ActualValue AS Amount FROM dbo.AccountTransactions WHERE ShipCode = @ship;",
            new { ship });
        var budgets = await database.QueryAsync<Posting>(
            "SELECT AccountNumber, AccountPeriod, BudgetValue AS Amount FROM dbo.Budgets WHERE ShipCode = @ship;",
            new { ship });

        for (var period = new DateOnly(2024, 1, 1); period.Year <= 2025; period = period.AddMonths(1))
        {
            var start = new DateOnly(period.Month >= fiscalStartMonth ? period.Year : period.Year - 1, fiscalStartMonth, 1);
            var children = (await DetailAsync(ship, $"{period:yyyy-MM}")).Where(line => line.AccountType == "Child").ToList();

            Assert.NotEmpty(children);

            foreach (var line in children)
            {
                Assert.Equal(Total(actuals, line.AccountNumber, period, period), line.PeriodActual);
                Assert.Equal(Total(budgets, line.AccountNumber, period, period), line.PeriodBudget);
                Assert.Equal(Total(actuals, line.AccountNumber, start, period), line.YtdActual);
                Assert.Equal(Total(budgets, line.AccountNumber, start, period), line.YtdBudget);
            }

            var expectedAccounts = actuals.Concat(budgets)
                .Where(posting => posting.AccountPeriod >= start && posting.AccountPeriod <= period && posting.Amount != 0)
                .Select(posting => posting.AccountNumber)
                .Distinct()
                .Order();
            Assert.Equal(expectedAccounts, children.Select(line => line.AccountNumber).Order());
        }
    }

    [Fact]
    public async Task Summary_is_the_parent_rows_of_the_detail_report()
    {
        var detail = await DetailAsync("SHIP02", "2025-02");
        var summary = await ReportAsync("api.FinancialReport_GetSummary", "SHIP02", "2025-02-01");

        Assert.Equal(7, summary.Count);
        Assert.Equal(
            detail.Where(line => line.AccountType == "Parent").Select(line => (line.AccountNumber, line.PeriodActual, line.YtdVariance)),
            summary.Select(line => (line.AccountNumber, line.PeriodActual, line.YtdVariance)));
    }

    [Fact]
    public async Task A_period_without_data_returns_no_rows_and_no_totals()
    {
        var (totals, lines) = await DetailWithTotalsAsync("SHIP01", "2035-01");

        Assert.Empty(lines);
        Assert.Equivalent(new Totals(), totals);
    }

    [Theory]
    [InlineData("api.FinancialReport_GetDetail")]
    [InlineData("api.FinancialReport_GetSummary")]
    public async Task Invalid_requests_are_rejected(string procedure)
    {
        var inactive = await database.AddShipAsync(status: "Inactive");

        Assert.Equal(50400, await database.ErrorNumberAsync($"EXEC {procedure} 'SHIP01', '2025-07-15';"));
        Assert.Equal(50400, await database.ErrorNumberAsync($"EXEC {procedure} 'SHIP01', NULL;"));
        Assert.Equal(50404, await database.ErrorNumberAsync($"EXEC {procedure} 'NOPE', '2025-07-01';"));
        Assert.Equal(50409, await database.ErrorNumberAsync($"EXEC {procedure} '{inactive}', '2025-07-01';"));
    }

    private static decimal? Total(IEnumerable<Posting> postings, string account, DateOnly from, DateOnly to)
    {
        var matching = postings
            .Where(posting => posting.AccountNumber == account && posting.AccountPeriod >= from && posting.AccountPeriod <= to)
            .ToList();

        return matching.Count == 0 ? null : matching.Sum(posting => posting.Amount);
    }

    private static void AssertLine(
        FinancialReportLine line,
        decimal? actual, decimal? budget, decimal? variance,
        decimal? ytdActual, decimal? ytdBudget, decimal? ytdVariance)
    {
        Assert.Equal(
            (actual, budget, variance, ytdActual, ytdBudget, ytdVariance),
            (line.PeriodActual, line.PeriodBudget, line.PeriodVariance, line.YtdActual, line.YtdBudget, line.YtdVariance));
    }

    // Each budget value is set in turn, so the last one is the budget. Each actual is a new row.
    private async Task PostAsync(
        string ship, string account, string period, decimal[]? budgets = null, decimal[]? actuals = null)
    {
        foreach (var value in budgets ?? [])
        {
            await database.SetBudgetAsync(ship, account, period, value);
        }

        foreach (var value in actuals ?? [])
        {
            await database.AddActualAsync(ship, account, period, value);
        }
    }

    private Task<IReadOnlyList<FinancialReportLine>> DetailAsync(string ship, string period) =>
        ReportAsync("api.FinancialReport_GetDetail", ship, period + "-01");

    private async Task<IReadOnlyList<FinancialReportLine>> ReportAsync(string procedure, string ship, string period) =>
        (await ReportWithTotalsAsync(procedure, ship, period)).Lines;

    private async Task<(Totals Totals, IReadOnlyList<FinancialReportLine> Lines)> ReportWithTotalsAsync(
        string procedure, string ship, string period)
    {
        await using var connection = await database.OpenAsync();
        await using var results = await connection.QueryMultipleAsync(
            procedure, new { ShipCode = ship, AccountPeriod = period }, commandType: CommandType.StoredProcedure);

        var totals = await results.ReadSingleAsync<Totals>();
        return (totals, (await results.ReadAsync<FinancialReportLine>()).AsList());
    }

    private Task<(Totals Totals, IReadOnlyList<FinancialReportLine> Lines)> DetailWithTotalsAsync(string ship, string period) =>
        ReportWithTotalsAsync("api.FinancialReport_GetDetail", ship, period + "-01");

    private static void AssertTotalsAreTheRootLines(Totals totals, IReadOnlyList<FinancialReportLine> lines)
    {
        var roots = lines.Where(line => line.ParentAccountNumber is null).ToList();

        Assert.NotEmpty(roots);
        Assert.Equal(roots.Sum(root => root.PeriodActual ?? 0), totals.TotalPeriodActual ?? 0);
        Assert.Equal(roots.Sum(root => root.PeriodBudget ?? 0), totals.TotalPeriodBudget ?? 0);
        Assert.Equal(roots.Sum(root => root.PeriodVariance ?? 0), totals.TotalPeriodVariance ?? 0);
        Assert.Equal(roots.Sum(root => root.YtdActual ?? 0), totals.TotalYtdActual ?? 0);
        Assert.Equal(roots.Sum(root => root.YtdBudget ?? 0), totals.TotalYtdBudget ?? 0);
        Assert.Equal(roots.Sum(root => root.YtdVariance ?? 0), totals.TotalYtdVariance ?? 0);
    }

    // The header row of a report; only the totals are read.
    private sealed class Totals
    {
        public decimal? TotalPeriodActual { get; init; }

        public decimal? TotalPeriodBudget { get; init; }

        public decimal? TotalPeriodVariance { get; init; }

        public decimal? TotalPeriodVariancePercent { get; init; }

        public decimal? TotalYtdActual { get; init; }

        public decimal? TotalYtdBudget { get; init; }

        public decimal? TotalYtdVariance { get; init; }

        public decimal? TotalYtdVariancePercent { get; init; }
    }

    private sealed class Posting
    {
        public required string AccountNumber { get; init; }

        public required DateOnly AccountPeriod { get; init; }

        public required decimal Amount { get; init; }
    }
}
