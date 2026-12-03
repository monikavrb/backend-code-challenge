SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

-- Idempotent: assigning the same ship again succeeds with @Created = 0.
-- @ShipCode is one character wider than the column; see dbo.usp_ValidateShipCode.
CREATE OR ALTER PROCEDURE api.UserShip_Assign
    @UserId   INT,
    @ShipCode VARCHAR(11),
    @Created  BIT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    SET @Created = 0;

    EXEC dbo.usp_ValidateShipCode @ShipCode;

    IF NOT EXISTS (SELECT 1 FROM dbo.Users WHERE UserId = @UserId)
        THROW 50404, 'User was not found.', 1;

    EXEC dbo.usp_EnsureShipIsActive @ShipCode;

    -- The range lock stops two concurrent calls from both inserting the row.
    INSERT INTO dbo.UserShips (UserId, ShipCode)
    SELECT @UserId, ship.ShipCode
    FROM dbo.Ships AS ship
    WHERE ship.ShipCode = @ShipCode
      AND NOT EXISTS
      (
          SELECT 1
          FROM dbo.UserShips AS existing WITH (UPDLOCK, HOLDLOCK)
          WHERE existing.UserId = @UserId
            AND existing.ShipCode = @ShipCode
      );

    SET @Created = CASE WHEN @@ROWCOUNT = 1 THEN 1 ELSE 0 END;
END;
GO

-- @ShipCode is one character wider than the column; see dbo.usp_ValidateShipCode.
CREATE OR ALTER PROCEDURE api.UserShip_Unassign
    @UserId   INT,
    @ShipCode VARCHAR(11)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    EXEC dbo.usp_ValidateShipCode @ShipCode;

    DELETE FROM dbo.UserShips
    WHERE UserId = @UserId
      AND ShipCode = @ShipCode;

    IF @@ROWCOUNT = 0
        THROW 50404, 'The ship is not assigned to this user.', 1;
END;
GO

-- @Status NULL returns assigned ships of every status.
CREATE OR ALTER PROCEDURE api.UserShip_ListByUser
    @UserId     INT,
    @Status     VARCHAR(50) = NULL,
    @PageNumber INT = 1,
    @PageSize   INT = 20,
    @TotalCount INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;

    EXEC dbo.usp_ValidatePaging @PageNumber, @PageSize;
    EXEC dbo.usp_ValidateShipStatus @Status;

    IF NOT EXISTS (SELECT 1 FROM dbo.Users WHERE UserId = @UserId)
        THROW 50404, 'User was not found.', 1;

    SELECT @TotalCount = COUNT(*)
    FROM dbo.UserShips AS assignment
    INNER JOIN dbo.Ships AS ship ON ship.ShipCode = assignment.ShipCode
    WHERE assignment.UserId = @UserId
      AND (@Status IS NULL OR ship.Status = @Status);

    SELECT ship.ShipCode, ship.ShipName, ship.FiscalYearCode, ship.Status
    FROM dbo.UserShips AS assignment
    INNER JOIN dbo.Ships AS ship ON ship.ShipCode = assignment.ShipCode
    WHERE assignment.UserId = @UserId
      AND (@Status IS NULL OR ship.Status = @Status)
    ORDER BY ship.ShipCode
    OFFSET (CONVERT(BIGINT, @PageNumber) - 1) * @PageSize ROWS
    FETCH NEXT @PageSize ROWS ONLY;
END;
GO
