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
