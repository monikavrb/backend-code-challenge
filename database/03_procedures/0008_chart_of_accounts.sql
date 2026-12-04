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
-- Every text parameter is declared wider than its column, so a value that is too long is
-- rejected instead of being silently cut short: 'ParentX' would become 'Parent', and
-- '7100000   x' would become '7100000   ', which = matches with account 7100000.
-- Account numbers are checked as sent, not trimmed first, because trimming could turn a
-- value that was cut short into a valid one; see dbo.usp_ValidateAccountNumber.
-- The description is measured before it is trimmed for the same reason. LEN ignores
-- trailing spaces, which are trimmed anyway, but counts leading ones.
CREATE OR ALTER PROCEDURE api.ChartOfAccount_Create
    @AccountNumber       VARCHAR(11),
    @AccountDescription  NVARCHAR(151),
    @AccountType         VARCHAR(50),
    @ParentAccountNumber VARCHAR(11) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    EXEC dbo.usp_ValidateAccountNumber @AccountNumber;

    -- An empty parent means no parent, as NULL does.
    SET @ParentAccountNumber = NULLIF(@ParentAccountNumber, '');

    IF @ParentAccountNumber IS NOT NULL
        EXEC dbo.usp_ValidateAccountNumber @ParentAccountNumber;

    IF LEN(@AccountDescription) > 150
        THROW 50400, 'Account description must be 150 characters or fewer.', 1;

    SET @AccountDescription = TRIM(@AccountDescription);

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
