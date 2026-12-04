# Entity relationship diagram

```mermaid
erDiagram
    Roles ||--o{ Users : "is held by"
    Users ||--o{ UserShips : "is assigned"
    Ships ||--o{ UserShips : "is assigned to"
    Nationalities ||--o{ CrewMembers : "describes"
    CrewMembers ||--o{ CrewServiceHistory : "serves in"
    Ranks ||--o{ CrewMembers : "is currently held by"
    Ranks ||--o{ CrewServiceHistory : "is served in"
    Ships ||--o{ CrewServiceHistory : "employs"
    ChartOfAccounts |o--o{ ChartOfAccounts : "is parent of"
    Ships ||--o{ Budgets : "plans"
    ChartOfAccounts ||--o{ Budgets : "is budgeted in"
    Ships ||--o{ AccountTransactions : "records"
    ChartOfAccounts ||--o{ AccountTransactions : "is posted in"

    Roles {
        tinyint RoleId PK
        nvarchar(50) RoleName UK
    }
    Users {
        int UserId PK
        nvarchar(100) FullName
        tinyint RoleId FK
        datetime2 CreatedAtUtc
    }
    Ships {
        varchar(10) ShipCode PK
        nvarchar(100) ShipName
        char(4) FiscalYearCode "start and end month, e.g. 0403"
        varchar(8) Status "Active or Inactive"
        datetime2 CreatedAtUtc
    }
    UserShips {
        int UserId PK, FK
        varchar(10) ShipCode PK, FK
        datetime2 AssignedAtUtc
    }
    Nationalities {
        smallint NationalityId PK
        nvarchar(60) NationalityName UK
    }
    Ranks {
        smallint RankId PK
        nvarchar(50) RankName UK
        smallint SeniorityOrder UK
    }
    CrewMembers {
        varchar(10) CrewMemberId PK
        nvarchar(50) FirstName
        nvarchar(50) LastName
        date BirthDate
        smallint NationalityId FK
        smallint CurrentRankId FK "rank held in general"
    }
    CrewServiceHistory {
        int ServiceHistoryId PK
        varchar(10) CrewMemberId FK, UK "unique with ShipCode and SignOnDate"
        smallint RankId FK "rank served on this contract"
        varchar(10) ShipCode FK, UK
        date SignOnDate UK
        date SignOffDate "nullable"
        date EndOfContractDate
    }
    ChartOfAccounts {
        varchar(10) AccountNumber PK
        nvarchar(150) AccountDescription
        varchar(6) AccountType "Parent or Child"
        varchar(10) ParentAccountNumber FK "nullable, parent account"
    }
    Budgets {
        varchar(10) ShipCode PK, FK
        date AccountPeriod PK "first day of the month"
        varchar(10) AccountNumber PK, FK "child account"
        decimal(18_2) BudgetValue "zero or more"
        datetime2 ValidFrom "hidden, system time"
        datetime2 ValidTo "hidden, system time"
    }
    AccountTransactions {
        bigint TransactionId PK
        varchar(10) ShipCode FK
        varchar(10) AccountNumber FK "child account"
        date AccountPeriod "first day of the month"
        decimal(18_2) ActualValue "zero or more"
        nvarchar(50) Reference "nullable, for example an invoice number"
        nvarchar(200) Description "nullable"
        datetime2 ValidFrom "hidden, system time"
        datetime2 ValidTo "hidden, system time"
    }
```

`decimal(18_2)` stands for `DECIMAL(18, 2)`; Mermaid does not allow a comma in a type name.

Two account-type rules are checked by the `api` procedures that write, not by the tables:

- `ParentAccountNumber` can only reference an account whose type is `Parent`, so a child never has children. Checked by `api.ChartOfAccount_Create`.
- `Budgets` and `AccountTransactions` can only be posted to an account whose type is `Child`. Checked by `api.Budget_Set`, `api.AccountTransaction_Create` and `api.AccountTransaction_Update`.

The foreign keys only check that the referenced account exists. That is enough because the application can only write through the `api` procedures. Direct SQL against the tables, such as the sample data scripts, is not checked.

A ship has one budget per account and month, so the primary key is the ship, period and account. `api.Budget_Set` creates the budget or replaces its value, and `api.Budget_Delete` removes it, so the reports show it as missing (NULL) rather than 0.

`AccountTransactions` is an entry list: a month can hold several transactions for the same account, each with its own `TransactionId`, and the reports add them up. `api.AccountTransaction_Update` corrects the account, period, value, reference and description of one transaction and `api.AccountTransaction_Delete` removes one; the others in the month are not touched. `Reference` and `Description` are optional and never blank (a CHECK constraint); a reference is not unique, since one invoice can be split over several accounts. A filtered index on ship and reference serves the list's reference filter.

Both tables are system-versioned temporal tables. SQL Server copies every replaced, corrected or deleted row to `dbo.BudgetsHistory` or `dbo.AccountTransactionsHistory`, with the same columns. `ValidFrom` and `ValidTo` are filled in by SQL Server and record, in UTC, when each version applied. They are `HIDDEN`, so `SELECT *` and the API do not return them. The history tables are not drawn above.
