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

-- Budgets: a ship has one budget per account and month. Replaced and deleted values are
-- kept in dbo.BudgetsHistory by system versioning. Deleting a budget is not the same as
-- setting it to 0: a deleted budget is missing, which the reports show as NULL.
--
-- Inactive ships are accepted: budgets are managed data, and listing them is how a budget
-- of an inactive ship is read, since the reports only cover active ships.
-- @ShipCode and @AccountNumber are one character wider than their columns; see
-- dbo.usp_ValidateShipCode and dbo.usp_ValidateAccountNumber.

CREATE OR ALTER PROCEDURE api.Budget_Get
    @ShipCode      VARCHAR(11),
    @AccountNumber VARCHAR(11),
    @AccountPeriod DATE
AS
BEGIN
    SET NOCOUNT ON;

    EXEC dbo.usp_ValidateShipCode @ShipCode;
    EXEC dbo.usp_ValidateAccountNumber @AccountNumber;
    EXEC dbo.usp_ValidateAccountPeriod @AccountPeriod;

    IF NOT EXISTS (SELECT 1 FROM dbo.Ships WHERE ShipCode = @ShipCode)
        THROW 50404, 'Ship was not found.', 1;

    IF NOT EXISTS
    (
        SELECT 1
        FROM dbo.Budgets
        WHERE ShipCode = @ShipCode
          AND AccountPeriod = @AccountPeriod
          AND AccountNumber = @AccountNumber
    )
        THROW 50404, 'Budget was not found.', 1;

    SELECT ShipCode, AccountNumber, AccountPeriod, BudgetValue
    FROM dbo.Budgets
    WHERE ShipCode = @ShipCode
      AND AccountPeriod = @AccountPeriod
      AND AccountNumber = @AccountNumber;
END;
GO

-- @AccountPeriod and @AccountNumber are optional filters; NULL leaves them out.
CREATE OR ALTER PROCEDURE api.Budget_List
    @ShipCode      VARCHAR(11),
    @AccountPeriod DATE = NULL,
    @AccountNumber VARCHAR(11) = NULL,
    @PageNumber    INT = 1,
    @PageSize      INT = 20,
    @TotalCount    INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;

    EXEC dbo.usp_ValidatePaging @PageNumber, @PageSize;
    EXEC dbo.usp_ValidateShipCode @ShipCode;

    IF @AccountPeriod IS NOT NULL
        EXEC dbo.usp_ValidateAccountPeriod @AccountPeriod;

    IF @AccountNumber IS NOT NULL
        EXEC dbo.usp_ValidateAccountNumber @AccountNumber;

    IF NOT EXISTS (SELECT 1 FROM dbo.Ships WHERE ShipCode = @ShipCode)
        THROW 50404, 'Ship was not found.', 1;

    SELECT @TotalCount = COUNT(*)
    FROM dbo.Budgets
    WHERE ShipCode = @ShipCode
      AND (@AccountPeriod IS NULL OR AccountPeriod = @AccountPeriod)
      AND (@AccountNumber IS NULL OR AccountNumber = @AccountNumber);

    SELECT ShipCode, AccountNumber, AccountPeriod, BudgetValue
    FROM dbo.Budgets
    WHERE ShipCode = @ShipCode
      AND (@AccountPeriod IS NULL OR AccountPeriod = @AccountPeriod)
      AND (@AccountNumber IS NULL OR AccountNumber = @AccountNumber)
    ORDER BY AccountPeriod, AccountNumber
    OFFSET (CONVERT(BIGINT, @PageNumber) - 1) * @PageSize ROWS
    FETCH NEXT @PageSize ROWS ONLY
    OPTION (RECOMPILE);
END;
GO

-- Creates or replaces the budget. Setting the value it already has changes nothing and
-- adds no history. @Created is 1 when the budget is new.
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
    EXEC dbo.usp_ValidateAccountPeriod @AccountPeriod;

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

    EXEC api.Budget_Get @ShipCode = @ShipCode, @AccountNumber = @AccountNumber, @AccountPeriod = @AccountPeriod;
END;
GO

-- Removes the budget, so the reports show it as missing (NULL) rather than 0. The deleted
-- value stays in dbo.BudgetsHistory.
CREATE OR ALTER PROCEDURE api.Budget_Delete
    @ShipCode      VARCHAR(11),
    @AccountNumber VARCHAR(11),
    @AccountPeriod DATE
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    EXEC dbo.usp_ValidateShipCode @ShipCode;
    EXEC dbo.usp_ValidateAccountNumber @AccountNumber;
    EXEC dbo.usp_ValidateAccountPeriod @AccountPeriod;

    IF NOT EXISTS (SELECT 1 FROM dbo.Ships WHERE ShipCode = @ShipCode)
        THROW 50404, 'Ship was not found.', 1;

    DELETE FROM dbo.Budgets
    WHERE ShipCode = @ShipCode
      AND AccountPeriod = @AccountPeriod
      AND AccountNumber = @AccountNumber;

    IF @@ROWCOUNT = 0
        THROW 50404, 'Budget was not found.', 1;
