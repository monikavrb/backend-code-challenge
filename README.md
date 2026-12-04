# Ship Management backend

SQL Server database and C# REST API for ships, crew and financial reporting.
The original brief is in [docs/CHALLENGE.md](docs/CHALLENGE.md) and the data model in [docs/ERD.md](docs/ERD.md).

## Quick start

### Docker

Needs Docker only.

```bash
cp .env.example .env        # then replace the values
docker compose up --build
```

Open <http://localhost:8080/swagger>, choose **Authorize** and enter the `API_KEY` from `.env`.
SQL Server is reachable from the host at `127.0.0.1,14333`. Use the IP address: `localhost` can try IPv6 first and time out.
Remove everything, including the data, with `docker compose down --volumes`.

### Local

Needs the .NET SDK 10 or later and SQL Server 2019 or later (Express is enough).

```bash
dotnet run --project src/ShipManagement.DbMigrator -- --seed
dotnet run --project src/ShipManagement.Api
```

Open <http://localhost:5080/swagger>. The development key is `local-development-key-only`.
The default server is `.\SQLEXPRESS` with Windows authentication. To use another one, set the same connection string in both places:

| For | Setting |
|---|---|
| Migrator | `--connection "<connection string>"` or `SHIP_DB_CONNECTION` |
| API | `ConnectionStrings__ShipManagement` |

Outside development the API key comes from `Authentication__ApiKey` (16 characters or more). The API does not start without it.

The scripts in `database/` can also be run by hand in folder and file order, for example in SSMS, against an empty database.

### Tests

```bash
dotnet test --solution ShipManagement.slnx
```

Integration tests need a SQL Server. They create a database named `ShipManagement_Test_<guid>` and drop it afterwards.
Set `TEST_SQL_CONNECTION` to use a server other than `.\SQLEXPRESS`. If the server cannot be reached the tests fail; they are never skipped.

## API

Every route except `/health` and Swagger needs an `X-Api-Key` header.

| Method | Route | Result |
|---|---|---|
| GET | `/api/v1/roles` | 200 |
| POST | `/api/v1/users` with `{ "name": "...", "roleId": 2 }` | 201 |
| GET | `/api/v1/users`, `/api/v1/users/{userId}` | 200 |
| POST | `/api/v1/ships` | 201 |
| GET | `/api/v1/ships?status=`, `/api/v1/ships/{shipCode}` | 200 |
| GET | `/api/v1/users/{userId}/ships?status=` | 200 |
| PUT | `/api/v1/users/{userId}/ships/{shipCode}` | 201, or 204 if already assigned |
| DELETE | `/api/v1/users/{userId}/ships/{shipCode}` | 204 |
| GET | `/api/v1/ships/{shipCode}/crew?pageNumber=&pageSize=&sortBy=&sortDirection=&search=` | 200 |
| GET | `/api/v1/ships/{shipCode}/financial-reports/detail?period=2025-07` | 200 |
| GET | `/api/v1/ships/{shipCode}/financial-reports/summary?period=2025-07` | 200 |
| PUT | `/api/v1/ships/{shipCode}/budgets/{accountNumber}/{period}` with `{ "value": 1000 }` | 201, or 200 if it replaced the budget |
| GET | `/api/v1/ships/{shipCode}/budgets?period=&accountNumber=&pageNumber=&pageSize=`, `.../budgets/{accountNumber}/{period}` | 200 |
| DELETE | `/api/v1/ships/{shipCode}/budgets/{accountNumber}/{period}` | 204 |
| POST | `/api/v1/ships/{shipCode}/account-transactions` with `{ "accountNumber": "7120000", "period": "2025-07", "value": 2500 }` | 201 |
| GET | `/api/v1/ships/{shipCode}/account-transactions?period=&accountNumber=&pageNumber=&pageSize=`, `.../account-transactions/{transactionId}` | 200 |
| PUT | `/api/v1/ships/{shipCode}/account-transactions/{transactionId}` with the same body as POST | 200 |
| DELETE | `/api/v1/ships/{shipCode}/account-transactions/{transactionId}` | 204 |
| GET | `/health` | 200 or 503 |

