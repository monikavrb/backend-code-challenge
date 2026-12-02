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
        varchar(10) ParentAccountNumber FK "nullable"
        varchar(6) ParentAccountType FK "computed, always Parent"
    }
    Budgets {
        bigint BudgetId PK
        varchar(10) ShipCode FK
        varchar(10) AccountNumber FK
        varchar(6) AccountType FK "computed, always Child"
        date AccountPeriod "first day of the month"
        decimal(18_2) BudgetValue "zero or more"
    }
    AccountTransactions {
        bigint TransactionId PK
        varchar(10) ShipCode FK
        varchar(10) AccountNumber FK
        varchar(6) AccountType FK "computed, always Child"
        date AccountPeriod "first day of the month"
        decimal(18_2) ActualValue "zero or more"
    }
```

`decimal(18_2)` stands for `DECIMAL(18, 2)`; Mermaid does not allow a comma in a type name.

The two computed type columns let ordinary foreign keys enforce two rules without triggers:

- `Budgets` and `AccountTransactions` can only reference an account whose type is `Child`.
- `ParentAccountNumber` can only reference an account whose type is `Parent`.
