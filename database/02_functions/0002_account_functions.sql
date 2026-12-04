SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

-- These functions are not schema-bound: they reference each other and are re-created
-- with CREATE OR ALTER on every deployment, which schema binding would block.

-- Every account with its depth and a path that sorts parents directly above their
-- children. Ordering relies on the tree, not on how account numbers are assigned.
CREATE OR ALTER FUNCTION dbo.fn_AccountHierarchy ()
RETURNS TABLE
AS
RETURN
    WITH Hierarchy AS
    (
        SELECT
            root.AccountNumber,
            CONVERT(INT, 1) AS AccountLevel,
            CONVERT(VARCHAR(800), root.AccountNumber) AS SortPath
        FROM dbo.ChartOfAccounts AS root
        WHERE root.ParentAccountNumber IS NULL

        UNION ALL

        SELECT
            child.AccountNumber,
            parent.AccountLevel + 1,
            CONVERT(VARCHAR(800), parent.SortPath + '/' + child.AccountNumber)
        FROM dbo.ChartOfAccounts AS child
        INNER JOIN Hierarchy AS parent ON parent.AccountNumber = child.ParentAccountNumber
    )
    SELECT AccountNumber, AccountLevel, SortPath
    FROM Hierarchy;
GO

-- Maps every account to the child (posting) accounts beneath it. A child account
-- maps to itself, so summing over this map gives the right value at every level.
CREATE OR ALTER FUNCTION dbo.fn_AccountClosure ()
RETURNS TABLE
AS
RETURN
    WITH Closure AS
    (
        SELECT
            account.AccountNumber AS AncestorAccountNumber,
            account.AccountNumber AS DescendantAccountNumber,
            account.AccountType   AS DescendantAccountType
        FROM dbo.ChartOfAccounts AS account

        UNION ALL

        SELECT
            closure.AncestorAccountNumber,
            child.AccountNumber,
            child.AccountType
        FROM Closure AS closure
        INNER JOIN dbo.ChartOfAccounts AS child
            ON child.ParentAccountNumber = closure.DescendantAccountNumber
    )
    SELECT AncestorAccountNumber, DescendantAccountNumber
    FROM Closure
    WHERE DescendantAccountType = 'Child';
GO

-- Shared by the detail and summary reports.
--  * SUM ignores missing rows and returns NULL when there are none, so NULL (no data)
--    and 0 (recorded as zero) stay distinct.
--  * Variances and their percentages come from dbo.fn_Variance and dbo.fn_VariancePercent.
--  * Accounts whose period and year-to-date values are all zero or missing are left out.
CREATE OR ALTER FUNCTION dbo.fn_FinancialReport
(
    @ShipCode        VARCHAR(10),
    @AccountPeriod   DATE,
    @FiscalYearStart DATE
)
RETURNS TABLE
AS
RETURN
    WITH Actuals AS
    (
        SELECT
            AccountNumber,
            SUM(CASE WHEN AccountPeriod = @AccountPeriod THEN ActualValue END) AS PeriodValue,
            SUM(ActualValue) AS YtdValue
        FROM dbo.AccountTransactions
        WHERE ShipCode = @ShipCode
          AND AccountPeriod >= @FiscalYearStart
          AND AccountPeriod <= @AccountPeriod
        GROUP BY AccountNumber
    ),
    BudgetTotals AS
    (
        SELECT
            AccountNumber,
            SUM(CASE WHEN AccountPeriod = @AccountPeriod THEN BudgetValue END) AS PeriodValue,
            SUM(BudgetValue) AS YtdValue
        FROM dbo.Budgets
        WHERE ShipCode = @ShipCode
          AND AccountPeriod >= @FiscalYearStart
          AND AccountPeriod <= @AccountPeriod
        GROUP BY AccountNumber
    ),
    RolledUp AS
    (
        SELECT
            closure.AncestorAccountNumber AS AccountNumber,
            SUM(actual.PeriodValue) AS PeriodActual,
            SUM(budget.PeriodValue) AS PeriodBudget,
            SUM(actual.YtdValue)    AS YtdActual,
            SUM(budget.YtdValue)    AS YtdBudget
        FROM dbo.fn_AccountClosure() AS closure
        LEFT JOIN Actuals AS actual ON actual.AccountNumber = closure.DescendantAccountNumber
        LEFT JOIN BudgetTotals AS budget ON budget.AccountNumber = closure.DescendantAccountNumber
        GROUP BY closure.AncestorAccountNumber
    )
    SELECT
        account.AccountDescription,
        account.AccountNumber,
        account.AccountType,
        account.ParentAccountNumber,
        hierarchy.AccountLevel,
        hierarchy.SortPath,
        totals.PeriodActual,
        totals.PeriodBudget,
        variance.PeriodVariance,
        dbo.fn_VariancePercent(variance.PeriodVariance, totals.PeriodBudget) AS PeriodVariancePercent,
        totals.YtdActual,
        totals.YtdBudget,
        variance.YtdVariance,
        dbo.fn_VariancePercent(variance.YtdVariance, totals.YtdBudget) AS YtdVariancePercent
    FROM RolledUp AS totals
    CROSS APPLY
    (
        SELECT
            dbo.fn_Variance(totals.PeriodActual, totals.PeriodBudget) AS PeriodVariance,
            dbo.fn_Variance(totals.YtdActual, totals.YtdBudget) AS YtdVariance
    ) AS variance
    INNER JOIN dbo.ChartOfAccounts AS account ON account.AccountNumber = totals.AccountNumber
    INNER JOIN dbo.fn_AccountHierarchy() AS hierarchy ON hierarchy.AccountNumber = totals.AccountNumber
    WHERE totals.PeriodActual <> 0
       OR totals.PeriodBudget <> 0
       OR totals.YtdActual <> 0
       OR totals.YtdBudget <> 0;
GO
