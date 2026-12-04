-- Budgets and actuals for four ships. Values are calculated, never random.
--
-- Periods run from the start of the fiscal year containing January 2024 to the end of the
-- fiscal year containing December 2025, so year-to-date is complete for every month of
-- 2024 and 2025 whatever the fiscal calendar. Actuals stop at December 2025.
--
-- The data includes recorded zeros, months with no row at all, several actual rows per
-- month, one revised budget, and an account (7140000) that only has activity in April and May.
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET NOCOUNT ON;
GO

CREATE TABLE #Months (MonthNo INT NOT NULL PRIMARY KEY);

WITH Counter AS
(
    SELECT 0 AS MonthNo
    UNION ALL
    SELECT MonthNo + 1 FROM Counter WHERE MonthNo < 47
)
INSERT INTO #Months (MonthNo)
SELECT MonthNo FROM Counter;

CREATE TABLE #Grid
(
    ShipCode      VARCHAR(10)    NOT NULL,
    ShipNo        INT            NOT NULL,
    AccountNumber VARCHAR(10)    NOT NULL,
    AccountNo     INT            NOT NULL,
    AccountPeriod DATE           NOT NULL,
    MonthOfYear   INT            NOT NULL,
    BaseValue     DECIMAL(18, 2) NOT NULL,
    PRIMARY KEY (ShipCode, AccountNumber, AccountPeriod)
);

WITH FinanceShips AS
(
    SELECT
        ShipCode,
        CONVERT(INT, ROW_NUMBER() OVER (ORDER BY ShipCode)) AS ShipNo,
        dbo.fn_FiscalYearStart(FiscalYearCode, '20240101') AS FirstPeriod,
        DATEADD(MONTH, 11, dbo.fn_FiscalYearStart(FiscalYearCode, '20251201')) AS LastPeriod
    FROM dbo.Ships
    WHERE ShipCode IN ('SHIP01', 'SHIP02', 'SHIP03', 'SHIP04')
),
PostingAccounts AS
(
    SELECT
        AccountNumber,
        ParentAccountNumber,
        CONVERT(INT, ROW_NUMBER() OVER (ORDER BY AccountNumber)) AS AccountNo
    FROM dbo.ChartOfAccounts
    WHERE AccountType = 'Child'
)
INSERT INTO #Grid (ShipCode, ShipNo, AccountNumber, AccountNo, AccountPeriod, MonthOfYear, BaseValue)
SELECT
    ship.ShipCode,
    ship.ShipNo,
    account.AccountNumber,
    account.AccountNo,
    period.AccountPeriod,
    MONTH(period.AccountPeriod),
    ROUND((500 + 125 * account.AccountNo) * (1 + 0.05 * ship.ShipNo) * (1 + 0.02 * MONTH(period.AccountPeriod)), 2)
FROM FinanceShips AS ship
CROSS JOIN PostingAccounts AS account
CROSS JOIN #Months AS months
CROSS APPLY (SELECT DATEADD(MONTH, months.MonthNo, ship.FirstPeriod) AS AccountPeriod) AS period
WHERE period.AccountPeriod <= ship.LastPeriod
  -- These rows come from the brief and are inserted below.
  AND NOT (ship.ShipCode = 'SHIP01'
           AND account.ParentAccountNumber = '7100000'
           AND period.AccountPeriod BETWEEN '20250101' AND '20251201'
           AND account.AccountNumber <> '7150000')
  AND (account.AccountNumber <> '7140000' OR MONTH(period.AccountPeriod) IN (4, 5));

INSERT INTO dbo.Budgets (ShipCode, AccountNumber, AccountPeriod, BudgetValue)
SELECT
    ShipCode,
    AccountNumber,
    AccountPeriod,
    CASE
        WHEN AccountNumber = '7150000' THEN 0
        WHEN (AccountNo + MonthOfYear) % 11 = 0 THEN 0
        ELSE BaseValue
    END
FROM #Grid
WHERE (AccountNo * 3 + MonthOfYear + ShipNo) % 17 <> 0
ORDER BY ShipCode, AccountPeriod, AccountNumber;

-- Actuals vary between 80% and 120% of the base value. Some months are posted as two rows.
WITH Actuals AS
(
    SELECT
        ShipCode,
        AccountNumber,
        AccountNo,
        AccountPeriod,
        MonthOfYear,
        CASE
            WHEN AccountNumber = '7150000' THEN CONVERT(DECIMAL(18, 2), 0)
            WHEN (AccountNo + MonthOfYear * 2) % 13 = 0 THEN CONVERT(DECIMAL(18, 2), 0)
            ELSE CONVERT(DECIMAL(18, 2), ROUND(
                BaseValue * (0.80 + ((AccountNo * 7 + MonthOfYear * 3 + YEAR(AccountPeriod) + ShipNo * 5) % 41) / 100.0), 2))
        END AS ActualValue
    FROM #Grid
    WHERE AccountPeriod <= '20251201'
      AND (AccountNo * 5 + MonthOfYear * 2 + ShipNo) % 19 <> 0
),
Parts AS
(
    SELECT
        ShipCode,
        AccountNumber,
        AccountPeriod,
        ActualValue,
        CASE WHEN (AccountNo + MonthOfYear) % 3 = 0 AND ActualValue > 0
            THEN CONVERT(DECIMAL(18, 2), ROUND(ActualValue * 0.6, 2))
        END AS FirstPart
    FROM Actuals
)
INSERT INTO dbo.AccountTransactions (ShipCode, AccountNumber, AccountPeriod, ActualValue)
SELECT parts.ShipCode, parts.AccountNumber, parts.AccountPeriod, posted.ActualValue
FROM Parts AS parts
CROSS APPLY
(
    SELECT COALESCE(parts.FirstPart, parts.ActualValue) AS ActualValue
    UNION ALL
    SELECT parts.ActualValue - parts.FirstPart WHERE parts.FirstPart IS NOT NULL
) AS posted
ORDER BY parts.ShipCode, parts.AccountPeriod, parts.AccountNumber;