END;
GO

-- Account transactions (actuals) are an entry list: a month may hold several for the same
-- account. Each is addressed by its TransactionId together with its ship, so a transaction
-- of another ship is reported as not found rather than revealed. A correction or deletion
-- changes only that one transaction; system versioning keeps the previous version in
-- dbo.AccountTransactionsHistory. Inactive ships are accepted, as for budgets.
--
-- @ShipCode and @AccountNumber are one character wider than their columns; see
-- dbo.usp_ValidateShipCode and dbo.usp_ValidateAccountNumber. @Reference and @Description
-- also have one character to spare, so text that is too long is rejected instead of being
-- cut short.

-- Checks shared by creating and correcting a transaction. @Reference and @Description are
-- optional: they are measured before they are trimmed (see api.User_Create), then trimmed,
-- and blank text becomes NULL.
CREATE OR ALTER PROCEDURE dbo.usp_ValidateAccountTransaction
    @ShipCode      VARCHAR(11),
    @AccountNumber VARCHAR(11),
    @AccountPeriod DATE,
    @ActualValue   DECIMAL(18, 2),
    @Reference     NVARCHAR(51)  OUTPUT,
    @Description   NVARCHAR(201) OUTPUT
AS
BEGIN
    SET NOCOUNT ON;

    EXEC dbo.usp_ValidateShipCode @ShipCode;
    EXEC dbo.usp_ValidateAccountNumber @AccountNumber;
    EXEC dbo.usp_ValidateAccountPeriod @AccountPeriod;

    IF @ActualValue IS NULL OR @ActualValue < 0
        THROW 50400, 'Actual value must be zero or more.', 1;

    IF LEN(@Reference) > 50
        THROW 50400, 'Reference must be 50 characters or fewer.', 1;

    IF LEN(@Description) > 200
        THROW 50400, 'Description must be 200 characters or fewer.', 1;

    SET @Reference = NULLIF(TRIM(@Reference), N'');
    SET @Description = NULLIF(TRIM(@Description), N'');

    IF NOT EXISTS (SELECT 1 FROM dbo.Ships WHERE ShipCode = @ShipCode)
        THROW 50404, 'Ship was not found.', 1;

    EXEC dbo.usp_EnsureChildAccount @AccountNumber;
END;
GO

CREATE OR ALTER PROCEDURE api.AccountTransaction_GetById
    @ShipCode      VARCHAR(11),
    @TransactionId BIGINT
AS
BEGIN
    SET NOCOUNT ON;

    EXEC dbo.usp_ValidateShipCode @ShipCode;

    IF NOT EXISTS (SELECT 1 FROM dbo.Ships WHERE ShipCode = @ShipCode)
        THROW 50404, 'Ship was not found.', 1;

    IF NOT EXISTS
    (
        SELECT 1
        FROM dbo.AccountTransactions
        WHERE TransactionId = @TransactionId
          AND ShipCode = @ShipCode
    )
        THROW 50404, 'Transaction was not found.', 1;

    SELECT TransactionId, ShipCode, AccountNumber, AccountPeriod, ActualValue, Reference, Description
    FROM dbo.AccountTransactions
    WHERE TransactionId = @TransactionId
      AND ShipCode = @ShipCode;
END;
GO

-- @AccountPeriod, @AccountNumber and @Reference are optional filters; NULL or blank leaves
-- them out. The reference matches exactly, ignoring case as the database collation does,
-- so every part of an invoice split over several accounts is listed.
CREATE OR ALTER PROCEDURE api.AccountTransaction_List
    @ShipCode      VARCHAR(11),
    @AccountPeriod DATE = NULL,
    @AccountNumber VARCHAR(11) = NULL,
    @Reference     NVARCHAR(51) = NULL,
    @PageNumber    INT = 1,
    @PageSize      INT = 20,
    @TotalCount    INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;

    EXEC dbo.usp_ValidatePaging @PageNumber, @PageSize;
    EXEC dbo.usp_ValidateShipCode @ShipCode;

    IF @AccountPeriod IS NOT NULL
        EXEC dbo.usp_ValidateAccountPeriod @AccountPeriod;

    IF @AccountNumber IS NOT NULL
        EXEC dbo.usp_ValidateAccountNumber @AccountNumber;

    IF LEN(@Reference) > 50
        THROW 50400, 'Reference must be 50 characters or fewer.', 1;

    SET @Reference = NULLIF(TRIM(@Reference), N'');

    IF NOT EXISTS (SELECT 1 FROM dbo.Ships WHERE ShipCode = @ShipCode)
        THROW 50404, 'Ship was not found.', 1;

    SELECT @TotalCount = COUNT(*)
    FROM dbo.AccountTransactions
    WHERE ShipCode = @ShipCode
      AND (@AccountPeriod IS NULL OR AccountPeriod = @AccountPeriod)
      AND (@AccountNumber IS NULL OR AccountNumber = @AccountNumber)
      AND (@Reference IS NULL OR Reference = @Reference);

    SELECT TransactionId, ShipCode, AccountNumber, AccountPeriod, ActualValue, Reference, Description
    FROM dbo.AccountTransactions
    WHERE ShipCode = @ShipCode
      AND (@AccountPeriod IS NULL OR AccountPeriod = @AccountPeriod)
      AND (@AccountNumber IS NULL OR AccountNumber = @AccountNumber)
      AND (@Reference IS NULL OR Reference = @Reference)
    ORDER BY AccountPeriod, AccountNumber, TransactionId
    OFFSET (CONVERT(BIGINT, @PageNumber) - 1) * @PageSize ROWS
    FETCH NEXT @PageSize ROWS ONLY
    OPTION (RECOMPILE);
