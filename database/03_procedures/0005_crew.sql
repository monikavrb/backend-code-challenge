SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

-- Crew currently Onboard or Relief Due on an active ship. Rank is the rank served on the
-- contract (CrewServiceHistory.RankId), not CrewMembers.CurrentRankId.
--
-- @SortBy        NULL (rank seniority), RankName, CrewMemberId, FirstName, LastName,
--                Age, Nationality, SignOnDate or Status
-- @SortDirection ASC or DESC
-- @Search        Matched literally against every column except Status. Dates match as
--                '05 Apr 2025' or '2025-04-05', in whole or in part. Age matches exactly.
-- @AsOfDate      Defaults to the current UTC date; supplied by tests.
--
-- Whitelisted parameters and @ShipCode are wider than their valid values so that oversized
-- input is rejected, not silently truncated into a valid value; see dbo.usp_ValidateShipCode.
-- All SQL is static. The sort column only selects a CASE branch and never becomes SQL text.
CREATE OR ALTER PROCEDURE api.Crew_ListByShip
    @ShipCode      VARCHAR(11),
    @PageNumber    INT = 1,
    @PageSize      INT = 20,
    @SortBy        VARCHAR(50) = NULL,
    @SortDirection VARCHAR(50) = 'ASC',
    @Search        NVARCHAR(100) = NULL,
    @AsOfDate      DATE = NULL,
    @TotalCount    INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;

    EXEC dbo.usp_ValidatePaging @PageNumber, @PageSize;

    SET @SortDirection = UPPER(COALESCE(@SortDirection, 'ASC'));

    IF @SortDirection NOT IN ('ASC', 'DESC')
        THROW 50400, 'Sort direction must be ASC or DESC.', 1;

    IF @SortBy IS NOT NULL AND @SortBy NOT IN
    (
        'RankName', 'CrewMemberId', 'FirstName', 'LastName',
        'Age', 'Nationality', 'SignOnDate', 'Status'
    )
        THROW 50400, 'Sort column is not supported.', 1;

    EXEC dbo.usp_ValidateShipCode @ShipCode;
    EXEC dbo.usp_EnsureShipIsActive @ShipCode;

    SET @AsOfDate = COALESCE(@AsOfDate, CONVERT(DATE, SYSUTCDATETIME()));
    SET @Search = NULLIF(TRIM(@Search), N'');

    DECLARE @Pattern NVARCHAR(202) = N'%' + dbo.fn_EscapeLike(@Search) + N'%';

    CREATE TABLE #Crew
    (
        ServiceHistoryId INT           NOT NULL PRIMARY KEY,
        RankName         NVARCHAR(50)  NOT NULL,
        SeniorityOrder   SMALLINT      NOT NULL,
        CrewMemberId     VARCHAR(10)   NOT NULL,
        FirstName        NVARCHAR(50)  NOT NULL,
        LastName         NVARCHAR(50)  NOT NULL,
        Age              INT           NOT NULL,
        Nationality      NVARCHAR(60)  NOT NULL,
        SignOnDate       DATE          NOT NULL,
        SignOnDateText   NVARCHAR(11)  NOT NULL,
        Status           VARCHAR(10)   NOT NULL
    );

    INSERT INTO #Crew
    (
        ServiceHistoryId, RankName, SeniorityOrder, CrewMemberId, FirstName, LastName,
        Age, Nationality, SignOnDate, SignOnDateText, Status
    )
    SELECT
        service.ServiceHistoryId,
        ranks.RankName,
        ranks.SeniorityOrder,
        member.CrewMemberId,
        member.FirstName,
        member.LastName,
        dbo.fn_AgeInYears(member.BirthDate, @AsOfDate),
        nationality.NationalityName,
        service.SignOnDate,
        FORMAT(service.SignOnDate, 'dd MMM yyyy', 'en-US'),
        dbo.fn_CrewServiceStatus(service.SignOnDate, service.SignOffDate, service.EndOfContractDate, @AsOfDate)
    FROM dbo.CrewServiceHistory AS service
    INNER JOIN dbo.CrewMembers AS member ON member.CrewMemberId = service.CrewMemberId
    INNER JOIN dbo.Nationalities AS nationality ON nationality.NationalityId = member.NationalityId
    INNER JOIN dbo.Ranks AS ranks ON ranks.RankId = service.RankId
    WHERE service.ShipCode = @ShipCode
      AND service.SignOffDate IS NULL
      AND service.SignOnDate <= @AsOfDate;

    -- Filtering the few rows of one ship keeps each search rule readable.
    DELETE FROM #Crew
    WHERE Status NOT IN ('Onboard', 'Relief Due')
       OR (@Search IS NOT NULL
           AND RankName NOT LIKE @Pattern ESCAPE N'\'
           AND CrewMemberId NOT LIKE @Pattern ESCAPE N'\'
           AND FirstName NOT LIKE @Pattern ESCAPE N'\'
           AND LastName NOT LIKE @Pattern ESCAPE N'\'
           AND Nationality NOT LIKE @Pattern ESCAPE N'\'
           AND SignOnDateText NOT LIKE @Pattern ESCAPE N'\'
           AND CONVERT(NCHAR(10), SignOnDate, 23) NOT LIKE @Pattern ESCAPE N'\'
           AND CONVERT(NVARCHAR(11), Age) <> @Search);

    SELECT @TotalCount = COUNT(*) FROM #Crew;

    SELECT
        crew.RankName,
        crew.CrewMemberId,
        crew.FirstName,
        crew.LastName,
        crew.Age,
        crew.Nationality,
        crew.SignOnDate,
        crew.SignOnDateText,
        crew.Status
    FROM #Crew AS crew
    CROSS APPLY
    (
        SELECT
            CASE @SortBy
                WHEN 'RankName' THEN crew.RankName
                WHEN 'CrewMemberId' THEN CONVERT(NVARCHAR(60), crew.CrewMemberId)
                WHEN 'FirstName' THEN crew.FirstName
                WHEN 'LastName' THEN crew.LastName
                WHEN 'Nationality' THEN crew.Nationality
                WHEN 'Status' THEN CONVERT(NVARCHAR(60), crew.Status)
            END AS SortText,
            CASE
                WHEN @SortBy = 'Age' THEN crew.Age
                WHEN @SortBy = 'SignOnDate' THEN DATEDIFF(DAY, '19000101', crew.SignOnDate)
                WHEN @SortBy IS NULL THEN CONVERT(INT, crew.SeniorityOrder)
            END AS SortNumber
    ) AS sortKey
    ORDER BY
        CASE WHEN @SortDirection = 'ASC' THEN sortKey.SortText END ASC,
        CASE WHEN @SortDirection = 'DESC' THEN sortKey.SortText END DESC,
        CASE WHEN @SortDirection = 'ASC' THEN sortKey.SortNumber END ASC,
        CASE WHEN @SortDirection = 'DESC' THEN sortKey.SortNumber END DESC,
        crew.SeniorityOrder,
        crew.CrewMemberId,
        crew.ServiceHistoryId
    OFFSET (CONVERT(BIGINT, @PageNumber) - 1) * @PageSize ROWS
    FETCH NEXT @PageSize ROWS ONLY;
END;
GO
