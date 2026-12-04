using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using ShipManagement.Core.Abstractions;
using ShipManagement.Core.Models;
using ShipManagement.Core.Requests;
using ShipManagement.Core.Services;

namespace ShipManagement.UnitTests.Services;

public class ServiceTests
{
    private readonly IUserRepository _users = Substitute.For<IUserRepository>();
    private readonly IUserShipRepository _userShips = Substitute.For<IUserShipRepository>();
    private readonly IShipRepository _ships = Substitute.For<IShipRepository>();
    private readonly ICrewRepository _crew = Substitute.For<ICrewRepository>();
    private readonly IFinancialReportRepository _reports = Substitute.For<IFinancialReportRepository>();

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Creating_a_user_trims_the_name_and_passes_the_role_id()
    {
        _users.CreateAsync("Jane", 5, Token).Returns(TestData.User());

        await UserService().CreateAsync(new CreateUserRequest { Name = " Jane ", RoleId = 5 }, Token);

        await _users.Received(1).CreateAsync("Jane", 5, Token);
    }

    [Fact]
    public async Task Creating_a_ship_upper_cases_the_code_and_trims_the_name()
    {
        var expected = new ShipInput
        {
            ShipCode = "SHIP09", ShipName = "Argo", FiscalYearCode = "0403", Status = ShipStatus.Inactive,
        };
        _ships.CreateAsync(expected, Token).Returns(TestData.Ship("SHIP09"));

        await ShipService().CreateAsync(
            new CreateShipRequest { Code = "ship09", Name = " Argo ", FiscalYear = "0403", Status = ShipStatus.Inactive },
            Token);

        await _ships.Received(1).CreateAsync(expected, Token);
    }

    [Theory]
    [InlineData(ShipStatusFilter.Active, ShipStatus.Active)]
    [InlineData(ShipStatusFilter.Inactive, ShipStatus.Inactive)]
    [InlineData(ShipStatusFilter.All, null)]
    public async Task Status_filter_is_translated_for_ship_lists(ShipStatusFilter filter, ShipStatus? expected)
    {
        await ShipService().ListAsync(new ShipListQuery { Status = filter }, Token);
        await UserService().ListShipsAsync(7, new ShipListQuery { Status = filter }, Token);

        await _ships.Received(1).ListAsync(expected, new PageRequest(1, 20), Token);
        await _userShips.Received(1).ListByUserAsync(7, expected, new PageRequest(1, 20), Token);
    }

    [Fact]
    public async Task Ship_lists_return_every_status_by_default()
    {
        await ShipService().ListAsync(new ShipListQuery(), Token);
        await UserService().ListShipsAsync(7, new ShipListQuery(), Token);

        await _ships.Received(1).ListAsync(null, new PageRequest(1, 20), Token);
        await _userShips.Received(1).ListByUserAsync(7, null, new PageRequest(1, 20), Token);
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData("", null)]
    [InlineData("   ", null)]
    [InlineData(" 05 Apr ", "05 Apr")]
    public async Task Crew_search_text_is_normalised(string? search, string? expected)
    {
        await new CrewService(_crew).ListByShipAsync("SHIP01", new CrewListQuery { Search = search }, Token);

        await _crew.Received(1).ListByShipAsync(
            "SHIP01", new CrewListFilter(null, SortDirection.Asc, expected), new PageRequest(1, 20), Token);
    }

