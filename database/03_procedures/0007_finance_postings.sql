SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

-- Budgets and actuals may only be posted to child accounts. Parent values are
-- always computed by adding up their children, so a parent must hold no amounts.
--
-- The tables do not enforce this; these procedures do. That is safe because the
-- application can only insert through the [api] procedures (see 04_security).
CREATE OR ALTER PROCEDURE dbo.usp_EnsureChildAccount
    @AccountNumber VARCHAR(10)
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @AccountType VARCHAR(6) =
        (SELECT AccountType FROM dbo.ChartOfAccounts WHERE AccountNumber = @AccountNumber);

    IF @AccountType IS NULL
        THROW 50404, 'Account was not found.', 1;

    IF @AccountType <> 'Child'
        THROW 50400, 'Amounts can only be posted to child accounts.', 1;
END;
GO

-- Creates or replaces the one budget a ship has for an account and month. A replaced
-- value is kept in dbo.BudgetsHistory by system versioning. Setting the value it
-- already has changes nothing and adds no history. @Created is 1 when the budget is new.
--
-- Inactive ships are accepted: entering budgets is managing data, not an operational query.
-- @ShipCode and @AccountNumber are one character wider than their columns; see
-- dbo.usp_ValidateShipCode and dbo.usp_ValidateAccountNumber.
CREATE OR ALTER PROCEDURE api.Budget_Set
    @ShipCode      VARCHAR(11),
    @AccountNumber VARCHAR(11),
    @AccountPeriod DATE,
    @BudgetValue   DECIMAL(18, 2),
    @Created       BIT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    SET @Created = 0;

    EXEC dbo.usp_ValidateShipCode @ShipCode;
    EXEC dbo.usp_ValidateAccountNumber @AccountNumber;

    -- Checked here rather than left to the constraints: a NULL value would match no
    -- row in the UPDATE below and be ignored without an error.
    IF @AccountPeriod IS NULL OR DAY(@AccountPeriod) <> 1
        THROW 50400, 'Accounting period must be the first day of a month.', 1;

    IF @BudgetValue IS NULL OR @BudgetValue < 0
        THROW 50400, 'Budget value must be zero or more.', 1;

    IF NOT EXISTS (SELECT 1 FROM dbo.Ships WHERE ShipCode = @ShipCode)
        THROW 50404, 'Ship was not found.', 1;

    EXEC dbo.usp_EnsureChildAccount @AccountNumber;

    BEGIN TRANSACTION;

    -- The range lock stops two concurrent calls from both inserting the first budget.
    IF EXISTS
    (
        SELECT 1
        FROM dbo.Budgets WITH (UPDLOCK, HOLDLOCK)
        WHERE ShipCode = @ShipCode
          AND AccountPeriod = @AccountPeriod
          AND AccountNumber = @AccountNumber
    )
        UPDATE dbo.Budgets
        SET BudgetValue = @BudgetValue
        WHERE ShipCode = @ShipCode
          AND AccountPeriod = @AccountPeriod
          AND AccountNumber = @AccountNumber
          AND BudgetValue <> @BudgetValue;
    ELSE
    BEGIN
        -- The ship code is taken from dbo.Ships, so 'ship01' is stored as 'SHIP01'.
        INSERT INTO dbo.Budgets (ShipCode, AccountNumber, AccountPeriod, BudgetValue)
        SELECT ship.ShipCode, @AccountNumber, @AccountPeriod, @BudgetValue
        FROM dbo.Ships AS ship
        WHERE ship.ShipCode = @ShipCode;

        SET @Created = 1;
    END;

    COMMIT TRANSACTION;

    SELECT ShipCode, AccountNumber, AccountPeriod, BudgetValue
    FROM dbo.Budgets
    WHERE ShipCode = @ShipCode
      AND AccountPeriod = @AccountPeriod
      AND AccountNumber = @AccountNumber;
END;
GO

-- @ShipCode and @AccountNumber are one character wider than their columns; see
-- dbo.usp_ValidateShipCode and dbo.usp_ValidateAccountNumber.
CREATE OR ALTER PROCEDURE api.AccountTransaction_Create
    @ShipCode      VARCHAR(11),
    @AccountNumber VARCHAR(11),
    @AccountPeriod DATE,
    @ActualValue   DECIMAL(18, 2)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    EXEC dbo.usp_ValidateShipCode @ShipCode;
    EXEC dbo.usp_ValidateAccountNumber @AccountNumber;

    IF NOT EXISTS (SELECT 1 FROM dbo.Ships WHERE ShipCode = @ShipCode)
        THROW 50404, 'Ship was not found.', 1;

    EXEC dbo.usp_EnsureChildAccount @AccountNumber;

    BEGIN TRY
        INSERT INTO dbo.AccountTransactions (ShipCode, AccountNumber, AccountPeriod, ActualValue)
        OUTPUT inserted.TransactionId, inserted.ShipCode, inserted.AccountNumber, inserted.AccountPeriod, inserted.ActualValue
        VALUES (@ShipCode, @AccountNumber, @AccountPeriod, @ActualValue);
    END TRY
    BEGIN CATCH
        -- NULL in a required column, or a period that is not the first of a month, or a negative value.
        IF ERROR_NUMBER() IN (515, 547)
            THROW 50400, 'Account period must be the first of a month and the value must be zero or more.', 1;

        THROW;
    END CATCH;
END;
GO
