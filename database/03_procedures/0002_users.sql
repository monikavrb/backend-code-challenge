SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

CREATE OR ALTER PROCEDURE api.Role_List
AS
BEGIN
    SET NOCOUNT ON;

    SELECT RoleId, RoleName
    FROM dbo.Roles
    ORDER BY RoleName;
END;
GO

CREATE OR ALTER PROCEDURE api.User_GetById
    @UserId INT
AS
BEGIN
    SET NOCOUNT ON;

    IF NOT EXISTS (SELECT 1 FROM dbo.Users WHERE UserId = @UserId)
        THROW 50404, 'User was not found.', 1;

    SELECT users.UserId, users.FullName, users.RoleId, roles.RoleName, users.CreatedAtUtc
    FROM dbo.Users AS users
    INNER JOIN dbo.Roles AS roles ON roles.RoleId = users.RoleId
    WHERE users.UserId = @UserId;
END;
GO

-- @RoleId is wider than the column so an out-of-range value is reported as an
-- unknown role instead of an arithmetic overflow.
CREATE OR ALTER PROCEDURE api.User_Create
    @FullName NVARCHAR(100),
    @RoleId   INT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    SET @FullName = TRIM(@FullName);

    IF @FullName IS NULL OR @FullName = N''
        THROW 50400, 'Name is required.', 1;

    IF NOT EXISTS (SELECT 1 FROM dbo.Roles WHERE RoleId = @RoleId)
        THROW 50400, 'Role does not exist.', 1;

    INSERT INTO dbo.Users (FullName, RoleId)
    VALUES (@FullName, @RoleId);

    DECLARE @UserId INT = CONVERT(INT, SCOPE_IDENTITY());

    EXEC api.User_GetById @UserId = @UserId;
END;
GO

CREATE OR ALTER PROCEDURE api.User_List
    @PageNumber INT = 1,
    @PageSize   INT = 20,
    @TotalCount INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;

    EXEC dbo.usp_ValidatePaging @PageNumber, @PageSize;

    SELECT @TotalCount = COUNT(*) FROM dbo.Users;

    SELECT users.UserId, users.FullName, users.RoleId, roles.RoleName, users.CreatedAtUtc
    FROM dbo.Users AS users
    INNER JOIN dbo.Roles AS roles ON roles.RoleId = users.RoleId
    ORDER BY users.UserId
    OFFSET (CONVERT(BIGINT, @PageNumber) - 1) * @PageSize ROWS
    FETCH NEXT @PageSize ROWS ONLY;
END;
GO
