SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

-- Shared body of both reports. Returns a header row and then the report rows.
-- @ParentAccountsOnly = 1 gives the summary.
--
-- The header carries the report totals. They add up the root accounts only: every other
-- line is already included in a root, so adding up all the lines would count amounts more
-- than once. With several roots, the totals are the grand total. Both reports have the
-- same totals.
CREATE OR ALTER PROCEDURE dbo.usp_FinancialReport
    @ShipCode           VARCHAR(10),
    @AccountPeriod      DATE,
    @ParentAccountsOnly BIT
AS
BEGIN
    SET NOCOUNT ON;

    EXEC dbo.usp_ValidateAccountPeriod @AccountPeriod;
    EXEC dbo.usp_EnsureShipIsActive @ShipCode;

    DECLARE @FiscalYearStart DATE =
    (
        SELECT dbo.fn_FiscalYearStart(FiscalYearCode, @AccountPeriod)
        FROM dbo.Ships
        WHERE ShipCode = @ShipCode
    );

    -- Calculated once, for both the totals and the lines.
    SELECT
        AccountDescription,
        AccountNumber,
        AccountType,
        ParentAccountNumber,
        AccountLevel,
        SortPath,
        PeriodActual,
        PeriodBudget,
        PeriodVariance,
        PeriodVariancePercent,
        YtdActual,
        YtdBudget,
        YtdVariance,
        YtdVariancePercent
    INTO #Lines
    FROM dbo.fn_FinancialReport(@ShipCode, @AccountPeriod, @FiscalYearStart)
    OPTION (RECOMPILE);

    SELECT
        ship.ShipCode,
        ship.ShipName,
        ship.FiscalYearCode,
        @AccountPeriod AS AccountPeriod,
        @FiscalYearStart AS FiscalYearStart,
        totals.PeriodActual AS TotalPeriodActual,
        totals.PeriodBudget AS TotalPeriodBudget,
        variance.PeriodVariance AS TotalPeriodVariance,
        dbo.fn_VariancePercent(variance.PeriodVariance, totals.PeriodBudget) AS TotalPeriodVariancePercent,
        totals.YtdActual AS TotalYtdActual,
        totals.YtdBudget AS TotalYtdBudget,
        variance.YtdVariance AS TotalYtdVariance,
        dbo.fn_VariancePercent(variance.YtdVariance, totals.YtdBudget) AS TotalYtdVariancePercent
    FROM dbo.Ships AS ship
    CROSS JOIN
    (
        -- Without GROUP BY this is always one row; the sums are NULL when there are no lines.
        SELECT
            SUM(PeriodActual) AS PeriodActual,
            SUM(PeriodBudget) AS PeriodBudget,
            SUM(YtdActual)    AS YtdActual,
            SUM(YtdBudget)    AS YtdBudget
        FROM #Lines
        WHERE ParentAccountNumber IS NULL
    ) AS totals
    CROSS APPLY
    (
        SELECT
            dbo.fn_Variance(totals.PeriodActual, totals.PeriodBudget) AS PeriodVariance,
            dbo.fn_Variance(totals.YtdActual, totals.YtdBudget) AS YtdVariance
    ) AS variance
    WHERE ship.ShipCode = @ShipCode;

    SELECT
        AccountDescription,
        AccountNumber,
        AccountType,
        ParentAccountNumber,
        AccountLevel,
        PeriodActual,
        PeriodBudget,
        PeriodVariance,
        PeriodVariancePercent,
        YtdActual,
        YtdBudget,
        YtdVariance,
        YtdVariancePercent
    FROM #Lines
    WHERE @ParentAccountsOnly = 0 OR AccountType = 'Parent'
    ORDER BY SortPath;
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
