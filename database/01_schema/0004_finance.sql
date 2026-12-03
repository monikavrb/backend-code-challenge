SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

-- A parent account must be of type 'Parent', so a child can never own other accounts.
-- The foreign key only proves the parent exists; the api insert procedure checks its
-- type (see 03_procedures/0008_chart_of_accounts.sql).
CREATE TABLE dbo.ChartOfAccounts
(
    AccountNumber       VARCHAR(10)   NOT NULL,
    AccountDescription  NVARCHAR(150) NOT NULL,
    AccountType         VARCHAR(6)    NOT NULL,
    ParentAccountNumber VARCHAR(10)   NULL,

    CONSTRAINT PK_ChartOfAccounts PRIMARY KEY CLUSTERED (AccountNumber),
    CONSTRAINT FK_ChartOfAccounts_Parent
        FOREIGN KEY (ParentAccountNumber) REFERENCES dbo.ChartOfAccounts (AccountNumber),
    CONSTRAINT CK_ChartOfAccounts_AccountNumber CHECK (LEN(AccountNumber) > 0 AND AccountNumber COLLATE Latin1_General_BIN2 NOT LIKE '%[^0-9]%'),
    CONSTRAINT CK_ChartOfAccounts_Description_NotBlank CHECK (LEN(TRIM(AccountDescription)) > 0),
    CONSTRAINT CK_ChartOfAccounts_AccountType CHECK (AccountType IN ('Parent', 'Child')),
    CONSTRAINT CK_ChartOfAccounts_NotOwnParent CHECK (ParentAccountNumber <> AccountNumber),
    CONSTRAINT CK_ChartOfAccounts_ChildHasParent CHECK (AccountType = 'Parent' OR ParentAccountNumber IS NOT NULL)
);
GO

CREATE INDEX IX_ChartOfAccounts_Parent
    ON dbo.ChartOfAccounts (ParentAccountNumber)
    INCLUDE (AccountType);
GO

-- Budgets and transactions may only be posted to child accounts. The foreign key
-- only proves the account exists; the api insert procedures check that it is a
-- child (see 03_procedures/0007_finance_postings.sql).
--
-- There is deliberately no unique key on (ShipCode, AccountNumber, AccountPeriod):
-- several rows may exist for one period and the reports add them up.
--
-- Values are NOT NULL. "Unknown / not applicable" is represented by the absence of
-- a row, which the reports return as NULL; a recorded zero stays 0.
CREATE TABLE dbo.Budgets
(
    BudgetId      BIGINT IDENTITY(1, 1) NOT NULL,
    ShipCode      VARCHAR(10)           NOT NULL,
    AccountNumber VARCHAR(10)           NOT NULL,
    AccountPeriod DATE                  NOT NULL,
    BudgetValue   DECIMAL(18, 2)        NOT NULL,

    CONSTRAINT PK_Budgets PRIMARY KEY CLUSTERED (BudgetId),
    CONSTRAINT FK_Budgets_Ships FOREIGN KEY (ShipCode) REFERENCES dbo.Ships (ShipCode),
    CONSTRAINT FK_Budgets_ChartOfAccounts
        FOREIGN KEY (AccountNumber) REFERENCES dbo.ChartOfAccounts (AccountNumber),
    CONSTRAINT CK_Budgets_AccountPeriod_FirstOfMonth CHECK (DAY(AccountPeriod) = 1),
    CONSTRAINT CK_Budgets_BudgetValue_NotNegative CHECK (BudgetValue >= 0)
);
GO

CREATE INDEX IX_Budgets_Ship_Period_Account
    ON dbo.Budgets (ShipCode, AccountPeriod, AccountNumber)
    INCLUDE (BudgetValue);
GO

CREATE TABLE dbo.AccountTransactions
(
    TransactionId BIGINT IDENTITY(1, 1) NOT NULL,
    ShipCode      VARCHAR(10)           NOT NULL,
    AccountNumber VARCHAR(10)           NOT NULL,
    AccountPeriod DATE                  NOT NULL,
    ActualValue   DECIMAL(18, 2)        NOT NULL,

    CONSTRAINT PK_AccountTransactions PRIMARY KEY CLUSTERED (TransactionId),
    CONSTRAINT FK_AccountTransactions_Ships FOREIGN KEY (ShipCode) REFERENCES dbo.Ships (ShipCode),
    CONSTRAINT FK_AccountTransactions_ChartOfAccounts
        FOREIGN KEY (AccountNumber) REFERENCES dbo.ChartOfAccounts (AccountNumber),
    CONSTRAINT CK_AccountTransactions_AccountPeriod_FirstOfMonth CHECK (DAY(AccountPeriod) = 1),
    CONSTRAINT CK_AccountTransactions_ActualValue_NotNegative CHECK (ActualValue >= 0)
);
GO

CREATE INDEX IX_AccountTransactions_Ship_Period_Account
    ON dbo.AccountTransactions (ShipCode, AccountPeriod, AccountNumber)
    INCLUDE (ActualValue);
GO
