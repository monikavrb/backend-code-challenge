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

-- Both parameters are wider than their columns. @RoleId is INT so an out-of-range value
-- is reported as an unknown role instead of an arithmetic overflow. @FullName has one
-- character to spare: SQL Server silently cuts a value that is too long for a parameter,
-- so with NVARCHAR(100) a longer name would be stored cut short. Any name that is too
-- long now arrives with 101 characters and is rejected.
-- The length is checked before trimming: a space followed by 150 letters arrives as a
-- space and 100 letters, which would pass once trimmed. LEN ignores trailing spaces,
-- which are trimmed anyway, but counts leading ones, as the API does.
CREATE OR ALTER PROCEDURE api.User_Create
    @FullName NVARCHAR(101),
    @RoleId   INT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF LEN(@FullName) > 100
        THROW 50400, 'Name must be 100 characters or fewer.', 1;

    SET @FullName = TRIM(@FullName);

    IF @FullName IS NULL OR @FullName = N''
        THROW 50400, 'Name is required.', 1;

    -- Same rule as PersonNameAttribute: Latin letters, accented ones included, and spaces.
    -- Accented letters are U+00C0 to U+024F without U+00D7 (×) and U+00F7 (÷). The binary
    -- collation compares code points, so each range means exactly those characters.
    -- NCHAR keeps this file plain ASCII.
    DECLARE @NotALetterOrSpace NVARCHAR(50) =
        N'%[^A-Za-z'
        + NCHAR(0x00C0) + N'-' + NCHAR(0x00D6)
        + NCHAR(0x00D8) + N'-' + NCHAR(0x00F6)
        + NCHAR(0x00F8) + N'-' + NCHAR(0x024F)
        + N' ]%';

    IF @FullName COLLATE Latin1_General_BIN2 LIKE @NotALetterOrSpace
        THROW 50400, 'Name may contain only letters and spaces.', 1;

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
