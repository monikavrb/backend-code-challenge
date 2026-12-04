using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Options;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using ShipManagement.Core.Exceptions;
using ShipManagement.Core.Models;
using ShipManagement.Core.Responses;

namespace ShipManagement.UnitTests.Api;

public sealed class ApiTests : IDisposable
{
    private const string ProblemJson = "application/problem+json";

    private readonly ApiFactory _factory = new();
    private readonly HttpClient _client;

    public ApiTests() => _client = _factory.CreateAuthorisedClient();

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
    }

    // Authentication

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("wrong-key")]
    [InlineData("UNIT-TEST-API-KEY-VALUE")]
    public async Task Requests_without_the_right_key_are_unauthorised(string? key)
    {
        using var client = _factory.CreateClient();

        if (key is not null)
        {
            client.DefaultRequestHeaders.TryAddWithoutValidation("X-Api-Key", key);
        }

        var response = await client.GetAsync("/api/v1/ships", Token);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal(ProblemJson, response.Content.Headers.ContentType?.MediaType);
        Assert.Equal("ApiKey", response.Headers.WwwAuthenticate.ToString());
        Assert.Empty(_factory.Ships.ReceivedCalls());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("too-short")]
    public void Startup_fails_without_a_usable_api_key(string? key)
    {
        using var factory = _factory.WithWebHostBuilder(builder => builder.UseSetting("Authentication:ApiKey", key));

        Assert.Throws<OptionsValidationException>(factory.CreateClient);
    }

    [Fact]
    public async Task Swagger_is_public_and_describes_the_api_key()
    {
        using var client = _factory.CreateClient();

        var document = await client.GetFromJsonAsync<JsonElement>("/swagger/v1/swagger.json", Token);

        var scheme = document.GetProperty("components").GetProperty("securitySchemes").GetProperty("ApiKey");
        Assert.Equal("X-Api-Key", scheme.GetProperty("name").GetString());
        Assert.Equal(14, document.GetProperty("paths").EnumerateObject().Count());
    }

    // Roles

    [Fact]
    public async Task Listing_roles_returns_ids_and_names()
    {
        _factory.Roles.ListAsync(Arg.Any<CancellationToken>())
            .Returns(
            [
                new RoleResponse { RoleId = 5, RoleName = "Accountant" },
                new RoleResponse { RoleId = 1, RoleName = "Administrator" },
            ]);

        var roles = await _client.GetFromJsonAsync<JsonElement>("/api/v1/roles", Token);

        Assert.Equal(
            [(5, "Accountant"), (1, "Administrator")],
            roles.EnumerateArray().Select(role =>
                (role.GetProperty("roleId").GetInt32(), role.GetProperty("roleName").GetString())));
    }

    // Users

    [Fact]
    public async Task Creating_a_user_returns_201_with_its_location()
    {
        _factory.Users.CreateAsync("Jane", 5, Arg.Any<CancellationToken>()).Returns(TestData.User(42));

        var response = await _client.PostAsJsonAsync("/api/v1/users", new { name = "Jane", roleId = 5 }, Token);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.EndsWith("/api/v1/users/42", response.Headers.Location?.ToString());
        var user = await response.Content.ReadFromJsonAsync<JsonElement>(Token);
        Assert.Equal(5, user.GetProperty("roleId").GetInt32());
        Assert.Equal("Accountant", user.GetProperty("roleName").GetString());
    }

    [Theory]
    [InlineData("{}", "Name")]
    [InlineData("""{"name":"Jane"}""", "RoleId")]
    [InlineData("""{"name":"Jane","roleId":null}""", "RoleId")]
    [InlineData("""{"name":"Jane","roleId":0}""", "RoleId")]
    [InlineData("""{"name":"Jane","roleId":-1}""", "RoleId")]
    [InlineData("""{"name":"Jane","roleId":256}""", "RoleId")]
    [InlineData("""{"name":"  ","roleId":5}""", "Name")]
    [InlineData("""{"name":"Jane2","roleId":5}""", "Name")]
    [InlineData("""{"name":"Jane-Doe","roleId":5}""", "Name")]
    [InlineData("""{"name":"Jane","roleId":"5"}""", "$.roleId")]
    public async Task Invalid_user_returns_400_naming_the_field(string body, string field)
    {
        var response = await _client.PostAsync("/api/v1/users", Json(body), Token);

        var errors = await ReadErrorsAsync(response);
        Assert.Contains(field, errors.EnumerateObject().Select(error => error.Name));
        Assert.Empty(_factory.Users.ReceivedCalls());
    }

    [Theory]
    [InlineData("""{"name":""")]
    [InlineData("""{"name":5,"roleId":5}""")]
    [InlineData("""{"name":"Jane","roleId":"Accountant"}""")]
    [InlineData("""{"name":"Jane","roleId":1.5}""")]
    [InlineData("")]
    public async Task Unreadable_body_returns_400_without_internal_names(string body)
    {
        var response = await _client.PostAsync("/api/v1/users", Json(body), Token);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(ProblemJson, response.Content.Headers.ContentType?.MediaType);

        var text = await response.Content.ReadAsStringAsync(Token);
        Assert.DoesNotContain("ShipManagement", text);
        Assert.DoesNotContain("request field is required", text);
    }

    [Fact]
    public async Task Non_json_body_returns_415()
    {
        var response = await _client.PostAsync("/api/v1/users", new StringContent("name=Jane"), Token);

        Assert.Equal(HttpStatusCode.UnsupportedMediaType, response.StatusCode);
    }

    [Fact]
    public async Task Listing_users_passes_the_page_through()
    {
        _factory.Users.ListAsync(new PageRequest(2, 5), Arg.Any<CancellationToken>())
            .Returns(new PagedResult<UserResponse> { Items = [TestData.User()], PageNumber = 2, PageSize = 5, TotalCount = 6 });

        var page = await _client.GetFromJsonAsync<JsonElement>("/api/v1/users?pageNumber=2&pageSize=5", Token);

        Assert.Equal(6, page.GetProperty("totalCount").GetInt32());
        Assert.Equal(2, page.GetProperty("totalPages").GetInt32());
        Assert.Single(page.GetProperty("items").EnumerateArray());
    }

    // Ships and assignments

    [Fact]
    public async Task Creating_a_ship_returns_201_and_defaults_to_active()
    {
        var expected = new ShipInput
        {
            ShipCode = "SHIP09", ShipName = "Argo", FiscalYearCode = "0403", Status = ShipStatus.Active,
        };
        _factory.Ships.CreateAsync(expected, Arg.Any<CancellationToken>()).Returns(TestData.Ship("SHIP09"));

        var response = await _client.PostAsJsonAsync(
            "/api/v1/ships", new { code = "ship09", name = "Argo", fiscalYear = "0403" }, Token);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.EndsWith("/api/v1/ships/SHIP09", response.Headers.Location?.ToString());
        var ship = await response.Content.ReadFromJsonAsync<JsonElement>(Token);
        Assert.Equal("Active", ship.GetProperty("status").GetString());
        await _factory.Ships.Received(1).CreateAsync(expected, Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData("""{"code":"BAD-1","name":"Argo","fiscalYear":"0403"}""", "Code")]
    [InlineData("""{"code":"SHIP09","name":"Argo","fiscalYear":"0411"}""", "FiscalYear")]
    [InlineData("""{"code":"SHIP09","fiscalYear":"0403"}""", "Name")]
    [InlineData("""{"code":"SHIP09","name":"Argo","fiscalYear":"0403","status":"Sunk"}""", "$.status")]
    [InlineData("""{"code":"SHIP09","name":"Argo","fiscalYear":"0403","status":1}""", "$.status")]
    public async Task Invalid_ship_returns_400_naming_the_field(string body, string field)
    {
        var response = await _client.PostAsync("/api/v1/ships", Json(body), Token);

        var errors = await ReadErrorsAsync(response);
        Assert.Contains(field, errors.EnumerateObject().Select(error => error.Name));
        Assert.Empty(_factory.Ships.ReceivedCalls());
    }

    [Theory]
    [InlineData(true, HttpStatusCode.Created)]
    [InlineData(false, HttpStatusCode.NoContent)]
    public async Task Assigning_a_ship_is_201_first_and_204_when_repeated(bool created, HttpStatusCode expected)
    {
        _factory.UserShips.AssignAsync(1, "SHIP01", Arg.Any<CancellationToken>()).Returns(created);

        var response = await _client.PutAsync("/api/v1/users/1/ships/SHIP01", content: null, Token);

        Assert.Equal(expected, response.StatusCode);
    }

    [Fact]
    public async Task Removing_an_assignment_returns_204()
    {
        var response = await _client.DeleteAsync("/api/v1/users/1/ships/SHIP01", Token);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        await _factory.UserShips.Received(1).UnassignAsync(1, "SHIP01", Arg.Any<CancellationToken>());
    }

    // Crew

    [Fact]
    public async Task Crew_list_binds_every_option()
    {
        _factory.Crew.ListByShipAsync(
                "SHIP01",
                new CrewListFilter(CrewSortField.SignOnDate, SortDirection.Desc, "05 Apr"),
                new PageRequest(2, 10),
                Arg.Any<CancellationToken>())
            .Returns(TestData.Page(TestData.CrewMember()));

        var page = await _client.GetFromJsonAsync<JsonElement>(
            "/api/v1/ships/SHIP01/crew?pageNumber=2&pageSize=10&sortBy=signOnDate&sortDirection=desc&search=05%20Apr",
            Token);

        var member = Assert.Single(page.GetProperty("items").EnumerateArray());
        Assert.Equal("2025-04-05", member.GetProperty("signOnDate").GetString());
        Assert.Equal("05 Apr 2025", member.GetProperty("signOnDateText").GetString());
    }

    [Theory]
    [InlineData("sortBy=Salary")]
    [InlineData("sortBy=99")]
    [InlineData("sortBy=FirstName;DROP TABLE Users")]
    [InlineData("sortDirection=sideways")]
    [InlineData("pageNumber=0")]
    [InlineData("pageNumber=abc")]
    [InlineData("pageSize=101")]
    public async Task Invalid_crew_options_return_400(string query)
    {
        var response = await _client.GetAsync($"/api/v1/ships/SHIP01/crew?{query}", Token);

        await ReadErrorsAsync(response);
        Assert.Empty(_factory.Crew.ReceivedCalls());
    }

    [Theory]
    [InlineData("GET", "/api/v1/ships/BAD-CODE")]
    [InlineData("GET", "/api/v1/ships/TOOLONGSHIPCODE/crew")]
    [InlineData("GET", "/api/v1/ships/BAD-CODE/financial-reports/detail?period=2025-07")]
    [InlineData("PUT", "/api/v1/users/1/ships/BAD-CODE")]
    [InlineData("DELETE", "/api/v1/users/1/ships/BAD-CODE")]
    [InlineData("PUT", "/api/v1/ships/BAD-CODE/budgets/7120000/2025-07")]
    [InlineData("GET", "/api/v1/ships/BAD-CODE/budgets/7120000/2025-07")]
    [InlineData("DELETE", "/api/v1/ships/BAD-CODE/budgets/7120000/2025-07")]
    [InlineData("GET", "/api/v1/ships/BAD-CODE/budgets")]
    [InlineData("POST", "/api/v1/ships/BAD-CODE/account-transactions")]
    [InlineData("GET", "/api/v1/ships/BAD-CODE/account-transactions")]
    [InlineData("GET", "/api/v1/ships/BAD-CODE/account-transactions/1")]
    [InlineData("PUT", "/api/v1/ships/BAD-CODE/account-transactions/1")]
    [InlineData("DELETE", "/api/v1/ships/BAD-CODE/account-transactions/1")]
    public async Task Invalid_ship_code_in_the_route_returns_400(string method, string path)
    {
        var request = new HttpRequestMessage(new HttpMethod(method), path)
        {
            Content = Json("""{"value":1,"accountNumber":"7120000","period":"2025-07"}"""),
        };

        var response = await _client.SendAsync(request, Token);

        var errors = await ReadErrorsAsync(response);
        Assert.Contains("shipCode", errors.EnumerateObject().Select(error => error.Name));
    }

    // Budgets

    // The key the route /SHIP01/budgets/7120000/2025-07 must be converted to.
    private static readonly BudgetKey JulyBudget = new("SHIP01", "7120000", new DateOnly(2025, 7, 1));

    [Theory]
    [InlineData(true, HttpStatusCode.Created)]
    [InlineData(false, HttpStatusCode.OK)]
    public async Task Setting_a_budget_is_201_when_new_and_200_when_replaced(bool created, HttpStatusCode expected)
    {
        _factory.Budgets.SetAsync(JulyBudget, 1500.5m, Arg.Any<CancellationToken>())
            .Returns(new BudgetSetResult(TestData.Budget(1500.5m), created));

        var response = await _client.PutAsync(
            "/api/v1/ships/SHIP01/budgets/7120000/2025-07", Json("""{"value":1500.50}"""), Token);

        Assert.Equal(expected, response.StatusCode);
        Assert.Equal(
            created ? "/api/v1/ships/SHIP01/budgets/7120000/2025-07" : null,
            response.Headers.Location?.AbsolutePath);
        var budget = await response.Content.ReadFromJsonAsync<JsonElement>(Token);
        Assert.Equal("SHIP01", budget.GetProperty("shipCode").GetString());
        Assert.Equal("7120000", budget.GetProperty("accountNumber").GetString());
        Assert.Equal("2025-07", budget.GetProperty("period").GetString());
        Assert.Equal(1500.5m, budget.GetProperty("value").GetDecimal());
    }

    [Theory]
    [InlineData("7120000/2025-07", "{}", "Value")]
    [InlineData("7120000/2025-07", """{"value":null}""", "Value")]
    [InlineData("7120000/2025-07", """{"value":-0.01}""", "Value")]
    [InlineData("7120000/2025-07", """{"value":1.005}""", "Value")]
    [InlineData("7120000/2025-07", """{"value":10000000000000000}""", "Value")]
    [InlineData("7120000/2025-07", """{"value":"abc"}""", "$.value")]
    [InlineData("7120000/2025-07", """{"value":"100"}""", "$.value")]
    [InlineData("7120000/2025-07", """{"value":"1e3"}""", "$.value")]
    [InlineData("7120000/2025-07", """{"value":true}""", "$.value")]
    [InlineData("7120000/2025-07", """{"value":[1]}""", "$.value")]
    [InlineData("7120000/2025-07", """{"value":{}}""", "$.value")]
    [InlineData("71A0000/2025-07", """{"value":1}""", "accountNumber")]
    [InlineData("12345678901/2025-07", """{"value":1}""", "accountNumber")]
    [InlineData("7120000/2025-13", """{"value":1}""", "period")]
    [InlineData("7120000/2025-07-01", """{"value":1}""", "period")]
    [InlineData("7120000/July", """{"value":1}""", "period")]
    public async Task Invalid_budget_returns_400_naming_the_field(string route, string body, string field)
    {
        var response = await _client.PutAsync($"/api/v1/ships/SHIP01/budgets/{route}", Json(body), Token);

        var errors = await ReadErrorsAsync(response);
        Assert.Contains(field, errors.EnumerateObject().Select(error => error.Name));
        Assert.Empty(_factory.Budgets.ReceivedCalls());
    }

    [Fact]
    public async Task Getting_and_deleting_a_budget_use_its_account_and_period()
    {
        _factory.Budgets.GetAsync(JulyBudget, Arg.Any<CancellationToken>()).Returns(TestData.Budget(1500.5m));

        var get = await _client.GetAsync("/api/v1/ships/SHIP01/budgets/7120000/2025-07", Token);
        var delete = await _client.DeleteAsync("/api/v1/ships/SHIP01/budgets/7120000/2025-07", Token);

        Assert.Equal(HttpStatusCode.OK, get.StatusCode);
        Assert.Equal(1500.5m, (await get.Content.ReadFromJsonAsync<JsonElement>(Token)).GetProperty("value").GetDecimal());
        Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);
        await _factory.Budgets.Received(1).DeleteAsync(JulyBudget, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Budget_list_binds_every_option()
    {
        _factory.Budgets.ListAsync(
                "SHIP01",
                new BudgetListFilter(new DateOnly(2025, 7, 1), "7120000"),
                new PageRequest(2, 5),
                Arg.Any<CancellationToken>())
            .Returns(TestData.Page(TestData.Budget(1m)));

        var page = await _client.GetFromJsonAsync<JsonElement>(
            "/api/v1/ships/SHIP01/budgets?period=2025-07&accountNumber=7120000&pageNumber=2&pageSize=5", Token);

        Assert.Single(page.GetProperty("items").EnumerateArray());
    }

    [Fact]
    public async Task Budget_list_filters_are_optional()
    {
        _factory.Budgets.ListAsync(
                "SHIP01", new BudgetListFilter(null, null), new PageRequest(1, 20), Arg.Any<CancellationToken>())
            .Returns(TestData.Page(TestData.Budget(1m)));

        var page = await _client.GetFromJsonAsync<JsonElement>("/api/v1/ships/SHIP01/budgets", Token);

        Assert.Single(page.GetProperty("items").EnumerateArray());
    }

    [Theory]
    [InlineData("GET", "/71A0000/2025-07", "accountNumber")]
    [InlineData("GET", "/7120000/2025-13", "period")]
    [InlineData("DELETE", "/71A0000/2025-07", "accountNumber")]
    [InlineData("DELETE", "/7120000/July", "period")]
    [InlineData("GET", "?period=2025-7", "Period")]
    [InlineData("GET", "?accountNumber=71A", "AccountNumber")]
    [InlineData("GET", "?pageNumber=0", "PageNumber")]
    public async Task Invalid_budget_route_or_filter_returns_400(string method, string suffix, string field)
    {
        var response = await _client.SendAsync(
            new HttpRequestMessage(new HttpMethod(method), "/api/v1/ships/SHIP01/budgets" + suffix), Token);

        var errors = await ReadErrorsAsync(response);
        Assert.Contains(field, errors.EnumerateObject().Select(error => error.Name));
        Assert.Empty(_factory.Budgets.ReceivedCalls());
    }

    // Account transactions

    private const string Transactions = "/api/v1/ships/SHIP01/account-transactions";

    // One character more than the reference (50) and description (200) allow.
    private const string Text51 = "123456789012345678901234567890123456789012345678901";
    private const string Text201 =
        "12345678901234567890123456789012345678901234567890123456789012345678901234567890123456789012345678901234567890" +
        "1234567890123456789012345678901234567890123456789012345678901234567890123456789012345678901";

    [Fact]
    public async Task Posting_a_transaction_returns_201_with_its_location()
    {
        _factory.Transactions.CreateAsync(
                "SHIP01",
                new AccountTransactionInput { AccountNumber = "7120000", Period = new DateOnly(2025, 7, 1), Value = 2500m },
                Arg.Any<CancellationToken>())
            .Returns(TestData.Transaction(42));

        var response = await _client.PostAsync(
            Transactions, Json("""{"accountNumber":"7120000","period":"2025-07","value":2500}"""), Token);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.EndsWith("/api/v1/ships/SHIP01/account-transactions/42", response.Headers.Location?.ToString());
        var transaction = await response.Content.ReadFromJsonAsync<JsonElement>(Token);
        Assert.Equal(42, transaction.GetProperty("transactionId").GetInt64());
        Assert.Equal("2025-07", transaction.GetProperty("period").GetString());
        Assert.Equal(2500m, transaction.GetProperty("value").GetDecimal());
    }

    [Fact]
    public async Task Posting_a_transaction_passes_its_reference_and_description()
    {
        _factory.Transactions.CreateAsync(
                "SHIP01",
                new AccountTransactionInput
                {
                    AccountNumber = "7120000",
                    Period = new DateOnly(2025, 7, 1),
                    Value = 2500m,
                    Reference = "INV-2025-0713",
                    Description = "Crew award July",
                },
                Arg.Any<CancellationToken>())
            .Returns(TestData.Transaction(42, reference: "INV-2025-0713", description: "Crew award July"));

        var response = await _client.PostAsync(
            Transactions,
            Json("""{"accountNumber":"7120000","period":"2025-07","value":2500,"reference":" INV-2025-0713 ","description":"Crew award July"}"""),
            Token);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var transaction = await response.Content.ReadFromJsonAsync<JsonElement>(Token);
        Assert.Equal("INV-2025-0713", transaction.GetProperty("reference").GetString());
        Assert.Equal("Crew award July", transaction.GetProperty("description").GetString());
    }

    [Fact]
    public async Task Transaction_list_binds_every_option()
    {
        _factory.Transactions.ListAsync(
                "SHIP01",
                new AccountTransactionListFilter(new DateOnly(2025, 7, 1), "7120000", "INV-1"),
                new PageRequest(2, 5),
                Arg.Any<CancellationToken>())
            .Returns(TestData.Page(TestData.Transaction()));

        var page = await _client.GetFromJsonAsync<JsonElement>(
            $"{Transactions}?period=2025-07&accountNumber=7120000&reference=INV-1&pageNumber=2&pageSize=5", Token);

        Assert.Single(page.GetProperty("items").EnumerateArray());
    }

    [Fact]
    public async Task Transaction_list_filters_are_optional()
    {
        _factory.Transactions.ListAsync(
                "SHIP01", new AccountTransactionListFilter(null, null, null), new PageRequest(1, 20), Arg.Any<CancellationToken>())
            .Returns(TestData.Page(TestData.Transaction()));

        var page = await _client.GetFromJsonAsync<JsonElement>(Transactions, Token);

        Assert.Single(page.GetProperty("items").EnumerateArray());
    }

    [Fact]
    public async Task Getting_correcting_and_deleting_a_transaction_use_its_id()
    {
        _factory.Transactions.GetByIdAsync("SHIP01", 42, Arg.Any<CancellationToken>()).Returns(TestData.Transaction(42));
        _factory.Transactions.UpdateAsync(
                "SHIP01",
                42,
                new AccountTransactionInput { AccountNumber = "7135000", Period = new DateOnly(2025, 6, 1), Value = 2000m },
                Arg.Any<CancellationToken>())
            .Returns(TestData.Transaction(42, 2000m));

        var get = await _client.GetAsync($"{Transactions}/42", Token);
        var put = await _client.PutAsync(
            $"{Transactions}/42", Json("""{"accountNumber":"7135000","period":"2025-06","value":2000}"""), Token);
        var delete = await _client.DeleteAsync($"{Transactions}/42", Token);

        Assert.Equal(HttpStatusCode.OK, get.StatusCode);
        Assert.Equal(HttpStatusCode.OK, put.StatusCode);
        Assert.Equal(2000m, (await put.Content.ReadFromJsonAsync<JsonElement>(Token)).GetProperty("value").GetDecimal());
        Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);
        await _factory.Transactions.Received(1).DeleteAsync("SHIP01", 42, Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData("POST", "", "{}", "AccountNumber")]
    [InlineData("POST", "", """{"accountNumber":"7120000","value":1}""", "Period")]
    [InlineData("POST", "", """{"accountNumber":"7120000","period":"2025-07"}""", "Value")]
    [InlineData("POST", "", """{"accountNumber":"71A","period":"2025-07","value":1}""", "AccountNumber")]
    [InlineData("POST", "", """{"accountNumber":"7120000","period":"2025-07-01","value":1}""", "Period")]
    [InlineData("POST", "", """{"accountNumber":"7120000","period":"2025-07","value":-1}""", "Value")]
    [InlineData("POST", "", """{"accountNumber":"7120000","period":"2025-07","value":1.005}""", "Value")]
    [InlineData("POST", "", """{"accountNumber":"7120000","period":"2025-07","value":"abc"}""", "$.value")]
    [InlineData("POST", "", """{"accountNumber":"7120000","period":"2025-07","value":"2500"}""", "$.value")]
    [InlineData("POST", "", """{"accountNumber":"7120000","period":"2025-07","value":true}""", "$.value")]
    [InlineData("PUT", "/42", """{"accountNumber":"7120000","period":"2025-07","value":"2000"}""", "$.value")]
    [InlineData("PUT", "/42", """{"accountNumber":"7120000","period":"2025-07","value":[1]}""", "$.value")]
    [InlineData("PUT", "/42", """{"accountNumber":"7120000","period":"2025-13","value":1}""", "Period")]
    [InlineData("PUT", "/42", """{"period":"2025-07","value":1}""", "AccountNumber")]
    [InlineData("POST", "", $$"""{"accountNumber":"7120000","period":"2025-07","value":1,"reference":"{{Text51}}"}""", "Reference")]
    [InlineData("PUT", "/42", $$"""{"accountNumber":"7120000","period":"2025-07","value":1,"description":"{{Text201}}"}""", "Description")]
    public async Task Invalid_transaction_returns_400_naming_the_field(string method, string suffix, string body, string field)
    {
        var request = new HttpRequestMessage(new HttpMethod(method), Transactions + suffix) { Content = Json(body) };

        var response = await _client.SendAsync(request, Token);

        var errors = await ReadErrorsAsync(response);
        Assert.Contains(field, errors.EnumerateObject().Select(error => error.Name));
        Assert.Empty(_factory.Transactions.ReceivedCalls());
    }

    [Theory]
    [InlineData("?period=2025-7", "Period")]
    [InlineData("?accountNumber=71A", "AccountNumber")]
    [InlineData("?pageSize=101", "PageSize")]
    [InlineData("?reference=" + Text51, "Reference")]
    public async Task Invalid_transaction_list_options_return_400(string query, string field)
    {
        var response = await _client.GetAsync(Transactions + query, Token);

        var errors = await ReadErrorsAsync(response);
        Assert.Contains(field, errors.EnumerateObject().Select(error => error.Name));
        Assert.Empty(_factory.Transactions.ReceivedCalls());
    }

    [Theory]
    [InlineData("GET")]
    [InlineData("DELETE")]
    public async Task A_transaction_id_that_is_not_a_number_is_not_found(string method)
    {
        var response = await _client.SendAsync(new HttpRequestMessage(new HttpMethod(method), $"{Transactions}/abc"), Token);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Empty(_factory.Transactions.ReceivedCalls());
    }

    [Fact]
    public async Task A_budget_with_trailing_zeros_is_accepted()
    {
        _factory.Budgets.SetAsync(JulyBudget, 1.5m, Arg.Any<CancellationToken>())
            .Returns(new BudgetSetResult(TestData.Budget(1.5m), Created: true));

        var response = await _client.PutAsync(
            "/api/v1/ships/SHIP01/budgets/7120000/2025-07", Json("""{"value":1.500}"""), Token);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    // Financial reports

    [Fact]
    public async Task Report_keeps_null_and_zero_distinct()
    {
        _factory.Reports.GetDetailAsync("SHIP01", new DateOnly(2025, 7, 1), Arg.Any<CancellationToken>())
            .Returns(TestData.Report());

        var report = await _client.GetFromJsonAsync<JsonElement>(
            "/api/v1/ships/SHIP01/financial-reports/detail?period=2025-07", Token);

        var line = Assert.Single(report.GetProperty("lines").EnumerateArray());
        Assert.Equal(JsonValueKind.Null, line.GetProperty("periodActual").ValueKind);
        Assert.Equal(0m, line.GetProperty("periodBudget").GetDecimal());
        Assert.Equal(10.50m, line.GetProperty("ytdActual").GetDecimal());
        Assert.Equal(JsonValueKind.Null, line.GetProperty("periodVariancePercent").ValueKind);
    }

    [Fact]
    public async Task Report_returns_totals_and_variance_percentages()
    {
        _factory.Reports.GetSummaryAsync("SHIP01", new DateOnly(2025, 7, 1), Arg.Any<CancellationToken>())
            .Returns(TestData.Report());

        var report = await _client.GetFromJsonAsync<JsonElement>(
            "/api/v1/ships/SHIP01/financial-reports/summary?period=2025-07", Token);

        var totals = report.GetProperty("totals");
        Assert.Equal(1200m, totals.GetProperty("periodActual").GetDecimal());
        Assert.Equal(100m, totals.GetProperty("periodVariance").GetDecimal());

        // Passed through as calculated, not rounded.
        Assert.Equal("9.090909", totals.GetProperty("periodVariancePercent").GetRawText());
        Assert.Equal(JsonValueKind.Null, totals.GetProperty("ytdVariancePercent").ValueKind);
    }

    [Fact]
    public async Task Swagger_explains_the_variance_sign_and_the_totals()
    {
        using var client = _factory.CreateClient();

        var text = await client.GetStringAsync("/swagger/v1/swagger.json", Token);

        Assert.Contains("Positive means spending above budget", text);
        Assert.Contains("use totals, not the sum of the lines", text);
    }

    [Theory]
    [InlineData("detail", "")]
    [InlineData("detail", "?period=")]
    [InlineData("detail", "?period=2025-13")]
    [InlineData("summary", "?period=July")]
    [InlineData("summary", "?period=2025-07-01")]
    public async Task Invalid_period_returns_400(string report, string query)
    {
        var response = await _client.GetAsync($"/api/v1/ships/SHIP01/financial-reports/{report}{query}", Token);

        var errors = await ReadErrorsAsync(response);
        Assert.Contains("Period", errors.EnumerateObject().Select(error => error.Name));
    }

    // Errors

    public static TheoryData<Exception, HttpStatusCode, string> ExpectedErrors => new()
    {
        { new InvalidInputException("Bad value."), HttpStatusCode.BadRequest, "Bad value." },
        { new NotFoundException("Ship was not found."), HttpStatusCode.NotFound, "Ship was not found." },
        { new ConflictException("Ship is inactive."), HttpStatusCode.Conflict, "Ship is inactive." },
        {
            new DatabaseUnavailableException(new InvalidOperationException("server=secret")),
            HttpStatusCode.ServiceUnavailable,
            "The database is temporarily unavailable."
        },
        {
            new InvalidOperationException("secret detail"),
            HttpStatusCode.InternalServerError,
            "An unexpected error occurred."
        },
    };

    [Theory(DisableDiscoveryEnumeration = true)]
    [MemberData(nameof(ExpectedErrors))]
    public async Task Failures_become_problem_details(Exception exception, HttpStatusCode status, string detail)
    {
        _factory.Ships.GetByCodeAsync("SHIP01", Arg.Any<CancellationToken>()).ThrowsAsync(exception);

        var response = await _client.GetAsync("/api/v1/ships/SHIP01", Token);
        var text = await response.Content.ReadAsStringAsync(Token);
        var problem = JsonDocument.Parse(text).RootElement;

        Assert.Equal(status, response.StatusCode);
        Assert.Equal(ProblemJson, response.Content.Headers.ContentType?.MediaType);
        Assert.Equal((int)status, problem.GetProperty("status").GetInt32());
        Assert.Equal(detail, problem.GetProperty("detail").GetString());
        Assert.False(string.IsNullOrEmpty(problem.GetProperty("traceId").GetString()));
        Assert.DoesNotContain("secret", text);
        Assert.DoesNotContain("   at ", text);
    }

    [Theory]
    [InlineData("GET", "/api/v1/nothing", HttpStatusCode.NotFound)]
    [InlineData("GET", "/api/v1/users/abc", HttpStatusCode.NotFound)]
    [InlineData("DELETE", "/api/v1/ships", HttpStatusCode.MethodNotAllowed)]
    public async Task Unmatched_routes_return_problem_details(string method, string path, HttpStatusCode expected)
    {
        var response = await _client.SendAsync(new HttpRequestMessage(new HttpMethod(method), path), Token);

        Assert.Equal(expected, response.StatusCode);
        Assert.Equal(ProblemJson, response.Content.Headers.ContentType?.MediaType);
    }

    // Caching

    [Theory]
    [InlineData("/api/v1/roles")]
    [InlineData("/api/v1/ships/SHIP01")]
    [InlineData("/api/v1/ships/SHIP01/financial-reports/detail?period=2025-07")]
    [InlineData("/api/v1/ships/BAD-CODE")]
    [InlineData("/api/v1/nothing")]
    public async Task Responses_are_not_stored(string path)
    {
        _factory.Roles.ListAsync(Arg.Any<CancellationToken>()).Returns([]);
        _factory.Ships.GetByCodeAsync("SHIP01", Arg.Any<CancellationToken>()).Returns(TestData.Ship());
        _factory.Reports.GetDetailAsync("SHIP01", new DateOnly(2025, 7, 1), Arg.Any<CancellationToken>())
            .Returns(TestData.Report());

        var response = await _client.GetAsync(path, Token);

        Assert.True(response.Headers.CacheControl?.NoStore, $"{(int)response.StatusCode} {path}");
    }

    [Fact]
    public async Task Failures_are_not_stored()
    {
        _factory.Ships.GetByCodeAsync("SHIP01", Arg.Any<CancellationToken>())
            .ThrowsAsync(new InvalidOperationException());

        var response = await _client.GetAsync("/api/v1/ships/SHIP01", Token);

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.True(response.Headers.CacheControl?.NoStore);
    }

    [Theory]
    [InlineData("/api/v1/ships")]
    [InlineData("/api/v1/roles")]
    [InlineData("/swagger/v1/swagger.json")]
    public async Task Responses_without_a_key_are_not_stored(string path)
    {
        using var client = _factory.CreateClient();

        var response = await client.GetAsync(path, Token);

        Assert.True(response.Headers.CacheControl?.NoStore, $"{(int)response.StatusCode} {path}");
    }

    [Fact]
    public async Task Health_is_public_and_reports_an_unreachable_database()
    {
        using var factory = _factory.WithWebHostBuilder(builder => builder.UseSetting(
            "ConnectionStrings:ShipManagement",
            "Server=127.0.0.1,1;Database=none;User Id=none;Password=none;Connect Timeout=1;Encrypt=false"));
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/health", Token);

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
    }

    private static StringContent Json(string body) => new(body, Encoding.UTF8, "application/json");

    private static async Task<JsonElement> ReadErrorsAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(ProblemJson, response.Content.Headers.ContentType?.MediaType);

        var problem = await response.Content.ReadFromJsonAsync<JsonElement>(Token);
        return problem.GetProperty("errors");
    }
}
