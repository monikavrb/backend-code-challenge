SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

-- RoleId is assigned in the reference data, not by IDENTITY, so every environment
-- has the same ids. Clients send it when creating a user.
CREATE TABLE dbo.Roles
(
    RoleId   TINYINT      NOT NULL,
    RoleName NVARCHAR(50) NOT NULL,

    CONSTRAINT PK_Roles PRIMARY KEY CLUSTERED (RoleId),
    CONSTRAINT UQ_Roles_RoleName UNIQUE (RoleName),
    CONSTRAINT CK_Roles_RoleId_Positive CHECK (RoleId > 0),
    CONSTRAINT CK_Roles_RoleName_NotBlank CHECK (LEN(TRIM(RoleName)) > 0)
);
GO

CREATE TABLE dbo.Users
(
    UserId       INT IDENTITY(1, 1) NOT NULL,
    FullName     NVARCHAR(100)      NOT NULL,
    RoleId       TINYINT            NOT NULL,
    CreatedAtUtc DATETIME2(0)       NOT NULL CONSTRAINT DF_Users_CreatedAtUtc DEFAULT (SYSUTCDATETIME()),

    CONSTRAINT PK_Users PRIMARY KEY CLUSTERED (UserId),
    CONSTRAINT FK_Users_Roles FOREIGN KEY (RoleId) REFERENCES dbo.Roles (RoleId),
    CONSTRAINT CK_Users_FullName_NotBlank CHECK (LEN(TRIM(FullName)) > 0)
);
GO

CREATE INDEX IX_Users_RoleId ON dbo.Users (RoleId);
GO

-- FiscalYearCode is MMMM: start month followed by end month. The list below is
-- the complete set of twelve-month calendars, so any other value is invalid.
CREATE TABLE dbo.Ships
(
    ShipCode       VARCHAR(10)   NOT NULL,
    ShipName       NVARCHAR(100) NOT NULL,
    FiscalYearCode CHAR(4)       NOT NULL,
    Status         VARCHAR(8)    NOT NULL CONSTRAINT DF_Ships_Status DEFAULT ('Active'),
    CreatedAtUtc   DATETIME2(0)  NOT NULL CONSTRAINT DF_Ships_CreatedAtUtc DEFAULT (SYSUTCDATETIME()),

    CONSTRAINT PK_Ships PRIMARY KEY CLUSTERED (ShipCode),
    CONSTRAINT CK_Ships_ShipCode CHECK (LEN(ShipCode) > 0 AND ShipCode COLLATE Latin1_General_BIN2 NOT LIKE '%[^A-Za-z0-9]%'),
    CONSTRAINT CK_Ships_ShipName_NotBlank CHECK (LEN(TRIM(ShipName)) > 0),
    CONSTRAINT CK_Ships_Status CHECK (Status IN ('Active', 'Inactive')),
    CONSTRAINT CK_Ships_FiscalYearCode CHECK (FiscalYearCode IN
    (
        '0112', '0201', '0302', '0403', '0504', '0605',
        '0706', '0807', '0908', '1009', '1110', '1211'
    ))
);
GO

CREATE INDEX IX_Ships_Status ON dbo.Ships (Status) INCLUDE (ShipName, FiscalYearCode);
GO

CREATE TABLE dbo.UserShips
(
    UserId        INT          NOT NULL,
    ShipCode      VARCHAR(10)  NOT NULL,
    AssignedAtUtc DATETIME2(0) NOT NULL CONSTRAINT DF_UserShips_AssignedAtUtc DEFAULT (SYSUTCDATETIME()),

    CONSTRAINT PK_UserShips PRIMARY KEY CLUSTERED (UserId, ShipCode),
    CONSTRAINT FK_UserShips_Users FOREIGN KEY (UserId) REFERENCES dbo.Users (UserId),
    CONSTRAINT FK_UserShips_Ships FOREIGN KEY (ShipCode) REFERENCES dbo.Ships (ShipCode)
);
GO

CREATE INDEX IX_UserShips_ShipCode ON dbo.UserShips (ShipCode);
GO
