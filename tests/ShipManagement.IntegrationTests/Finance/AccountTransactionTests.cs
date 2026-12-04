using System.Data;
using Dapper;
using ShipManagement.Core.Responses;
using ShipManagement.IntegrationTests.Support;

namespace ShipManagement.IntegrationTests.Finance;

/// <summary>
/// Actuals are an entry list: a month may hold several transactions for one account. Each
/// is corrected or deleted on its own, and the previous version is kept in the history.
/// </summary>
public class AccountTransactionTests(DatabaseFixture database)
{
    private const int NotFound = 50404;
    private const string Awards = "7120000";
    private const string Scholarships = "7135000";

    [Fact]
    public async Task Several_transactions_in_one_month_are_kept_and_added_up()
    {
        var ship = await database.AddShipAsync();
        await CreateAsync(ship, Awards, "2025-07-01", 1000);
        await CreateAsync(ship, Awards, "2025-07-01", 2500);
        await CreateAsync(ship, Awards, "2025-07-01", 800);

        Assert.Equal(3, (await ListAsync(ship, period: "2025-07-01")).Count);
        Assert.Equal(4300m, (await LineAsync(ship, Awards, "2025-07-01")).PeriodActual);
    }

    [Fact]
    public async Task Correcting_one_transaction_leaves_the_others_in_the_month_unchanged()
    {
        var ship = await database.AddShipAsync();
        var first = await CreateAsync(ship, Awards, "2025-07-01", 1000);
        var wrong = await CreateAsync(ship, Awards, "2025-07-01", 2500);
        var third = await CreateAsync(ship, Awards, "2025-07-01", 800);

        var corrected = await UpdateAsync(ship, wrong.TransactionId, Awards, "2025-07-01", 2000);

        Assert.Equal(2000m, corrected.ActualValue);
        Assert.Equal(
            [(first.TransactionId, 1000m), (wrong.TransactionId, 2000m), (third.TransactionId, 800m)],
            (await ListAsync(ship, period: "2025-07-01")).Select(row => (row.TransactionId, row.ActualValue)));
        Assert.Equal(3800m, (await LineAsync(ship, Awards, "2025-07-01")).PeriodActual);
        Assert.Equal([2500m], await HistoryValuesAsync(wrong.TransactionId));
        Assert.Empty(await HistoryValuesAsync(first.TransactionId));
    }

    [Fact]
    public async Task Moving_a_transaction_to_another_account_and_month_moves_its_amount_in_the_report()
    {
        var ship = await database.AddShipAsync();
        await CreateAsync(ship, Awards, "2025-07-01", 100);
        var misPosted = await CreateAsync(ship, Awards, "2025-07-01", 400);

        await UpdateAsync(ship, misPosted.TransactionId, Scholarships, "2025-06-01", 400);

        Assert.Equal(100m, (await LineAsync(ship, Awards, "2025-07-01")).PeriodActual);
        var scholarships = await LineAsync(ship, Scholarships, "2025-07-01");
        Assert.Null(scholarships.PeriodActual);
        Assert.Equal(400m, scholarships.YtdActual);
    }

    [Fact]
    public async Task Deleting_a_transaction_removes_it_from_the_report_and_keeps_it_in_history()
    {
        var ship = await database.AddShipAsync();
        await CreateAsync(ship, Awards, "2025-07-01", 1000);
        var duplicate = await CreateAsync(ship, Awards, "2025-07-01", 1000);

        await database.ExecuteAsync(
            "EXEC api.AccountTransaction_Delete @ship, @id;", new { ship, id = duplicate.TransactionId });

        Assert.Equal(1000m, (await LineAsync(ship, Awards, "2025-07-01")).PeriodActual);
        Assert.Equal([1000m], await HistoryValuesAsync(duplicate.TransactionId));
        Assert.Equal(
            NotFound,
            await database.ErrorNumberAsync(
                "EXEC api.AccountTransaction_GetById @ship, @id;", new { ship, id = duplicate.TransactionId }));
        Assert.Equal(
            NotFound,
            await database.ErrorNumberAsync(
                "EXEC api.AccountTransaction_Delete @ship, @id;", new { ship, id = duplicate.TransactionId }));
    }