    [Fact]
    public async Task Report_period_is_converted_to_the_first_of_the_month()
    {
        var period = new DateOnly(2025, 7, 1);
        _reports.GetDetailAsync("SHIP01", period, Token).Returns(TestData.Report());
        _reports.GetSummaryAsync("SHIP01", period, Token).Returns(TestData.Report());
        var service = new FinancialReportService(_reports, NullLogger<FinancialReportService>.Instance);

        await service.GetDetailAsync("SHIP01", new FinancialReportQuery { Period = "2025-07" }, Token);
        await service.GetSummaryAsync("SHIP01", new FinancialReportQuery { Period = "2025-07" }, Token);

        await _reports.Received(1).GetDetailAsync("SHIP01", period, Token);
        await _reports.Received(1).GetSummaryAsync("SHIP01", period, Token);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Setting_a_budget_passes_its_key_and_value(bool created)
    {
        var budgets = Substitute.For<IBudgetRepository>();
        var key = new BudgetKey("SHIP01", "7120000", new DateOnly(2025, 7, 1));
        budgets.SetAsync(key, 1500.5m, Token).Returns(new BudgetSetResult(TestData.Budget(1500.5m), created));
        var service = new BudgetService(budgets, NullLogger<BudgetService>.Instance);

        var result = await service.SetAsync(key, new SetBudgetRequest { Value = 1500.5m }, Token);

        Assert.Equal(created, result.Created);
        Assert.Equal(1500.5m, result.Budget.Value);
        await budgets.Received(1).SetAsync(key, 1500.5m, Token);
    }

    [Fact]
    public async Task Budget_get_and_delete_pass_the_key_and_the_list_converts_the_period_to_the_first_of_the_month()
    {
        var budgets = Substitute.For<IBudgetRepository>();
        var service = new BudgetService(budgets, NullLogger<BudgetService>.Instance);
        var july = new DateOnly(2025, 7, 1);
        var key = new BudgetKey("SHIP01", "7120000", july);

        await service.GetAsync(key, Token);
        await service.DeleteAsync(key, Token);
        await service.ListAsync("SHIP01", new PostingListQuery { Period = "2025-07", AccountNumber = "7120000" }, Token);
        await service.ListAsync("SHIP01", new PostingListQuery(), Token);

        await budgets.Received(1).GetAsync(key, Token);
        await budgets.Received(1).DeleteAsync(key, Token);
        await budgets.Received(1).ListAsync("SHIP01", new BudgetListFilter(july, "7120000"), new PageRequest(1, 20), Token);
        await budgets.Received(1).ListAsync("SHIP01", new BudgetListFilter(null, null), new PageRequest(1, 20), Token);
    }

    [Fact]
    public async Task Transaction_periods_are_converted_to_the_first_of_the_month()
    {
        var transactions = Substitute.For<IAccountTransactionRepository>();
        var service = new AccountTransactionService(transactions, NullLogger<AccountTransactionService>.Instance);
        var request = new AccountTransactionRequest { AccountNumber = "7120000", Period = "2025-07", Value = 2500m };
        var input = new AccountTransactionInput { AccountNumber = "7120000", Period = new DateOnly(2025, 7, 1), Value = 2500m };
        transactions.CreateAsync("SHIP01", input, Token).Returns(TestData.Transaction());
        transactions.UpdateAsync("SHIP01", 42, input, Token).Returns(TestData.Transaction());

        await service.CreateAsync("SHIP01", request, Token);
        await service.UpdateAsync("SHIP01", 42, request, Token);
        await service.ListAsync("SHIP01", new AccountTransactionListQuery { Period = "2025-07", AccountNumber = "7120000" }, Token);
        await service.ListAsync("SHIP01", new AccountTransactionListQuery(), Token);

        await transactions.Received(1).CreateAsync("SHIP01", input, Token);
        await transactions.Received(1).UpdateAsync("SHIP01", 42, input, Token);
        await transactions.Received(1).ListAsync(
            "SHIP01", new AccountTransactionListFilter(new DateOnly(2025, 7, 1), "7120000", null), new PageRequest(1, 20), Token);
        await transactions.Received(1).ListAsync(
            "SHIP01", new AccountTransactionListFilter(null, null, null), new PageRequest(1, 20), Token);
    }

    [Theory]
    [InlineData(" INV-1 ", " Crew award ", "INV-1", "Crew award")]
    [InlineData("", "   ", null, null)]
    [InlineData(null, null, null, null)]
    public async Task Transaction_reference_and_description_are_trimmed_and_blank_means_none(
        string? reference, string? description, string? expectedReference, string? expectedDescription)
    {
        var transactions = Substitute.For<IAccountTransactionRepository>();
        var service = new AccountTransactionService(transactions, NullLogger<AccountTransactionService>.Instance);
        var input = new AccountTransactionInput
        {
            AccountNumber = "7120000",
            Period = new DateOnly(2025, 7, 1),
            Value = 1m,
            Reference = expectedReference,
            Description = expectedDescription,
        };
        transactions.CreateAsync("SHIP01", input, Token).Returns(TestData.Transaction());

        await service.CreateAsync(
            "SHIP01",
            new AccountTransactionRequest
            {
                AccountNumber = "7120000", Period = "2025-07", Value = 1m, Reference = reference, Description = description,
            },
            Token);
        await service.ListAsync("SHIP01", new AccountTransactionListQuery { Reference = reference }, Token);

        await transactions.Received(1).CreateAsync("SHIP01", input, Token);
        await transactions.Received(1).ListAsync(
            "SHIP01", new AccountTransactionListFilter(null, null, expectedReference), new PageRequest(1, 20), Token);
    }

    [Fact]
    public void Unknown_status_filter_is_not_silently_ignored() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => ((ShipStatusFilter)99).ToStatus());

    private UserService UserService() => new(_users, _userShips, NullLogger<UserService>.Instance);

    private ShipService ShipService() => new(_ships, NullLogger<ShipService>.Instance);
}
