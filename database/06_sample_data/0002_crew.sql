-- Crew for six ships. Values are calculated from fixed lists, so every run on the same
-- day produces the same rows. Service dates are relative to the day of deployment so
-- that all four statuses appear; CREW001 and CREW002 keep the dates given in the brief.
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET NOCOUNT ON;
GO

-- Day offsets from today. SignOffOffset is NULL for anyone who has not signed off.
CREATE TABLE #Slots
(
    SlotNo        INT          NOT NULL PRIMARY KEY,
    RankName      NVARCHAR(50) NOT NULL,
    SignOnOffset  INT          NOT NULL,
    EndOffset     INT          NOT NULL,
    SignOffOffset INT          NULL
);

INSERT INTO #Slots (SlotNo, RankName, SignOnOffset, EndOffset, SignOffOffset)
VALUES
    -- Onboard, contract still running
    ( 1, N'Master',              -60,  120, NULL),
    ( 2, N'Chief Engineer',      -75,  105, NULL),
    ( 3, N'Chief Officer',       -90,   90, NULL),
    ( 4, N'Cadet',               -45,  135, NULL),
    ( 6, N'Second Engineer',    -100,   80, NULL),
    ( 7, N'Second Officer',     -110,   70, NULL),
    ( 8, N'Third Engineer',      -50,  130, NULL),
    ( 9, N'Third Officer',       -65,  115, NULL),
    (10, N'Electrical Officer',  -80,  100, NULL),
    (11, N'Bosun',              -120,   60, NULL),
    (12, N'Able Seaman',        -130,   50, NULL),
    (13, N'Able Seaman',         -40,  140, NULL),
    (14, N'Able Seaman',         -70,  110, NULL),
    (15, N'Ordinary Seaman',     -85,   95, NULL),
    (16, N'Ordinary Seaman',     -95,   85, NULL),
    (17, N'Fitter',              -55,  125, NULL),
    (18, N'Oiler',              -105,   75, NULL),
    -- Up to 30 days past the end of contract: still Onboard
    (19, N'Cook',               -190,   -6, NULL),
    (20, N'Messman',            -200,  -18, NULL),
    -- More than 30 days past the end of contract: Relief Due
    ( 5, N'Oiler',              -230,  -50, NULL),
    (21, N'Able Seaman',        -240,  -60, NULL),
    (22, N'Cadet',              -225,  -40, NULL),
    -- Planned reliefs
    (23, N'Oiler',                 7,  187, NULL),
    (24, N'Able Seaman',          10,  190, NULL),
    (25, N'Cadet',                14,  194, NULL),
    -- Signed off: predecessors of slots 6 to 13, with a three-day handover overlap
    (26, N'Second Engineer',    -280, -100,  -97),
    (27, N'Second Officer',     -290, -110, -107),
    (28, N'Third Engineer',     -230,  -50,  -47),
    (29, N'Third Officer',      -245,  -65,  -62),
    (30, N'Electrical Officer', -260,  -80,  -77),
    (31, N'Bosun',              -300, -120, -117),
    (32, N'Able Seaman',        -310, -130, -127),
    (33, N'Able Seaman',        -220,  -40,  -37);

CREATE TABLE #FirstNames (NameNo INT NOT NULL PRIMARY KEY, FirstName NVARCHAR(50) NOT NULL);

INSERT INTO #FirstNames (NameNo, FirstName)
VALUES
    ( 0, N'Andreas'), ( 1, N'Miguel'),  ( 2, N'Jose'),    ( 3, N'Budi'),    ( 4, N'Rajesh'),  ( 5, N'Oleksandr'),
    ( 6, N'Mihai'),   ( 7, N'Ivan'),    ( 8, N'Lars'),    ( 9, N'Minh'),    (10, N'Giorgi'),  (11, N'Piotr'),
    (12, N'Nikos'),   (13, N'Carlos'),  (14, N'Ramon'),   (15, N'Agus'),    (16, N'Sanjay'),  (17, N'Dmytro'),
    (18, N'Stefan'),  (19, N'Marko'),   (20, N'Erik'),    (21, N'Quang'),   (22, N'Levan'),   (23, N'Adam'),
    (24, N'Yannis'),  (25, N'Luis'),    (26, N'Antonio'), (27, N'Wayan'),   (28, N'Vikram'),  (29, N'Serhii'),
    (30, N'Andrei'),  (31, N'Luka'),    (32, N'Olav'),    (33, N'Tuan'),    (34, N'Davit'),   (35, N'Marek');

CREATE TABLE #LastNames (NameNo INT NOT NULL PRIMARY KEY, LastName NVARCHAR(50) NOT NULL);

