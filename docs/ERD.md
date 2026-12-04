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
    }
```

`decimal(18_2)` stands for `DECIMAL(18, 2)`; Mermaid does not allow a comma in a type name.

Two account-type rules are checked by the `api` insert procedures, not by the tables:

- `ParentAccountNumber` can only reference an account whose type is `Parent`, so a child never has children. Checked by `api.ChartOfAccount_Create`.
- `Budgets` and `AccountTransactions` can only be posted to an account whose type is `Child`. Checked by `api.Budget_Set` and `api.AccountTransaction_Create`.

The foreign keys only check that the referenced account exists. That is enough because the application can only write through the `api` procedures. Direct SQL against the tables, such as the sample data scripts, is not checked.

A ship has one budget per account and month, so the primary key is the ship, period and account. `api.Budget_Set` creates the budget or replaces its value. `Budgets` is a system-versioned temporal table: SQL Server copies every replaced or deleted row to `dbo.BudgetsHistory`, with the same columns, and `ValidFrom`/`ValidTo` record when each value applied. The history table is not drawn above. `AccountTransactions` stays an entry list, because a month can have several transactions.
