SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

-- Shared body of both reports. Returns a header row and then the report rows.
-- @ParentAccountsOnly = 1 gives the summary.
CREATE OR ALTER PROCEDURE dbo.usp_FinancialReport
    @ShipCode           VARCHAR(10),
    @AccountPeriod      DATE,
    @ParentAccountsOnly BIT
AS
BEGIN
    SET NOCOUNT ON;

    IF @AccountPeriod IS NULL OR DAY(@AccountPeriod) <> 1
        THROW 50400, 'Accounting period must be the first day of a month.', 1;

    EXEC dbo.usp_EnsureShipIsActive @ShipCode;

    DECLARE @FiscalYearStart DATE =
    (
        SELECT dbo.fn_FiscalYearStart(FiscalYearCode, @AccountPeriod)
        FROM dbo.Ships
        WHERE ShipCode = @ShipCode
    );

    SELECT
        ShipCode,
        ShipName,
        FiscalYearCode,
        @AccountPeriod AS AccountPeriod,
        @FiscalYearStart AS FiscalYearStart
    FROM dbo.Ships
    WHERE ShipCode = @ShipCode;

    SELECT
        AccountDescription,
        AccountNumber,
        AccountType,
        ParentAccountNumber,
        AccountLevel,
        PeriodActual,
        PeriodBudget,
        PeriodVariance,
        YtdActual,
        YtdBudget,
        YtdVariance
    FROM dbo.fn_FinancialReport(@ShipCode, @AccountPeriod, @FiscalYearStart)
    WHERE @ParentAccountsOnly = 0 OR AccountType = 'Parent'
    ORDER BY SortPath
    OPTION (RECOMPILE);
END;
GO

-- Every parent and child account.
-- @ShipCode is one character wider than the column; see dbo.usp_ValidateShipCode.
CREATE OR ALTER PROCEDURE api.FinancialReport_GetDetail
    @ShipCode      VARCHAR(11),
    @AccountPeriod DATE
AS
BEGIN
    SET NOCOUNT ON;

    EXEC dbo.usp_ValidateShipCode @ShipCode;
    EXEC dbo.usp_FinancialReport @ShipCode, @AccountPeriod, @ParentAccountsOnly = 0;
END;
GO

-- Parent accounts only.
-- @ShipCode is one character wider than the column; see dbo.usp_ValidateShipCode.
CREATE OR ALTER PROCEDURE api.FinancialReport_GetSummary
    @ShipCode      VARCHAR(11),
    @AccountPeriod DATE
AS
BEGIN
    SET NOCOUNT ON;

    EXEC dbo.usp_ValidateShipCode @ShipCode;
    EXEC dbo.usp_FinancialReport @ShipCode, @AccountPeriod, @ParentAccountsOnly = 1;
END;
GO