INSERT INTO #LastNames (NameNo, LastName)
VALUES
    ( 0, N'Papadakis'), ( 1, N'Hernandez'), ( 2, N'Santos'),    ( 3, N'Wijaya'),   ( 4, N'Sharma'),   ( 5, N'Kovalenko'),
    ( 6, N'Popescu'),   ( 7, N'Horvat'),    ( 8, N'Hansen'),    ( 9, N'Nguyen'),   (10, N'Beridze'),  (11, N'Kowalski'),
    (12, N'Georgiou'),  (13, N'Ramirez'),   (14, N'Cruz'),      (15, N'Santoso'),  (16, N'Patel'),    (17, N'Shevchenko'),
    (18, N'Ionescu'),   (19, N'Babic'),     (20, N'Olsen'),     (21, N'Tran'),     (22, N'Kapanadze'),(23, N'Nowak'),
    (24, N'Dimitriou'), (25, N'Torres'),    (26, N'Reyes'),     (27, N'Pratama'),  (28, N'Nair'),     (29, N'Bondarenko'),
    (30, N'Dumitru'),   (31, N'Maric'),     (32, N'Berg'),      (33, N'Le'),       (34, N'Lomidze'),  (35, N'Wisniewski'),
    (36, N'Andersen');

-- Active ships use all 33 slots; inactive ships only have past crew (slots 1 to 22).
CREATE TABLE #Roster
(
    CrewNo       INT         NOT NULL PRIMARY KEY,
    CrewMemberId VARCHAR(10) NOT NULL,
    ShipCode     VARCHAR(10) NOT NULL,
    ShipNo       INT         NOT NULL,
    IsActive     BIT         NOT NULL,
    SlotNo       INT         NOT NULL
);

WITH NumberedShips AS
(
    SELECT
        ShipCode,
        CONVERT(INT, ROW_NUMBER() OVER (ORDER BY ShipCode)) - 1 AS ShipNo,
        CONVERT(BIT, CASE WHEN Status = 'Active' THEN 1 ELSE 0 END) AS IsActive
    FROM dbo.Ships
    WHERE ShipCode IN ('SHIP01', 'SHIP02', 'SHIP03', 'SHIP04', 'SHIP05', 'SHIP06')
),
Numbered AS
(
    SELECT
        CONVERT(INT, ROW_NUMBER() OVER (ORDER BY ship.ShipNo, slot.SlotNo)) AS CrewNo,
        ship.ShipCode,
        ship.ShipNo,
        ship.IsActive,
        slot.SlotNo
    FROM NumberedShips AS ship
    CROSS JOIN #Slots AS slot
    WHERE ship.IsActive = 1 OR slot.SlotNo <= 22
)
INSERT INTO #Roster (CrewNo, CrewMemberId, ShipCode, ShipNo, IsActive, SlotNo)
SELECT CrewNo, 'CREW' + RIGHT('000' + CONVERT(VARCHAR(3), CrewNo), 3), ShipCode, ShipNo, IsActive, SlotNo
FROM Numbered;

-- People named in the brief, then two new hires (CREW177 and CREW178) who hold a rank but
-- have no contract yet.
INSERT INTO dbo.CrewMembers (CrewMemberId, FirstName, LastName, BirthDate, NationalityId, CurrentRankId)
SELECT
    source.CrewMemberId, source.FirstName, source.LastName, source.BirthDate,
    nationality.NationalityId, ranks.RankId
FROM (VALUES
    ('CREW001', N'Soka',     N'Philip',     CONVERT(DATE, '19800730'), N'Greek',    N'Master'),
    ('CREW002', N'Masteros', N'Philip',     CONVERT(DATE, '19800730'), N'Greek',    N'Chief Engineer'),
    ('CREW003', N'John',     N'Masterbear', CONVERT(DATE, '19750312'), N'Greek',    N'Chief Officer'),
    ('CREW004', N'Bob',      N'Marley',     CONVERT(DATE, '19980206'), N'Mexican',  N'Cadet'),
    ('CREW005', N'John',     N'Chena',      CONVERT(DATE, '19950423'), N'Mexican',  N'Oiler'),
    ('CREW177', N'Katya',    N'Melnyk',     CONVERT(DATE, '20040518'), N'Ukrainian', N'Cadet'),
    ('CREW178', N'Arturo',   N'Delgado',    CONVERT(DATE, '19920903'), N'Mexican',  N'Able Seaman')
) AS source (CrewMemberId, FirstName, LastName, BirthDate, NationalityName, RankName)
INNER JOIN dbo.Nationalities AS nationality ON nationality.NationalityName = source.NationalityName
INNER JOIN dbo.Ranks AS ranks ON ranks.RankName = source.RankName;

-- Everyone else. Higher ranks are older. Slot 24 joins as Able Seaman on a planned contract
-- and still holds Ordinary Seaman, so the two ranks differ until the promotion is recorded.
WITH NumberedNationalities AS
(
    SELECT
        NationalityId,
        CONVERT(INT, ROW_NUMBER() OVER (ORDER BY NationalityId)) - 1 AS NationalityNo,
        COUNT(*) OVER () AS NationalityCount
    FROM dbo.Nationalities
)
INSERT INTO dbo.CrewMembers (CrewMemberId, FirstName, LastName, BirthDate, NationalityId, CurrentRankId)
SELECT
    roster.CrewMemberId,
    firstNames.FirstName,
    lastNames.LastName,
    DATEFROMPARTS(
        1966 + ranks.SeniorityOrder / 5 + roster.CrewNo % 8,
        1 + roster.CrewNo % 12,
        1 + (roster.CrewNo * 3) % 28),
    nationality.NationalityId,
    currentRank.RankId
