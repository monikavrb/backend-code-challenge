-- Reference data the application needs in every environment. Safe to run repeatedly:
-- it only adds missing rows and never overwrites existing ones.
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET NOCOUNT ON;
GO

-- Role ids are part of the API contract: clients send them when creating a user.
-- Never change or reuse an id; add new roles with the next unused number.
INSERT INTO dbo.Roles (RoleId, RoleName)
SELECT source.RoleId, source.RoleName
FROM (VALUES
    (1, N'Administrator'),
    (2, N'Fleet Manager'),
    (3, N'Technical Superintendent'),
    (4, N'Crewing Officer'),
    (5, N'Accountant')
) AS source (RoleId, RoleName)
WHERE NOT EXISTS (SELECT 1 FROM dbo.Roles AS existing WHERE existing.RoleId = source.RoleId);
GO

-- Rank ids are fixed so every environment has the same ids. Never change or reuse an id;
-- add new ranks with the next unused number. Seniority is set by SeniorityOrder, not the id.
INSERT INTO dbo.Ranks (RankId, RankName, SeniorityOrder)
SELECT source.RankId, source.RankName, source.SeniorityOrder
FROM (VALUES
    ( 1, N'Master',              10),
    ( 2, N'Chief Engineer',      20),
    ( 3, N'Chief Officer',       30),
    ( 4, N'Second Engineer',     40),
    ( 5, N'Second Officer',      50),
    ( 6, N'Third Engineer',      60),
    ( 7, N'Third Officer',       70),
    ( 8, N'Electrical Officer',  80),
    ( 9, N'Bosun',               90),
    (10, N'Able Seaman',        100),
    (11, N'Ordinary Seaman',    110),
    (12, N'Fitter',             120),
    (13, N'Cook',               130),
    (14, N'Messman',            140),
    (15, N'Cadet',              150),
    (16, N'Oiler',              160)
) AS source (RankId, RankName, SeniorityOrder)
WHERE NOT EXISTS (SELECT 1 FROM dbo.Ranks AS existing WHERE existing.RankId = source.RankId);
GO

INSERT INTO dbo.Nationalities (NationalityName)
SELECT source.NationalityName
FROM (VALUES
    (N'Greek'), (N'Mexican'), (N'Filipino'), (N'Indonesian'), (N'Indian'), (N'Ukrainian'),
    (N'Romanian'), (N'Croatian'), (N'Norwegian'), (N'Vietnamese'), (N'Georgian'), (N'Polish')
) AS source (NationalityName)
WHERE NOT EXISTS (SELECT 1 FROM dbo.Nationalities AS existing WHERE existing.NationalityName = source.NationalityName);
GO
