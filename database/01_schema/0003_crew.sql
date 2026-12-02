SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

CREATE TABLE dbo.Nationalities
(
    NationalityId   SMALLINT IDENTITY(1, 1) NOT NULL,
    NationalityName NVARCHAR(60)            NOT NULL,

    CONSTRAINT PK_Nationalities PRIMARY KEY CLUSTERED (NationalityId),
    CONSTRAINT UQ_Nationalities_NationalityName UNIQUE (NationalityName)
);
GO

-- RankId is assigned in the reference data, not by IDENTITY, so every environment
-- has the same ids. SeniorityOrder drives the default crew list order (1 = most senior).
CREATE TABLE dbo.Ranks
(
    RankId         SMALLINT     NOT NULL,
    RankName       NVARCHAR(50) NOT NULL,
    SeniorityOrder SMALLINT     NOT NULL,

    CONSTRAINT PK_Ranks PRIMARY KEY CLUSTERED (RankId),
    CONSTRAINT UQ_Ranks_RankName UNIQUE (RankName),
    CONSTRAINT UQ_Ranks_SeniorityOrder UNIQUE (SeniorityOrder),
    CONSTRAINT CK_Ranks_RankId_Positive CHECK (RankId > 0),
    CONSTRAINT CK_Ranks_SeniorityOrder CHECK (SeniorityOrder > 0)
);
GO

-- Rank is stored twice because it answers two questions, and the values may differ:
--   CrewMembers.CurrentRankId     the rank a person holds in general, contract or not
--   CrewServiceHistory.RankId     the rank served on one contract
-- Anything about a ship or a contract uses the service rank. A promotion changes
-- CurrentRankId only, so past contracts keep the rank that was served. Differences are
-- valid (past contracts, acting ranks, planned promotions), so nothing forces a match.
CREATE TABLE dbo.CrewMembers
(
    CrewMemberId  VARCHAR(10)  NOT NULL,
    FirstName     NVARCHAR(50) NOT NULL,
    LastName      NVARCHAR(50) NOT NULL,
    BirthDate     DATE         NOT NULL,
    NationalityId SMALLINT     NOT NULL,
    CurrentRankId SMALLINT     NOT NULL,

    CONSTRAINT PK_CrewMembers PRIMARY KEY CLUSTERED (CrewMemberId),
    CONSTRAINT FK_CrewMembers_Nationalities FOREIGN KEY (NationalityId) REFERENCES dbo.Nationalities (NationalityId),
    CONSTRAINT FK_CrewMembers_Ranks FOREIGN KEY (CurrentRankId) REFERENCES dbo.Ranks (RankId),
    CONSTRAINT CK_CrewMembers_CrewMemberId CHECK (LEN(CrewMemberId) > 0 AND CrewMemberId COLLATE Latin1_General_BIN2 NOT LIKE '%[^A-Za-z0-9]%'),
    CONSTRAINT CK_CrewMembers_FirstName_NotBlank CHECK (LEN(TRIM(FirstName)) > 0),
    CONSTRAINT CK_CrewMembers_LastName_NotBlank CHECK (LEN(TRIM(LastName)) > 0),
    CONSTRAINT CK_CrewMembers_BirthDate CHECK (BirthDate >= '1900-01-01')
);
GO

CREATE INDEX IX_CrewMembers_NationalityId ON dbo.CrewMembers (NationalityId);
GO

CREATE INDEX IX_CrewMembers_CurrentRankId ON dbo.CrewMembers (CurrentRankId);
GO

-- Status (Onboard, Planned, Relief Due, Signed Off) depends on the current date,
-- so it is derived by dbo.fn_CrewServiceStatus and never stored.
CREATE TABLE dbo.CrewServiceHistory
(
    ServiceHistoryId  INT IDENTITY(1, 1) NOT NULL,
    CrewMemberId      VARCHAR(10)        NOT NULL,
    RankId            SMALLINT           NOT NULL,
    ShipCode          VARCHAR(10)        NOT NULL,
    SignOnDate        DATE               NOT NULL,
    SignOffDate       DATE               NULL,
    EndOfContractDate DATE               NOT NULL,

    CONSTRAINT PK_CrewServiceHistory PRIMARY KEY CLUSTERED (ServiceHistoryId),
    CONSTRAINT UQ_CrewServiceHistory_Member_Ship_SignOn UNIQUE (CrewMemberId, ShipCode, SignOnDate),
    CONSTRAINT FK_CrewServiceHistory_CrewMembers FOREIGN KEY (CrewMemberId) REFERENCES dbo.CrewMembers (CrewMemberId),
    CONSTRAINT FK_CrewServiceHistory_Ranks FOREIGN KEY (RankId) REFERENCES dbo.Ranks (RankId),
    CONSTRAINT FK_CrewServiceHistory_Ships FOREIGN KEY (ShipCode) REFERENCES dbo.Ships (ShipCode),
    CONSTRAINT CK_CrewServiceHistory_SignOff CHECK (SignOffDate >= SignOnDate),
    CONSTRAINT CK_CrewServiceHistory_EndOfContract CHECK (EndOfContractDate >= SignOnDate)
);
GO

-- The crew list only ever reads open service rows for one ship.
CREATE INDEX IX_CrewServiceHistory_Ship_Open
    ON dbo.CrewServiceHistory (ShipCode, SignOnDate)
    INCLUDE (CrewMemberId, RankId, EndOfContractDate, SignOffDate)
    WHERE SignOffDate IS NULL;
GO

CREATE INDEX IX_CrewServiceHistory_RankId ON dbo.CrewServiceHistory (RankId);
GO
