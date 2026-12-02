-- The [api] schema holds only the stored procedures the application may call.
-- Tables and helper functions stay in [dbo]. Both schemas share an owner, so
-- ownership chaining lets a caller with EXECUTE on [api] run the procedures
-- without any rights on the underlying tables.
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

CREATE SCHEMA api AUTHORIZATION dbo;
GO