-- SHIP01 2025, accounts 7120000 and 7135000: the January, February and December budgets and
-- the January actuals are the brief's sample rows. The other months are chosen so that July
-- 2025 gives the period and year-to-date figures in the brief's example report.
INSERT INTO dbo.Budgets (ShipCode, AccountNumber, AccountPeriod, BudgetValue)
VALUES
    ('SHIP01', '7135000', '20250101', 0),
    ('SHIP01', '7135000', '20250201', 1200), ('SHIP01', '7135000', '20250301', 500),
    ('SHIP01', '7135000', '20250401', 400),  ('SHIP01', '7135000', '20250501', 500),
    ('SHIP01', '7135000', '20250601', 500),  ('SHIP01', '7135000', '20250701', 2200),
    ('SHIP01', '7135000', '20250801', 1000), ('SHIP01', '7135000', '20250901', 950),
    ('SHIP01', '7135000', '20251001', 950),  ('SHIP01', '7135000', '20251101', 900),
    ('SHIP01', '7135000', '20251201', 900),
    ('SHIP01', '7120000', '20250101', 400),  ('SHIP01', '7120000', '20250201', 400),
    ('SHIP01', '7120000', '20250301', 400),  ('SHIP01', '7120000', '20250401', 400),
    ('SHIP01', '7120000', '20250501', 300),  ('SHIP01', '7120000', '20250601', 300),
    ('SHIP01', '7120000', '20250701', 1100), ('SHIP01', '7120000', '20250801', 400),
    ('SHIP01', '7120000', '20250901', 400),  ('SHIP01', '7120000', '20251001', 400),
    ('SHIP01', '7120000', '20251101', 400),  ('SHIP01', '7120000', '20251201', 400);

-- The brief lists two budgets for 7135000 in January 2025, 0 and 1000. A month has one
-- budget, so the second is read as a revision: 1000 is current and 0 moves to
-- dbo.BudgetsHistory. The reports show 1000 either way.
UPDATE dbo.Budgets
SET BudgetValue = 1000
WHERE ShipCode = 'SHIP01' AND AccountNumber = '7135000' AND AccountPeriod = '20250101';

INSERT INTO dbo.AccountTransactions (ShipCode, AccountNumber, AccountPeriod, ActualValue)
VALUES
    ('SHIP01', '7135000', '20250101', 300),  ('SHIP01', '7135000', '20250101', 0),
    ('SHIP01', '7135000', '20250101', 700),  ('SHIP01', '7135000', '20250201', 700),
    ('SHIP01', '7135000', '20250301', 600),  ('SHIP01', '7135000', '20250401', 600),
    ('SHIP01', '7135000', '20250501', 600),  ('SHIP01', '7135000', '20250601', 600),
    ('SHIP01', '7135000', '20250701', 2300), ('SHIP01', '7135000', '20250801', 980),
    ('SHIP01', '7135000', '20250901', 910),  ('SHIP01', '7135000', '20251001', 1010),
    ('SHIP01', '7135000', '20251101', 870),  ('SHIP01', '7135000', '20251201', 940),
    ('SHIP01', '7120000', '20250101', 350),  ('SHIP01', '7120000', '20250201', 350),
    ('SHIP01', '7120000', '20250301', 400),  ('SHIP01', '7120000', '20250401', 400),
    ('SHIP01', '7120000', '20250501', 350),  ('SHIP01', '7120000', '20250601', 350),
    ('SHIP01', '7120000', '20250701', 1000), ('SHIP01', '7120000', '20250801', 410),
    ('SHIP01', '7120000', '20250901', 385),  ('SHIP01', '7120000', '20251001', 420),
    ('SHIP01', '7120000', '20251101', 395),  ('SHIP01', '7120000', '20251201', 400);

-- Two corrections, so dbo.AccountTransactionsHistory holds examples:
--  * SHIP02: a main engine invoice keyed as 12,500.00 instead of 1,250.00, then corrected.
--  * SHIP03: an engine stores invoice posted twice, then the copy deleted.
DECLARE @MisKeyed BIGINT, @Duplicate BIGINT;

INSERT INTO dbo.AccountTransactions (ShipCode, AccountNumber, AccountPeriod, ActualValue, Reference, Description)
VALUES ('SHIP02', '7320000', '20250301', 12500.00, N'INV-2025-0318', N'Main engine fuel pump overhaul');
SET @MisKeyed = CONVERT(BIGINT, SCOPE_IDENTITY());

UPDATE dbo.AccountTransactions SET ActualValue = 1250.00 WHERE TransactionId = @MisKeyed;

INSERT INTO dbo.AccountTransactions (ShipCode, AccountNumber, AccountPeriod, ActualValue, Reference, Description)
VALUES ('SHIP03', '7420000', '20250501', 860.40, N'INV-2025-0507', N'Engine stores: filters and gaskets');

INSERT INTO dbo.AccountTransactions (ShipCode, AccountNumber, AccountPeriod, ActualValue, Reference, Description)
VALUES ('SHIP03', '7420000', '20250501', 860.40, N'INV-2025-0507', N'Engine stores: filters and gaskets');
SET @Duplicate = CONVERT(BIGINT, SCOPE_IDENTITY());

DELETE FROM dbo.AccountTransactions WHERE TransactionId = @Duplicate;

DROP TABLE #Grid, #Months;
GO