    [Fact]
    public async Task An_unchanged_correction_adds_no_history()
    {
        var ship = await database.AddShipAsync();
        var transaction = await CreateAsync(ship, Awards, "2025-07-01", 1000);

        await UpdateAsync(ship, transaction.TransactionId, Awards, "2025-07-01", 1000.00m);

        Assert.Empty(await HistoryValuesAsync(transaction.TransactionId));
    }

    [Fact]
    public async Task Another_ships_transaction_is_not_found()
    {
        var ship = await database.AddShipAsync();
        var other = await database.AddShipAsync();
        var transaction = await CreateAsync(ship, Awards, "2025-07-01", 1000);
        var parameters = new { other, id = transaction.TransactionId };

        Assert.Equal(NotFound, await database.ErrorNumberAsync(
            "EXEC api.AccountTransaction_GetById @other, @id;", parameters));
        Assert.Equal(NotFound, await database.ErrorNumberAsync(
            "EXEC api.AccountTransaction_Update @other, @id, '7120000', '2025-07-01', 1;", parameters));
        Assert.Equal(NotFound, await database.ErrorNumberAsync(
            "EXEC api.AccountTransaction_Delete @other, @id;", parameters));

        var unchanged = Assert.Single(await ListAsync(ship));
        Assert.Equal((ship, 1000m), (unchanged.ShipCode, unchanged.ActualValue));
        Assert.Empty(await HistoryValuesAsync(transaction.TransactionId));
    }

    [Fact]
    public async Task The_list_is_filtered_by_period_and_account_and_paged()
    {
        var ship = await database.AddShipAsync();
        var julyScholarship = await CreateAsync(ship, Scholarships, "2025-07-01", 1);
        var julyAward = await CreateAsync(ship, Awards, "2025-07-01", 2);
        var juneAward = await CreateAsync(ship, Awards, "2025-06-01", 3);
        var secondJulyAward = await CreateAsync(ship, Awards, "2025-07-01", 4);

        // Ordered by period, account, then id.
        Assert.Equal(
            [juneAward.TransactionId, julyAward.TransactionId, secondJulyAward.TransactionId, julyScholarship.TransactionId],
            (await ListAsync(ship)).Select(row => row.TransactionId));
        Assert.Equal(
            [julyAward.TransactionId, secondJulyAward.TransactionId, julyScholarship.TransactionId],
            (await ListAsync(ship, period: "2025-07-01")).Select(row => row.TransactionId));
        Assert.Equal(
            [juneAward.TransactionId, julyAward.TransactionId, secondJulyAward.TransactionId],
            (await ListAsync(ship, account: Awards)).Select(row => row.TransactionId));

        var parameters = new DynamicParameters(new { ShipCode = ship, PageNumber = 2, PageSize = 3 });
        parameters.Add("TotalCount", dbType: DbType.Int32, direction: ParameterDirection.Output);
        await using var connection = await database.OpenAsync();
        var page = await connection.QueryAsync<Row>(
            "api.AccountTransaction_List", parameters, commandType: CommandType.StoredProcedure);

        Assert.Equal([julyScholarship.TransactionId], page.Select(row => row.TransactionId));
        Assert.Equal(4, parameters.Get<int>("TotalCount"));
    }

    [Fact]
    public async Task Reference_and_description_are_trimmed_and_blank_means_none()
    {
        var ship = await database.AddShipAsync();

        var described = await CreateAsync(ship, Awards, "2025-07-01", 1, " INV-2025-0713 ", " Crew award July ");
        var blank = await CreateAsync(ship, Awards, "2025-07-01", 2, "   ", "");

        Assert.Equal(("INV-2025-0713", "Crew award July"), (described.Reference, described.Description));
        Assert.Equal((null, null), (blank.Reference, blank.Description));
    }

    // One invoice split over two accounts, and another invoice: the filter finds both parts,
    // whatever the letter case of the search.
    [Fact]
    public async Task Every_part_of_an_invoice_is_found_by_its_reference()
    {
        var ship = await database.AddShipAsync();
        var award = await CreateAsync(ship, Awards, "2025-07-01", 600, "INV-7");
        var scholarship = await CreateAsync(ship, Scholarships, "2025-07-01", 400, "INV-7");
        await CreateAsync(ship, Awards, "2025-07-01", 900, "INV-8");
        await CreateAsync(ship, Awards, "2025-07-01", 50);

        var found = await ListAsync(ship, reference: " inv-7 ");

        Assert.Equal([award.TransactionId, scholarship.TransactionId], found.Select(row => row.TransactionId));
        Assert.Equal(4, (await ListAsync(ship, reference: "")).Count);
    }