FROM #Roster AS roster
INNER JOIN #Slots AS slot ON slot.SlotNo = roster.SlotNo
INNER JOIN dbo.Ranks AS ranks ON ranks.RankName = slot.RankName COLLATE DATABASE_DEFAULT
INNER JOIN dbo.Ranks AS currentRank
    ON currentRank.RankName = CASE WHEN slot.SlotNo = 24 THEN N'Ordinary Seaman' ELSE slot.RankName END COLLATE DATABASE_DEFAULT
INNER JOIN #FirstNames AS firstNames ON firstNames.NameNo = (roster.CrewNo - 1) % 36
INNER JOIN #LastNames AS lastNames ON lastNames.NameNo = ((roster.CrewNo - 1) * 7) % 37
INNER JOIN NumberedNationalities AS nationality
    ON nationality.NationalityNo = ((roster.CrewNo - 1) * 5) % nationality.NationalityCount
WHERE roster.CrewNo > 5;

-- Service rows taken literally from the brief.
INSERT INTO dbo.CrewServiceHistory (CrewMemberId, RankId, ShipCode, SignOnDate, SignOffDate, EndOfContractDate)
SELECT source.CrewMemberId, ranks.RankId, 'SHIP01', source.SignOnDate, NULL, source.EndOfContractDate
FROM (VALUES
    ('CREW001', N'Master',         CONVERT(DATE, '20250405'), CONVERT(DATE, '20250705')),
    ('CREW002', N'Chief Engineer', CONVERT(DATE, '20250404'), CONVERT(DATE, '20250704'))
) AS source (CrewMemberId, RankName, SignOnDate, EndOfContractDate)
INNER JOIN dbo.Ranks AS ranks ON ranks.RankName = source.RankName;

DECLARE @Today DATE = CONVERT(DATE, SYSUTCDATETIME());

-- Current, planned and recently signed-off crew of active ships. Each ship is shifted by
-- one day so that dates differ between ships without crossing a status boundary.
INSERT INTO dbo.CrewServiceHistory (CrewMemberId, RankId, ShipCode, SignOnDate, SignOffDate, EndOfContractDate)
SELECT
    roster.CrewMemberId,
    ranks.RankId,
    roster.ShipCode,
    DATEADD(DAY, slot.SignOnOffset - roster.ShipNo, @Today),
    DATEADD(DAY, slot.SignOffOffset - roster.ShipNo, @Today),
    DATEADD(DAY, slot.EndOffset - roster.ShipNo, @Today)
FROM #Roster AS roster
INNER JOIN #Slots AS slot ON slot.SlotNo = roster.SlotNo
INNER JOIN dbo.Ranks AS ranks ON ranks.RankName = slot.RankName COLLATE DATABASE_DEFAULT
WHERE roster.IsActive = 1
  AND roster.CrewNo > 2;

-- Earlier completed contracts on another active ship, about two years ago. The deck officers
-- have been promoted since, so these rows keep the lower rank they served in at the time.
INSERT INTO dbo.CrewServiceHistory (CrewMemberId, RankId, ShipCode, SignOnDate, SignOffDate, EndOfContractDate)
SELECT
    roster.CrewMemberId,
    ranks.RankId,
    otherShip.ShipCode,
    DATEADD(DAY, -700 - slot.SlotNo, @Today),
    DATEADD(DAY, -520 - slot.SlotNo, @Today),
    DATEADD(DAY, -520 - slot.SlotNo, @Today)
FROM #Roster AS roster
INNER JOIN #Slots AS slot ON slot.SlotNo = roster.SlotNo
INNER JOIN dbo.Ranks AS ranks
    ON ranks.RankName = CASE slot.RankName
                            WHEN N'Second Officer' THEN N'Third Officer'
                            WHEN N'Third Officer' THEN N'Cadet'
                            ELSE slot.RankName
                        END COLLATE DATABASE_DEFAULT
INNER JOIN #Roster AS otherShip
    ON otherShip.ShipNo = (roster.ShipNo + 1) % 4
   AND otherShip.SlotNo = 1
WHERE roster.IsActive = 1
  AND slot.SlotNo BETWEEN 6 AND 11;

-- Inactive ships: everyone signed off before the ship left service.
INSERT INTO dbo.CrewServiceHistory (CrewMemberId, RankId, ShipCode, SignOnDate, SignOffDate, EndOfContractDate)
SELECT
    roster.CrewMemberId,
    ranks.RankId,
    roster.ShipCode,
    DATEADD(DAY, -900 - slot.SlotNo * 2, @Today),
    DATEADD(DAY, -715, @Today),
    DATEADD(DAY, -720, @Today)
FROM #Roster AS roster
INNER JOIN #Slots AS slot ON slot.SlotNo = roster.SlotNo
INNER JOIN dbo.Ranks AS ranks ON ranks.RankName = slot.RankName COLLATE DATABASE_DEFAULT
WHERE roster.IsActive = 0;

DROP TABLE #Roster, #LastNames, #FirstNames, #Slots;
GO
