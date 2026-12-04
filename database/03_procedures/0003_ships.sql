SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

-- @ShipCode is one character wider than the column; see dbo.usp_ValidateShipCode.
CREATE OR ALTER PROCEDURE api.Ship_GetByCode
    @ShipCode VARCHAR(11)
AS
BEGIN
    SET NOCOUNT ON;

    EXEC dbo.usp_ValidateShipCode @ShipCode;

    IF NOT EXISTS (SELECT 1 FROM dbo.Ships WHERE ShipCode = @ShipCode)
        THROW 50404, 'Ship was not found.', 1;

    SELECT ShipCode, ShipName, FiscalYearCode, Status
    FROM dbo.Ships
    WHERE ShipCode = @ShipCode;
END;
GO

-- @ShipCode and @ShipName are one character wider than their columns, so a value that is
-- too long is rejected instead of being silently cut short; see dbo.usp_ValidateShipCode.
-- Neither is trimmed before it is checked: trimming could turn a value that was cut short,
-- such as '  SHIP0912345' arriving as '  SHIP09123', into a valid one. LEN ignores
-- trailing spaces, which are trimmed anyway, but counts leading ones.
CREATE OR ALTER PROCEDURE api.Ship_Create
    @ShipCode       VARCHAR(11),
    @ShipName       NVARCHAR(101),
    @FiscalYearCode CHAR(4),
    @Status         VARCHAR(50) = 'Active'
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    EXEC dbo.usp_ValidateShipCode @ShipCode;

    IF LEN(@ShipName) > 100
        THROW 50400, 'Ship name must be 100 characters or fewer.', 1;

    SET @ShipCode = UPPER(@ShipCode);
    SET @ShipName = TRIM(@ShipName);
    SET @Status = COALESCE(@Status, 'Active');

    BEGIN TRY
        INSERT INTO dbo.Ships (ShipCode, ShipName, FiscalYearCode, Status)
        VALUES (@ShipCode, @ShipName, @FiscalYearCode, @Status);
    END TRY
    BEGIN CATCH
        -- Relying on the constraints keeps this correct under concurrent inserts.
        IF ERROR_NUMBER() IN (2601, 2627)
            THROW 50409, 'A ship with this code already exists.', 1;

        -- NULL in a required column, CHECK violation, or text too long for its column.
        IF ERROR_NUMBER() IN (515, 547, 2628, 8152)
            THROW 50400, 'Ship code, name, fiscal year code or status is invalid.', 1;

        THROW;
    END CATCH;

    EXEC api.Ship_GetByCode @ShipCode = @ShipCode;
END;
GO

-- @Status NULL returns ships of every status.
CREATE OR ALTER PROCEDURE api.Ship_List
    @Status     VARCHAR(50) = NULL,
    @PageNumber INT = 1,
    @PageSize   INT = 20,
    @TotalCount INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;

    EXEC dbo.usp_ValidatePaging @PageNumber, @PageSize;
    EXEC dbo.usp_ValidateShipStatus @Status;

    SELECT @TotalCount = COUNT(*)
    FROM dbo.Ships
    WHERE @Status IS NULL OR Status = @Status;

    SELECT ShipCode, ShipName, FiscalYearCode, Status
    FROM dbo.Ships
    WHERE @Status IS NULL OR Status = @Status
    ORDER BY ShipCode
    OFFSET (CONVERT(BIGINT, @PageNumber) - 1) * @PageSize ROWS
    FETCH NEXT @PageSize ROWS ONLY;
END;
GO
