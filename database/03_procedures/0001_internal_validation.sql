SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

-- Internal helpers live in [dbo], so the application role cannot call them directly.
--
-- Error numbers raised by the procedures:
--   50400  invalid input
--   50404  entity not found
--   50409  conflict with the current state

CREATE OR ALTER PROCEDURE dbo.usp_ValidatePaging
    @PageNumber INT,
    @PageSize   INT
AS
BEGIN
    SET NOCOUNT ON;

    IF @PageNumber IS NULL OR @PageNumber < 1
        THROW 50400, 'Page number must be 1 or greater.', 1;

    IF @PageSize IS NULL OR @PageSize < 1 OR @PageSize > 100
        THROW 50400, 'Page size must be between 1 and 100.', 1;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_ValidateShipStatus
    @Status VARCHAR(50)
AS
BEGIN
    SET NOCOUNT ON;

    IF @Status IS NOT NULL AND @Status NOT IN ('Active', 'Inactive')
        THROW 50400, 'Status must be Active or Inactive.', 1;
END;
GO

-- Same rule as ShipCodeAttribute: 1 to 10 letters or digits. Every [api] procedure that
-- takes a ship code declares @ShipCode one character wider than the column, VARCHAR(11),
-- and calls this first; so does this procedure.
-- SQL Server silently cuts a value that is too long for a parameter, so with VARCHAR(10)
-- 'SHIP01    x' would arrive as 'SHIP01    ' and, since = ignores trailing spaces, match
-- SHIP01. With one character to spare, any value that is too long arrives as 11 characters
-- and is rejected. DATALENGTH is used because LEN ignores trailing spaces.
-- Internal [dbo] procedures and functions keep VARCHAR(10): the application cannot call
-- them, and they only receive codes an [api] procedure has already checked.
CREATE OR ALTER PROCEDURE dbo.usp_ValidateShipCode
    @ShipCode VARCHAR(11)
AS
BEGIN
    SET NOCOUNT ON;

    IF @ShipCode IS NULL
       OR DATALENGTH(@ShipCode) NOT BETWEEN 1 AND 10
       OR @ShipCode COLLATE Latin1_General_BIN2 LIKE '%[^A-Za-z0-9]%'
        THROW 50400, 'Ship code must be 1 to 10 letters or digits.', 1;
END;
GO

-- Same rule as CK_ChartOfAccounts_AccountNumber: 1 to 10 digits. Works like
-- usp_ValidateShipCode: [api] procedures declare @AccountNumber VARCHAR(11), one character
-- wider than the column, so '7120000   x' is rejected instead of cut to '7120000   ',
-- which = would match with account 7120000.
CREATE OR ALTER PROCEDURE dbo.usp_ValidateAccountNumber
    @AccountNumber VARCHAR(11)
AS
BEGIN
    SET NOCOUNT ON;

    IF @AccountNumber IS NULL
       OR DATALENGTH(@AccountNumber) NOT BETWEEN 1 AND 10
       OR @AccountNumber COLLATE Latin1_General_BIN2 LIKE '%[^0-9]%'
        THROW 50400, 'Account number must be 1 to 10 digits.', 1;
END;
GO

-- Accounting periods are stored as the first day of their month.
CREATE OR ALTER PROCEDURE dbo.usp_ValidateAccountPeriod
    @AccountPeriod DATE
AS
BEGIN
    SET NOCOUNT ON;

    IF @AccountPeriod IS NULL OR DAY(@AccountPeriod) <> 1
        THROW 50400, 'Accounting period must be the first day of a month.', 1;
END;
GO

-- Operational queries and reports only consider active ships.
CREATE OR ALTER PROCEDURE dbo.usp_EnsureShipIsActive
    @ShipCode VARCHAR(10)
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @Status VARCHAR(8) = (SELECT Status FROM dbo.Ships WHERE ShipCode = @ShipCode);

    IF @Status IS NULL
        THROW 50404, 'Ship was not found.', 1;

    IF @Status <> 'Active'
        THROW 50409, 'Ship is inactive.', 1;
END;
GO
