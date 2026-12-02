SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

-- The application connects as a member of this role. It can execute the [api]
-- procedures and has no rights on any table, so "stored procedures only" is
-- enforced by the database and not just by convention.
IF DATABASE_PRINCIPAL_ID('ship_api_executor') IS NULL
    CREATE ROLE ship_api_executor;
GO

GRANT EXECUTE ON SCHEMA::api TO ship_api_executor;
GO