Lists are paged (20 by default, 100 at most). Ship lists show every status unless `status=Active` or `status=Inactive` is given.

A budget is set for one child account and month, for example `PUT /api/v1/ships/SHIP01/budgets/7120000/2025-07`. Sending it again replaces the value, and the old value is kept in the budget history. The value must be zero or more with at most two decimal places; more places are rejected, not rounded. A budget entered by mistake is removed with `DELETE`, which is not the same as setting it to 0: the report then shows no budget (`null`) instead of a budget of 0, and the deleted value stays in the history. Budgets can be set, listed and read for inactive ships, although those ships cannot be reported.

Actuals are account transactions, and a month can hold several for the same account; the reports add them up. A wrong transaction is corrected with `PUT` (its account, period and value are replaced) or removed with `DELETE`. Either way only that transaction changes, and its previous version is kept in the transaction history. A transaction cannot be moved to another ship: delete it and post it again. Values follow the same rules as budgets, and inactive ships are accepted.

Errors are [problem details](https://www.rfc-editor.org/rfc/rfc9457) with a `traceId`:

| Status | Meaning |
|---|---|
| 400 | Invalid input; the fields are listed |
| 401 | API key missing or wrong |
| 404 | Not found |
| 409 | Duplicate ship code, or the ship is inactive |
| 503 | Database unavailable |
| 500 | Unexpected error; details go to the log, not to the caller |

## Design

### Structure

```
database/   schema, functions, procedures, security, reference and sample data
src/
  ShipManagement.Api             controllers, authentication, errors, Swagger
  ShipManagement.Core            models, validation, services, repository interfaces
  ShipManagement.Infrastructure  repositories that call stored procedures
  ShipManagement.DbMigrator      deploys database/ (local, Docker, CI and tests)
tests/
  ShipManagement.UnitTests         no database
  ShipManagement.IntegrationTests  real SQL Server
```

### Stored procedures only, enforced by the database

- All application access goes through one class, [StoredProcedureExecutor](src/ShipManagement.Infrastructure/Data/StoredProcedureExecutor.cs), which only issues stored procedure calls.
- Application procedures live in the `api` schema. The role `ship_api_executor` has `EXECUTE` on that schema and no rights on tables. A test proves that direct table access is denied.
- In Docker the API connects with a login in that role. For local development with Windows authentication it uses your own account.

### No SQL injection surface

There is no dynamic SQL in the application procedures. The crew list sorts through `CASE` expressions over a fixed list of columns.
Search text is always a parameter and its `LIKE` wildcards are escaped.
Parameters that must match a fixed list are declared wider than any valid value, because SQL Server silently truncates input and could otherwise turn a bad value into a valid one.
Ship codes, account numbers, user and ship names and account descriptions have one character to spare in every `api` procedure for the same reason, so a value that is too long is rejected instead of cut short. They are measured before they are trimmed, so a value cut short cannot pass once trimmed.

### Database decisions

| Decision | Reason |
|---|---|
| `ShipCode`, `CrewMemberId` and `AccountNumber` are primary keys | The brief treats these codes as identity |
| Ranks, roles and nationalities are tables | They can grow. Procedures also return, sort and search by rank name, and seniority order is data |
| Role and rank ids are fixed in the reference data, not `IDENTITY` | Clients list roles with `GET /api/v1/roles` and send the id. Fixed ids are the same in every environment, and renaming a role or rank does not break clients. Ids are never changed or reused |
| Ship status and account type are CHECK constraints | They are fixed sets that the logic depends on |
| Rank is on both the crew member and the service row | Current rank and rank served are different facts; see interpretation 10 |
| Crew status is calculated, not stored | It changes with the date |
| `AccountPeriod` is a `DATE` limited to the first of a month | Fiscal ranges become simple comparisons and a month has one representation |
| Amounts are `NOT NULL` and not negative | Missing data is the absence of a row, so there is one way to say "unknown" |
| One budget per ship, account and month; transactions are entry lists | Setting a budget again replaces it, so a revised budget is never added to the original. A month's actual is the sum of its transactions |
| Budget and transaction history is kept | `dbo.Budgets` and `dbo.AccountTransactions` are system-versioned temporal tables. Replaced, corrected and deleted rows stay in `dbo.BudgetsHistory` and `dbo.AccountTransactionsHistory` with the time they applied, so the original budget, or a figure as it stood when a report was sent, can still be found |
| Transactions are corrected in place, not reversed | Actuals may not be negative, so a negative reversing entry is not possible. The history keeps the audit trail instead |
| Postings to child accounts only, and accounts placed under parent accounts only, checked by the procedures that write them | All writes go through the `api` procedures, so the tables need no extra type columns; see the [ERD](docs/ERD.md) |

Functions hold the reusable rules: age, crew status, fiscal year start, variance and variance %, account roll-up and the report itself.

### Scalability

- The API is stateless, so it can run as several instances. All calls are asynchronous and cancellable.
- A filtered index covers open service rows per ship. Covering indexes serve the report's ship and period range.
- Roll-ups are calculated when requested. If volumes grew, monthly totals per ship and account could be stored without changing the API.
- Every response is sent with `Cache-Control: no-store`. The API key travels in a custom header that shared caches do not treat as private, so a proxy could otherwise store a response and serve it to a caller without a key. No endpoint is exempt, because any entity may change at any time.
- Duplicate ships and repeated assignments are handled by constraints and locking, and tested with concurrent requests.

## Interpretations

The brief leaves some points open. These are the choices made.

1. **Status between 1 and 30 days past the end of contract.** Not defined by the brief. Treated as Onboard, because the person is still on the ship.
2. **Order of the status rules.** Signed Off, then Planned, then Relief Due (31 days or more), then Onboard.
3. **Sample crew dates.** CREW001 and CREW002 ended their contracts in July 2025, so today they are Relief Due. The brief's example shows them as Onboard.
4. **Report example.** The example's parent row shows a year-to-date budget of 9900, but its children add up to 9600 (3300 + 6300). Its July budget is blank where the children give 3300, and the AWARDS row has one column too many. This solution returns the calculated values. SHIP01 in July 2025 reproduces the example for account 7100000.
5. **Account 7100000.** The brief calls it a child of 7000000, but its example gives it children of its own. It is therefore a parent account. Account 7000000 is a root.
6. **"Non-zero records only".** An account is shown when any period or year-to-date value is not zero. Filtering on the period alone would hide accounts and stop children adding up to their parent.
7. **NULL and zero.** Values are NULL when nothing was recorded and 0 when zero was recorded. A variance treats one missing side as zero and is NULL only when both are missing.
   **Variance sign and percentage.** Variance is actual minus budget, as the brief defines it. Every account is an expense, so a positive variance means spending above budget (unfavourable) and a negative one spending below budget. The report also gives each variance as a percentage of its budget (`4.545454` means 4.545454 %). The backend does not round it: rounding for display is left to the client. SQL Server's decimal division stops at six decimal places for these amounts, so that is the precision returned. The percentage is NULL when there is no budget or the budget is 0, because there is nothing to compare with.
8. **Detail and summary.** Detail lists every account. Summary lists every account of type `Parent` at every level, not only the root accounts. In the sample chart of accounts that is the root 7000000 plus its parent accounts 7100000 to 7600000. A summary with only the root would hold one line, so the parent accounts under it are kept. The summary leaves out only child accounts, the accounts that budgets and transactions are posted to. The two reports have the same columns and values, so every summary row equals the same row in the detail report. The non-zero rule (6) applies to both.
   **Totals.** The lines nest: a parent line already includes everything below it, so adding up the lines of either report counts amounts more than once. Both reports therefore carry `totals` in their header: period and year-to-date actual, budget, variance and variance %, adding up the root accounts only. With more than one root account, the totals are the grand total.
9. **Rank per ship.** "Typically one" per rank is not enforced, since a ship normally has several able seamen.
10. **Where rank belongs.** The brief's text lists rank as a personal detail, but its sample tables put it on the service history. Both are stored. `CrewMembers.CurrentRankId` is the rank a person holds, with or without a contract. `CrewServiceHistory.RankId` is the rank served on a contract, and everything about a ship, including the crew list, uses it. A promotion changes only the current rank, so past contracts keep the rank that was served. The two may differ, for example when a planned contract is at a higher rank, so nothing forces them to match.
11. **Inactive ships.** "Only active ships should be considered in operational queries and reports" is read as applying to crew lists, financial reports and new assignments, which return 409 for an inactive ship. Ship lists, including a user's assigned ships, are for managing data, so they show every status by default and each ship carries its `status`. `status=Active` gives the operational view.
12. **Search.** One term is compared with every column except Status. Dates match partly (`05 Apr`, `2025-04`). Age matches exactly.
13. **Dates.** "Today" is the UTC date. `Crew_ListByShip` accepts `@AsOfDate` for tests; the API does not expose it.
14. **Ship codes and crew member ids.** The brief gives no format. Its samples (`SHIP01`, `CREW001`) are short codes of letters and digits, so both are limited to 1 to 10 letters or digits. This also keeps ship codes safe in URLs such as `/api/v1/ships/SHIP01`.
15. **The brief's repeated budget row.** SHIP01, account 7135000, January 2025 is listed twice, with 0 and 1000. A month has one budget, so the second row is read as a revision: 1000 is the budget and 0 is in the history. The reports show 1000, the same as adding the rows up.

## Sample data

Six ships, 178 crew members and four ships with budgets and actuals. Values are calculated and never random.

- The four accounts and the rows given in the brief are included unchanged, except that the brief's repeated January budget is stored as a revision (interpretation 15). The other accounts are illustrative and are not taken from the referenced chart of accounts.
- Crew dates are relative to the day of seeding, so all four statuses appear. They do not move afterwards: people who are Onboard become Relief Due as time passes. Reseed by dropping the database and running the migrator again.
- Ranks include promoted officers whose earlier contracts keep a lower rank, planned contracts at a higher rank, and two people without a contract.
- Ships whose fiscal year starts before January 2024 have earlier periods too, so year-to-date is complete from January 2024.
- Two transaction corrections show the history: a SHIP02 invoice keyed as 12,500.00 and corrected to 1,250.00, and a SHIP03 invoice posted twice with the copy deleted.

## Known limits

- Not tested on Azure SQL Database. The scripts avoid features it lacks. `APP_DB_LOGIN` creates a server login, which Azure SQL handles differently.
- The API key identifies an application, not a person, so there is no per-user authorisation. Ship assignments are data and do not restrict access.
- HTTPS is expected to be provided by a reverse proxy or hosting platform.
- `CurrentRankId` does not change by itself when a contract at a new rank begins; the promotion has to be recorded. No endpoint writes crew data yet.
- The database does not prevent one person from having overlapping contracts on two ships.
- **No period lock (month-end close).** Budgets and transactions of any month, including one already reported, can still be changed, so a report run again later may differ from the copy that was sent. The brief does not ask for a lock, so none is built. The history tables record every change and when it was made, so a late change can be found, and `FOR SYSTEM_TIME AS OF` shows the figures as they stood on a given date. Building one would take a table of closed months per ship, a check in every budget and transaction procedure that returns 409 for a closed month (both months, for a correction that moves a transaction), and endpoints to close and reopen a month. Since actuals cannot be negative, a closed month could not be corrected by a reversing entry in a later month; it would have to be reopened.
- The history records when a budget or transaction changed, not who changed it, because the API key does not identify a person.
- Transactions carry no reference or description, so a mis-posted invoice is found by ship, month, account and amount.