END;
GO

CREATE OR ALTER PROCEDURE api.AccountTransaction_Create
    @ShipCode      VARCHAR(11),
    @AccountNumber VARCHAR(11),
    @AccountPeriod DATE,
    @ActualValue   DECIMAL(18, 2),
    @Reference     NVARCHAR(51)  = NULL,
    @Description   NVARCHAR(201) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    EXEC dbo.usp_ValidateAccountTransaction
        @ShipCode, @AccountNumber, @AccountPeriod, @ActualValue, @Reference OUTPUT, @Description OUTPUT;

    -- The ship code is taken from dbo.Ships, so 'ship01' is stored as 'SHIP01'.
    INSERT INTO dbo.AccountTransactions (ShipCode, AccountNumber, AccountPeriod, ActualValue, Reference, Description)
    SELECT ship.ShipCode, @AccountNumber, @AccountPeriod, @ActualValue, @Reference, @Description
    FROM dbo.Ships AS ship
    WHERE ship.ShipCode = @ShipCode;

    DECLARE @TransactionId BIGINT = CONVERT(BIGINT, SCOPE_IDENTITY());

    EXEC api.AccountTransaction_GetById @ShipCode = @ShipCode, @TransactionId = @TransactionId;
END;
GO

-- Replaces the account, period, value, reference and description of one transaction, so a
-- reference or description that is not sent is cleared. The ship cannot change: to move a
-- transaction to another ship, delete it and create it there. Sending the values it
-- already has changes nothing and adds no history.
CREATE OR ALTER PROCEDURE api.AccountTransaction_Update
    @ShipCode      VARCHAR(11),
    @TransactionId BIGINT,
    @AccountNumber VARCHAR(11),
    @AccountPeriod DATE,
    @ActualValue   DECIMAL(18, 2),
    @Reference     NVARCHAR(51)  = NULL,
    @Description   NVARCHAR(201) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    EXEC dbo.usp_ValidateAccountTransaction
        @ShipCode, @AccountNumber, @AccountPeriod, @ActualValue, @Reference OUTPUT, @Description OUTPUT;

    BEGIN TRANSACTION;

    -- The lock keeps the row from being deleted between this check and the update.
    IF NOT EXISTS
    (
        SELECT 1
        FROM dbo.AccountTransactions WITH (UPDLOCK, HOLDLOCK)
        WHERE TransactionId = @TransactionId
          AND ShipCode = @ShipCode
    )
        THROW 50404, 'Transaction was not found.', 1;

    -- EXCEPT compares NULLs as equal, so clearing or setting a reference counts as a change.
    -- The text is compared in a binary collation, so a correction of letter case is saved.
    UPDATE existing
    SET AccountNumber = @AccountNumber,
        AccountPeriod = @AccountPeriod,
        ActualValue = @ActualValue,
        Reference = @Reference,
        Description = @Description
    FROM dbo.AccountTransactions AS existing
    WHERE existing.TransactionId = @TransactionId
      AND existing.ShipCode = @ShipCode
      AND EXISTS
      (
          SELECT
              existing.AccountNumber,
              existing.AccountPeriod,
              existing.ActualValue,
              existing.Reference COLLATE Latin1_General_BIN2,
              existing.Description COLLATE Latin1_General_BIN2
          EXCEPT
          SELECT
              @AccountNumber,
              @AccountPeriod,
              @ActualValue,
              @Reference COLLATE Latin1_General_BIN2,
              @Description COLLATE Latin1_General_BIN2
      );

    COMMIT TRANSACTION;

    EXEC api.AccountTransaction_GetById @ShipCode = @ShipCode, @TransactionId = @TransactionId;
END;
GO

-- The deleted transaction stays in dbo.AccountTransactionsHistory.
CREATE OR ALTER PROCEDURE api.AccountTransaction_Delete
    @ShipCode      VARCHAR(11),
    @TransactionId BIGINT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    EXEC dbo.usp_ValidateShipCode @ShipCode;

    IF NOT EXISTS (SELECT 1 FROM dbo.Ships WHERE ShipCode = @ShipCode)
        THROW 50404, 'Ship was not found.', 1;

    DELETE FROM dbo.AccountTransactions
    WHERE TransactionId = @TransactionId
      AND ShipCode = @ShipCode;

    IF @@ROWCOUNT = 0
        THROW 50404, 'Transaction was not found.', 1;
END;
GO
