SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET NOCOUNT ON;
GO

INSERT INTO dbo.Ships (ShipCode, ShipName, FiscalYearCode, Status)
VALUES
    ('SHIP01', N'Flying Dutchman', '0112', 'Active'),
    ('SHIP02', N'Thousand Sunny',  '0403', 'Active'),
    ('SHIP03', N'Northern Star',   '0112', 'Active'),
    ('SHIP04', N'Pacific Pearl',   '0706', 'Active'),
    ('SHIP05', N'Baltic Breeze',   '0403', 'Inactive'),
    ('SHIP06', N'Coral Queen',     '0112', 'Inactive');
GO

INSERT INTO dbo.Users (FullName, RoleId)
SELECT source.FullName, roles.RoleId
FROM (VALUES
    (N'Elena Markou',   N'Administrator'),
    (N'Daniel Reyes',   N'Fleet Manager'),
    (N'Ingrid Solberg', N'Technical Superintendent'),
    (N'Tomas Novak',    N'Crewing Officer'),
    (N'Priya Raman',    N'Accountant')
) AS source (FullName, RoleName)
INNER JOIN dbo.Roles AS roles ON roles.RoleName = source.RoleName;
GO

INSERT INTO dbo.UserShips (UserId, ShipCode)
SELECT users.UserId, source.ShipCode
FROM (VALUES
    (N'Elena Markou',   'SHIP01'), (N'Elena Markou',   'SHIP02'), (N'Elena Markou', 'SHIP03'),
    (N'Elena Markou',   'SHIP04'), (N'Elena Markou',   'SHIP05'), (N'Elena Markou', 'SHIP06'),
    (N'Daniel Reyes',   'SHIP01'), (N'Daniel Reyes',   'SHIP02'),
    (N'Ingrid Solberg', 'SHIP03'), (N'Ingrid Solberg', 'SHIP05'),
    (N'Tomas Novak',    'SHIP01'), (N'Tomas Novak',    'SHIP04')
) AS source (FullName, ShipCode)
INNER JOIN dbo.Users AS users ON users.FullName = source.FullName;
GO
