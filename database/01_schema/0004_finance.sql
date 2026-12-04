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
-- only proves the account exists; the api procedures check that it is a child
-- (see 03_procedures/0007_finance_postings.sql).
--
-- A ship has one budget per account and month. Setting it again replaces the value
-- (api.Budget_Set), so a revised budget is never added to the original. System
-- versioning keeps every replaced value in dbo.BudgetsHistory with the time it
-- applied, so the original budget can still be reported. ValidFrom and ValidTo are
-- HIDDEN, so they appear only when named.
--
-- The primary key is in the order the reports read: one ship, a range of periods.
--
-- Values are NOT NULL. "Unknown / not applicable" is represented by the absence of
-- a row, which the reports return as NULL; a recorded zero stays 0.
CREATE TABLE dbo.Budgets
(
    ShipCode      VARCHAR(10)    NOT NULL,
    AccountNumber VARCHAR(10)    NOT NULL,
    AccountPeriod DATE           NOT NULL,
    BudgetValue   DECIMAL(18, 2) NOT NULL,
    ValidFrom     DATETIME2(7) GENERATED ALWAYS AS ROW START HIDDEN NOT NULL,
    ValidTo       DATETIME2(7) GENERATED ALWAYS AS ROW END HIDDEN NOT NULL,
    PERIOD FOR SYSTEM_TIME (ValidFrom, ValidTo),

    CONSTRAINT PK_Budgets PRIMARY KEY CLUSTERED (ShipCode, AccountPeriod, AccountNumber),
    CONSTRAINT FK_Budgets_Ships FOREIGN KEY (ShipCode) REFERENCES dbo.Ships (ShipCode),
    CONSTRAINT FK_Budgets_ChartOfAccounts
        FOREIGN KEY (AccountNumber) REFERENCES dbo.ChartOfAccounts (AccountNumber),
    CONSTRAINT CK_Budgets_AccountPeriod_FirstOfMonth CHECK (DAY(AccountPeriod) = 1),
    CONSTRAINT CK_Budgets_BudgetValue_NotNegative CHECK (BudgetValue >= 0)
)
WITH (SYSTEM_VERSIONING = ON (HISTORY_TABLE = dbo.BudgetsHistory));
GO

-- Transactions are an entry list: a month may hold several for the same account, and the
-- reports add them up. Each has its own TransactionId, so a correction (api.AccountTransaction_Update)
-- or deletion changes only the one transaction it names. System versioning keeps every
-- corrected or deleted version in dbo.AccountTransactionsHistory with the time it applied.
-- ValidFrom and ValidTo are HIDDEN, so they appear only when named.
--
-- Reference (for example an invoice number) and Description are optional and are how a
-- mis-posted transaction is found. A reference is not unique: one invoice may be split
-- over several accounts. Blank text is stored as NULL, never as an empty string.
CREATE TABLE dbo.AccountTransactions
(
    TransactionId BIGINT IDENTITY(1, 1) NOT NULL,
    ShipCode      VARCHAR(10)           NOT NULL,
    AccountNumber VARCHAR(10)           NOT NULL,
    AccountPeriod DATE                  NOT NULL,
    ActualValue   DECIMAL(18, 2)        NOT NULL,
    Reference     NVARCHAR(50)          NULL,
    Description   NVARCHAR(200)         NULL,
    ValidFrom     DATETIME2(7) GENERATED ALWAYS AS ROW START HIDDEN NOT NULL,
    ValidTo       DATETIME2(7) GENERATED ALWAYS AS ROW END HIDDEN NOT NULL,
    PERIOD FOR SYSTEM_TIME (ValidFrom, ValidTo),

    CONSTRAINT PK_AccountTransactions PRIMARY KEY CLUSTERED (TransactionId),
    CONSTRAINT FK_AccountTransactions_Ships FOREIGN KEY (ShipCode) REFERENCES dbo.Ships (ShipCode),
    CONSTRAINT FK_AccountTransactions_ChartOfAccounts
        FOREIGN KEY (AccountNumber) REFERENCES dbo.ChartOfAccounts (AccountNumber),
    CONSTRAINT CK_AccountTransactions_AccountPeriod_FirstOfMonth CHECK (DAY(AccountPeriod) = 1),
    CONSTRAINT CK_AccountTransactions_ActualValue_NotNegative CHECK (ActualValue >= 0),
    CONSTRAINT CK_AccountTransactions_Reference_NotBlank CHECK (Reference IS NULL OR LEN(TRIM(Reference)) > 0),
    CONSTRAINT CK_AccountTransactions_Description_NotBlank CHECK (Description IS NULL OR LEN(TRIM(Description)) > 0)
)
WITH (SYSTEM_VERSIONING = ON (HISTORY_TABLE = dbo.AccountTransactionsHistory));
GO

-- Finding a ship's transactions by reference.
CREATE INDEX IX_AccountTransactions_Ship_Reference
    ON dbo.AccountTransactions (ShipCode, Reference)
    WHERE Reference IS NOT NULL;
GO

CREATE INDEX IX_AccountTransactions_Ship_Period_Account
    ON dbo.AccountTransactions (ShipCode, AccountPeriod, AccountNumber)
    INCLUDE (ActualValue);
GO
