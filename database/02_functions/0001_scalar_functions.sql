SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

-- Completed years between birth date and the as-of date. DATEADD maps a 29 February
-- birthday to 28 February in common years.
CREATE OR ALTER FUNCTION dbo.fn_AgeInYears (@BirthDate DATE, @AsOfDate DATE)
RETURNS INT
WITH SCHEMABINDING
AS
BEGIN
    RETURN DATEDIFF(YEAR, @BirthDate, @AsOfDate)
         - CASE
               WHEN DATEADD(YEAR, DATEDIFF(YEAR, @BirthDate, @AsOfDate), @BirthDate) > @AsOfDate THEN 1
               ELSE 0
           END;
END;
GO

-- Order matters: a sign-off always wins, then a future sign-on, then an overdue contract.
-- Up to and including 30 days past the end of contract the crew member is still Onboard.
-- Without a contract there is no status, so missing dates give NULL and never Onboard.
CREATE OR ALTER FUNCTION dbo.fn_CrewServiceStatus
(
    @SignOnDate        DATE,
    @SignOffDate       DATE,
    @EndOfContractDate DATE,
    @AsOfDate          DATE
)
RETURNS VARCHAR(10)
WITH SCHEMABINDING
AS
BEGIN
    RETURN CASE
               WHEN @SignOnDate IS NULL OR @EndOfContractDate IS NULL THEN NULL
               WHEN @SignOffDate IS NOT NULL THEN 'Signed Off'
               WHEN @SignOnDate > @AsOfDate THEN 'Planned'
               WHEN DATEDIFF(DAY, @EndOfContractDate, @AsOfDate) > 30 THEN 'Relief Due'
               ELSE 'Onboard'
           END;
END;
GO

-- First month of the fiscal year containing @AccountPeriod.
-- '0403' and 2025-02 give 2024-04-01; '0112' and 2025-02 give 2025-01-01.
CREATE OR ALTER FUNCTION dbo.fn_FiscalYearStart (@FiscalYearCode CHAR(4), @AccountPeriod DATE)
RETURNS DATE
WITH SCHEMABINDING
AS
BEGIN
    RETURN DATEFROMPARTS(
        YEAR(@AccountPeriod)
            - CASE WHEN MONTH(@AccountPeriod) < CONVERT(INT, LEFT(@FiscalYearCode, 2)) THEN 1 ELSE 0 END,
        CONVERT(INT, LEFT(@FiscalYearCode, 2)),
        1);
END;
GO

-- Escapes LIKE wildcards so user input is matched literally. Use with ESCAPE '\'.
CREATE OR ALTER FUNCTION dbo.fn_EscapeLike (@Value NVARCHAR(100))
RETURNS NVARCHAR(200)
WITH SCHEMABINDING
AS
BEGIN
    RETURN REPLACE(REPLACE(REPLACE(REPLACE(@Value, N'\', N'\\'), N'%', N'\%'), N'_', N'\_'), N'[', N'\[');
END;
GO
