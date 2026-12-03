SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

-- A new account can only be placed under a parent account, never under a child.
-- Child accounts hold the posted amounts, and parent values are computed by adding
-- up their children, so a child with children of its own would make totals ambiguous.
--
-- The table does not enforce this; this procedure does. That is safe because the
-- application can only insert through the [api] procedures (see 04_security).
--
-- @AccountType is declared wider than the column so a value such as 'ParentX' is
-- rejected instead of being silently truncated to 'Parent'.
CREATE OR ALTER PROCEDURE api.ChartOfAccount_Create
    @AccountNumber       VARCHAR(10),
    @AccountDescription  NVARCHAR(150),
    @AccountType         VARCHAR(50),
    @ParentAccountNumber VARCHAR(10) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    SET @AccountNumber = TRIM(@AccountNumber);
    SET @AccountDescription = TRIM(@AccountDescription);
    SET @ParentAccountNumber = NULLIF(TRIM(@ParentAccountNumber), '');

    IF @AccountType IS NULL OR @AccountType NOT IN ('Parent', 'Child')
        THROW 50400, 'Account type must be Parent or Child.', 1;

    IF @ParentAccountNumber IS NOT NULL
    BEGIN
        DECLARE @ParentAccountType VARCHAR(6) =
            (SELECT AccountType FROM dbo.ChartOfAccounts WHERE AccountNumber = @ParentAccountNumber);

        IF @ParentAccountType IS NULL
            THROW 50404, 'Parent account was not found.', 1;

        IF @ParentAccountType <> 'Parent'
            THROW 50400, 'An account can only be placed under a parent account.', 1;
    END;

    BEGIN TRY
        INSERT INTO dbo.ChartOfAccounts (AccountNumber, AccountDescription, AccountType, ParentAccountNumber)
        OUTPUT inserted.AccountNumber, inserted.AccountDescription, inserted.AccountType, inserted.ParentAccountNumber
        VALUES (@AccountNumber, @AccountDescription, @AccountType, @ParentAccountNumber);
    END TRY
    BEGIN CATCH
        IF ERROR_NUMBER() IN (2601, 2627)
            THROW 50409, 'An account with this number already exists.', 1;

        -- NULL in a required column, CHECK violation (number not digits, blank description,
        -- a child without a parent, an account as its own parent), or text too long.
        IF ERROR_NUMBER() IN (515, 547, 2628, 8152)
            THROW 50400, 'Account number, description or parent is invalid.', 1;

        THROW;
    END CATCH;
END;
GO
