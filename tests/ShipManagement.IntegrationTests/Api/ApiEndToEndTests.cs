using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Logging;
using ShipManagement.IntegrationTests.Support;

namespace ShipManagement.IntegrationTests.Api;

/// <summary>HTTP request to SQL Server and back, with nothing substituted.</summary>
public sealed class ApiEndToEndTests : IDisposable
{
    private const string ApiKey = "integration-test-api-key";

    private readonly DatabaseFixture _database;
    private readonly WebApplicationFactory<Program> _factory;
    private readonly HttpClient _client;

    public ApiEndToEndTests(DatabaseFixture database)
    {
        _database = database;
        _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Testing");
            builder.UseSetting("Authentication:ApiKey", ApiKey);
            builder.UseSetting("ConnectionStrings:ShipManagement", database.ConnectionString);
            builder.ConfigureLogging(logging => logging.ClearProviders());
        });
        _client = _factory.CreateClient();
        _client.DefaultRequestHeaders.Add("X-Api-Key", ApiKey);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
    }

    [Fact]
    public async Task A_user_can_be_created_and_given_ships()
    {
        var created = await _client.PostAsJsonAsync("/api/v1/users", new { name = " Ana Ruiz ", roleId = 2 }, Token);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);

        var user = await _client.GetFromJsonAsync<JsonElement>(created.Headers.Location, Token);
        Assert.Equal("Ana Ruiz", user.GetProperty("fullName").GetString());
        Assert.Equal(2, user.GetProperty("roleId").GetInt32());
        Assert.Equal("Fleet Manager", user.GetProperty("roleName").GetString());

        var ships = $"/api/v1/users/{user.GetProperty("userId").GetInt32()}/ships";
        Assert.Equal(HttpStatusCode.Created, (await _client.PutAsync($"{ships}/ship02", null, Token)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await _client.PutAsync($"{ships}/SHIP02", null, Token)).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await _client.PutAsync($"{ships}/SHIP01", null, Token)).StatusCode);
        Assert.Equal(["SHIP01", "SHIP02"], await ShipCodesAsync(ships));

        Assert.Equal(HttpStatusCode.NoContent, (await _client.DeleteAsync($"{ships}/SHIP01", Token)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _client.DeleteAsync($"{ships}/SHIP01", Token)).StatusCode);
        Assert.Equal(["SHIP02"], await ShipCodesAsync(ships));
    }

    [Fact]
    public async Task Assigned_ships_are_filtered_by_status()
    {
        // The sample administrator is assigned to every sample ship, two of which are inactive.
        string[] all = ["SHIP01", "SHIP02", "SHIP03", "SHIP04", "SHIP05", "SHIP06"];
        Assert.Equal(all, await ShipCodesAsync("/api/v1/users/1/ships"));
        Assert.Equal(all, await ShipCodesAsync("/api/v1/users/1/ships?status=All"));
        Assert.Equal(["SHIP01", "SHIP02", "SHIP03", "SHIP04"], await ShipCodesAsync("/api/v1/users/1/ships?status=Active"));
        Assert.Equal(["SHIP05", "SHIP06"], await ShipCodesAsync("/api/v1/users/1/ships?status=Inactive"));
    }

    [Fact]
    public async Task A_ship_can_be_created_once()
    {
        var code = DatabaseFixture.UniqueCode("E").ToLowerInvariant();
        var body = new { code, name = "Argo", fiscalYear = "0403" };

        var first = await _client.PostAsJsonAsync("/api/v1/ships", body, Token);
        var second = await _client.PostAsJsonAsync("/api/v1/ships", body, Token);
        var ship = await _client.GetFromJsonAsync<JsonElement>(first.Headers.Location, Token);

        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
        Assert.Equal(code.ToUpperInvariant(), ship.GetProperty("shipCode").GetString());
        Assert.Equal("Active", ship.GetProperty("status").GetString());
    }

    [Fact]
    public async Task Concurrent_requests_create_one_ship_and_one_assignment()
    {
        var code = DatabaseFixture.UniqueCode("E");
        var user = await _database.AddUserAsync();

        var creations = await Task.WhenAll(Enumerable.Range(0, 12).Select(_ =>
            _client.PostAsJsonAsync("/api/v1/ships", new { code, name = "Race", fiscalYear = "0112" }, Token)));
        var assignments = await Task.WhenAll(Enumerable.Range(0, 12).Select(_ =>
            _client.PutAsync($"/api/v1/users/{user}/ships/{code}", null, Token)));

        Assert.Single(creations, response => response.StatusCode == HttpStatusCode.Created);
        Assert.Equal(11, creations.Count(response => response.StatusCode == HttpStatusCode.Conflict));
        Assert.Single(assignments, response => response.StatusCode == HttpStatusCode.Created);
        Assert.Equal(11, assignments.Count(response => response.StatusCode == HttpStatusCode.NoContent));
    }

    [Fact]
    public async Task Crew_list_is_searched_sorted_and_paged()
    {
        var ship = await _database.AddShipAsync();
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        foreach (var name in new[] { "Charlie", "Alpha", "Bravo", "Delta" })
        {
            await _database.AddCrewAsync(ship, $"{today.AddDays(-5):yyyy-MM-dd}", $"{today.AddDays(60):yyyy-MM-dd}", firstName: name);
        }

        var page = await _client.GetFromJsonAsync<JsonElement>(
            $"/api/v1/ships/{ship}/crew?sortBy=firstName&sortDirection=desc&search=a&pageSize=2&pageNumber=1", Token);

        Assert.Equal(4, page.GetProperty("totalCount").GetInt32());
        Assert.Equal(2, page.GetProperty("totalPages").GetInt32());
        Assert.Equal(
            ["Delta", "Charlie"],
            page.GetProperty("items").EnumerateArray().Select(item => item.GetProperty("firstName").GetString()));
    }

    [Fact]
    public async Task Detail_and_summary_reports_are_returned()
    {
        var detail = await _client.GetFromJsonAsync<JsonElement>(
            "/api/v1/ships/ship01/financial-reports/detail?period=2025-07", Token);
        var summary = await _client.GetFromJsonAsync<JsonElement>(
            "/api/v1/ships/SHIP02/financial-reports/summary?period=2025-02", Token);

        var group = detail.GetProperty("lines").EnumerateArray()
            .Single(line => line.GetProperty("accountNumber").GetString() == "7100000");
        Assert.Equal(3300m, group.GetProperty("periodActual").GetDecimal());
        Assert.Equal(9600m, group.GetProperty("ytdBudget").GetDecimal());
        Assert.Equal("2024-04", summary.GetProperty("ytdFrom").GetString());
        Assert.All(
            summary.GetProperty("lines").EnumerateArray(),
            line => Assert.Equal("Parent", line.GetProperty("accountType").GetString()));
    }

    [Fact]
    public async Task A_budget_can_be_set_and_revised()
    {
        var ship = await _database.AddShipAsync();
        var budget = $"/api/v1/ships/{ship.ToLowerInvariant()}/budgets/7120000/2025-07";

        var created = await _client.PutAsJsonAsync(budget, new { value = 500 }, Token);
        var replaced = await _client.PutAsJsonAsync(budget, new { value = 800.25m }, Token);
        var repeated = await _client.PutAsJsonAsync(budget, new { value = 800.25m }, Token);

        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        Assert.Null(created.Headers.Location);
        Assert.Equal(HttpStatusCode.OK, replaced.StatusCode);
        Assert.Equal(HttpStatusCode.OK, repeated.StatusCode);

        var body = await replaced.Content.ReadFromJsonAsync<JsonElement>(Token);
        Assert.Equal(ship, body.GetProperty("shipCode").GetString());
        Assert.Equal("7120000", body.GetProperty("accountNumber").GetString());
        Assert.Equal("2025-07", body.GetProperty("period").GetString());
        Assert.Equal(800.25m, body.GetProperty("value").GetDecimal());

        var report = await _client.GetFromJsonAsync<JsonElement>(
            $"/api/v1/ships/{ship}/financial-reports/detail?period=2025-07", Token);
        var line = report.GetProperty("lines").EnumerateArray()
            .Single(line => line.GetProperty("accountNumber").GetString() == "7120000");
        Assert.Equal(800.25m, line.GetProperty("periodBudget").GetDecimal());
        Assert.Equal(1, await _database.ScalarAsync<int>(
            "SELECT COUNT(*) FROM dbo.BudgetsHistory WHERE ShipCode = @ship;", new { ship }));
    }

    // None of these writes anything, so SHIP01's sample budgets are untouched.
    [Theory]
    [InlineData("/api/v1/ships/NOPE/budgets/7120000/2025-07", HttpStatusCode.NotFound, "Ship was not found.")]
    [InlineData("/api/v1/ships/SHIP01/budgets/1234567/2025-07", HttpStatusCode.NotFound, "Account was not found.")]
    [InlineData("/api/v1/ships/SHIP01/budgets/7100000/2025-07", HttpStatusCode.BadRequest, "Amounts can only be posted to child accounts.")]
    public async Task Budgets_for_an_unknown_ship_or_account_or_a_parent_account_are_rejected(
        string path, HttpStatusCode expected, string detail)
    {
        var response = await _client.PutAsJsonAsync(path, new { value = 100 }, Token);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>(Token);

        Assert.Equal(expected, response.StatusCode);
        Assert.Equal(detail, problem.GetProperty("detail").GetString());
    }

    [Theory]
    [InlineData("GET", "/api/v1/users/999999", HttpStatusCode.NotFound)]
    [InlineData("GET", "/api/v1/users/999999/ships", HttpStatusCode.NotFound)]
    [InlineData("GET", "/api/v1/ships/NOPE", HttpStatusCode.NotFound)]
    [InlineData("GET", "/api/v1/ships/NOPE/crew", HttpStatusCode.NotFound)]
    [InlineData("GET", "/api/v1/ships/SHIP05/crew", HttpStatusCode.Conflict)]
    [InlineData("GET", "/api/v1/ships/NOPE/financial-reports/detail?period=2025-07", HttpStatusCode.NotFound)]
    [InlineData("GET", "/api/v1/ships/SHIP05/financial-reports/summary?period=2025-07", HttpStatusCode.Conflict)]
    [InlineData("PUT", "/api/v1/users/999999/ships/SHIP01", HttpStatusCode.NotFound)]
    [InlineData("PUT", "/api/v1/users/1/ships/NOPE", HttpStatusCode.NotFound)]
    [InlineData("PUT", "/api/v1/users/2/ships/SHIP05", HttpStatusCode.Conflict)]
    public async Task Errors_from_the_database_become_status_codes(string method, string path, HttpStatusCode expected)
    {
        var response = await _client.SendAsync(new HttpRequestMessage(new HttpMethod(method), path), Token);

        Assert.Equal(expected, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task An_unknown_role_is_a_bad_request()
    {
        var response = await _client.PostAsJsonAsync("/api/v1/users", new { name = "Ana", roleId = 200 }, Token);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>(Token);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("Role does not exist.", problem.GetProperty("detail").GetString());
    }

    // The payloads below try to drop a canary table that nothing references, so DROP TABLE would
    // succeed if the text were ever run as SQL. The tests connect as an administrator, so
    // permissions do not stop it: only validation and parameters do.

    [Theory]
    [InlineData("Jane'); DROP TABLE dbo.ApiInjectionCanary; --")]
    [InlineData("Jane; DROP TABLE dbo.ApiInjectionCanary")]
    [InlineData("' OR 1=1; DROP TABLE dbo.ApiInjectionCanary; --")]
    public async Task Sql_in_a_user_name_is_rejected_and_never_run(string name) =>
        await WithCanaryTableAsync(async () =>
        {
            var response = await _client.PostAsJsonAsync("/api/v1/users", new { name, roleId = 1 }, Token);

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        });

    [Fact]
    public async Task Sql_made_only_of_letters_is_stored_as_a_user_name_and_never_run() =>
        await WithCanaryTableAsync(async () =>
        {
            const string name = "DROP TABLE ApiInjectionCanary";

            var created = await _client.PostAsJsonAsync("/api/v1/users", new { name, roleId = 1 }, Token);
            var user = await _client.GetFromJsonAsync<JsonElement>(created.Headers.Location, Token);

            Assert.Equal(HttpStatusCode.Created, created.StatusCode);
            Assert.Equal(name, user.GetProperty("fullName").GetString());
        });

    [Theory]
    [InlineData("""{"name":"Jane","roleId":"1; DROP TABLE dbo.ApiInjectionCanary"}""")]
    [InlineData("""{"name":"Jane","roleId":"1); DROP TABLE dbo.ApiInjectionCanary; --"}""")]
    public async Task Sql_in_a_role_id_is_rejected_and_never_run(string body) =>
        await WithCanaryTableAsync(async () =>
        {
            using var content = new StringContent(body, System.Text.Encoding.UTF8, "application/json");
            var response = await _client.PostAsync("/api/v1/users", content, Token);

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        });

    [Theory]
    [InlineData("PUT", "; DROP TABLE dbo.ApiInjectionCanary")]
    [InlineData("PUT", "'); DROP TABLE dbo.ApiInjectionCanary; --")]
    [InlineData("PUT", "' OR 1=1; --")]
    [InlineData("DELETE", "; DROP TABLE dbo.ApiInjectionCanary")]
    [InlineData("DELETE", "'); DROP TABLE dbo.ApiInjectionCanary; --")]
    [InlineData("DELETE", "' OR 1=1; --")]
    public async Task Sql_in_a_ship_code_in_the_route_is_rejected_and_never_run(string method, string payload)
    {
        var (user, ship) = await AddAssignmentAsync();

        await WithCanaryTableAsync(async () =>
        {
            var path = $"/api/v1/users/{user}/ships/{Uri.EscapeDataString(ship + payload)}";
            var response = await _client.SendAsync(new HttpRequestMessage(new HttpMethod(method), path), Token);

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        });

        Assert.Equal([ship], await ShipCodesAsync($"/api/v1/users/{user}/ships"));
    }

    // A user id that is not a whole number does not match the {userId:int} route, so no code runs.
    [Theory]
    [InlineData("PUT", "; DROP TABLE dbo.ApiInjectionCanary")]
    [InlineData("PUT", " OR 1=1")]
    [InlineData("DELETE", "; DROP TABLE dbo.ApiInjectionCanary")]
    [InlineData("DELETE", " OR 1=1")]
    public async Task Sql_in_a_user_id_in_the_route_is_not_found_and_never_run(string method, string payload)
    {
        var (user, ship) = await AddAssignmentAsync();

        await WithCanaryTableAsync(async () =>
        {
            var path = $"/api/v1/users/{Uri.EscapeDataString(user + payload)}/ships/{ship}";
            var response = await _client.SendAsync(new HttpRequestMessage(new HttpMethod(method), path), Token);

            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        });

        Assert.Equal([ship], await ShipCodesAsync($"/api/v1/users/{user}/ships"));
    }

    [Fact]
    public async Task Roles_have_the_same_ids_in_every_environment()
    {
        var roles = await _client.GetFromJsonAsync<JsonElement>("/api/v1/roles", Token);

        Assert.Equal(
            [
                (5, "Accountant"),
                (1, "Administrator"),
                (4, "Crewing Officer"),
                (2, "Fleet Manager"),
                (3, "Technical Superintendent"),
            ],
            roles.EnumerateArray().Select(role =>
                (role.GetProperty("roleId").GetInt32(), role.GetProperty("roleName").GetString())));
    }

    [Fact]
    public async Task Users_are_paged()
    {
        var page = await _client.GetFromJsonAsync<JsonElement>("/api/v1/users?pageNumber=2&pageSize=2", Token);

        Assert.Equal([3, 4], page.GetProperty("items").EnumerateArray().Select(user => user.GetProperty("userId").GetInt32()));
        Assert.True(page.GetProperty("totalCount").GetInt32() >= 5);
    }

    [Fact]
    public async Task Health_is_ok_when_the_database_is_reachable() =>
        Assert.Equal(HttpStatusCode.OK, (await _client.GetAsync("/health", Token)).StatusCode);

    private async Task<(int User, string Ship)> AddAssignmentAsync()
    {
        var user = await _database.AddUserAsync();
        var ship = await _database.AddShipAsync();
        await _database.ExecuteAsync(
            "INSERT INTO dbo.UserShips (UserId, ShipCode) VALUES (@user, @ship);", new { user, ship });
        return (user, ship);
    }

    private async Task WithCanaryTableAsync(Func<Task> attack)
    {
        await _database.ExecuteAsync("CREATE TABLE dbo.ApiInjectionCanary (Id INT NOT NULL);");
        try
        {
            await attack();
            Assert.NotNull(await _database.ScalarAsync<int?>("SELECT OBJECT_ID('dbo.ApiInjectionCanary');"));
        }
        finally
        {
            await _database.ExecuteAsync("DROP TABLE IF EXISTS dbo.ApiInjectionCanary;");
        }
    }

    private async Task<List<string?>> ShipCodesAsync(string path)
    {
        var page = await _client.GetFromJsonAsync<JsonElement>(path, Token);
        return [.. page.GetProperty("items").EnumerateArray().Select(ship => ship.GetProperty("shipCode").GetString())];
    }
}