    [Fact]
    public async Task A_correction_replaces_the_reference_and_leaving_it_out_clears_it()
    {
        var ship = await database.AddShipAsync();
        var transaction = await CreateAsync(ship, Awards, "2025-07-01", 100, "INV-1", "First");

        var renamed = await UpdateAsync(ship, transaction.TransactionId, Awards, "2025-07-01", 100, "INV-2", "First");
        var cleared = await UpdateAsync(ship, transaction.TransactionId, Awards, "2025-07-01", 100);

        Assert.Equal("INV-2", renamed.Reference);
        Assert.Equal((null, null), (cleared.Reference, cleared.Description));
        Assert.Equal(
            ["INV-1", "INV-2"],
            await database.QueryAsync<string>(
                "SELECT Reference FROM dbo.AccountTransactionsHistory WHERE TransactionId = @id ORDER BY ValidFrom;",
                new { id = transaction.TransactionId }));
    }

    [Fact]
    public async Task A_correction_of_letter_case_only_is_saved()
    {
        var ship = await database.AddShipAsync();
        var transaction = await CreateAsync(ship, Awards, "2025-07-01", 100, "inv-1");

        var corrected = await UpdateAsync(ship, transaction.TransactionId, Awards, "2025-07-01", 100, "INV-1");

        Assert.Equal("INV-1", corrected.Reference);
        Assert.Equal([100m], await HistoryValuesAsync(transaction.TransactionId));
    }

    [Fact]
    public async Task An_unchanged_correction_with_reference_and_description_adds_no_history()
    {
        var ship = await database.AddShipAsync();
        var transaction = await CreateAsync(ship, Awards, "2025-07-01", 100, "INV-1", "Crew award");

        await UpdateAsync(ship, transaction.TransactionId, Awards, "2025-07-01", 100, " INV-1 ", "Crew award");

        Assert.Empty(await HistoryValuesAsync(transaction.TransactionId));
    }

    [Fact]
    public async Task Create_stores_the_ship_code_as_registered()
    {
        var ship = await database.AddShipAsync();

        var transaction = await CreateAsync(ship.ToLowerInvariant(), Awards, "2025-07-01", 12.5m);

        Assert.Equal((ship, Awards, new DateTime(2025, 7, 1), 12.50m),
            (transaction.ShipCode, transaction.AccountNumber, transaction.AccountPeriod, transaction.ActualValue));
    }

    private async Task<Row> CreateAsync(
        string ship, string account, string period, decimal value, string? reference = null, string? description = null) =>
        Assert.Single(await database.QueryAsync<Row>(
            "EXEC api.AccountTransaction_Create @ship, @account, @period, @value, @reference, @description;",
            new { ship, account, period, value, reference, description }));

    private async Task<Row> UpdateAsync(
        string ship, long id, string account, string period, decimal value, string? reference = null, string? description = null) =>
        Assert.Single(await database.QueryAsync<Row>(
            "EXEC api.AccountTransaction_Update @ship, @id, @account, @period, @value, @reference, @description;",
            new { ship, id, account, period, value, reference, description }));

    private async Task<IReadOnlyList<Row>> ListAsync(
        string ship, string? period = null, string? account = null, string? reference = null)
    {
        var parameters = new DynamicParameters(new
        {
            ShipCode = ship, AccountPeriod = period, AccountNumber = account, Reference = reference, PageNumber = 1, PageSize = 100,
        });
        parameters.Add("TotalCount", dbType: DbType.Int32, direction: ParameterDirection.Output);

        await using var connection = await database.OpenAsync();
        return (await connection.QueryAsync<Row>(
            "api.AccountTransaction_List", parameters, commandType: CommandType.StoredProcedure)).AsList();
    }

    private Task<IReadOnlyList<decimal>> HistoryValuesAsync(long id) =>
        database.QueryAsync<decimal>(
            "SELECT ActualValue FROM dbo.AccountTransactionsHistory WHERE TransactionId = @id;", new { id });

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
        public required long TransactionId { get; init; }

        public required string ShipCode { get; init; }

        public required string AccountNumber { get; init; }

        public required DateTime AccountPeriod { get; init; }

        public required decimal ActualValue { get; init; }

        public string? Reference { get; init; }

        public string? Description { get; init; }
    }
}
