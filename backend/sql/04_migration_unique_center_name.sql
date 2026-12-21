-- =============================================================================
-- Migration: unique active centre name
-- For databases created before UX_VaccinationCenter_Name_Active was added to
-- 01_schema.sql. Safe to run more than once. Run with sqlcmd -I.
-- =============================================================================

USE VaxTraceDB;
GO

IF EXISTS (
    SELECT CenterName FROM dbo.VaccinationCenter
    WHERE IsActive = 1
    GROUP BY CenterName HAVING COUNT(*) > 1
)
BEGIN
    -- Resolve duplicates first: keep the lowest CenterID, deactivate the rest.
    RAISERROR('Duplicate active centre names exist. Resolve them before creating the index.', 16, 1);
    SELECT CenterName, COUNT(*) AS ActiveRows
    FROM dbo.VaccinationCenter
    WHERE IsActive = 1
    GROUP BY CenterName HAVING COUNT(*) > 1;
END
ELSE IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE name = 'UX_VaccinationCenter_Name_Active'
      AND object_id = OBJECT_ID('dbo.VaccinationCenter')
)
BEGIN
    CREATE UNIQUE NONCLUSTERED INDEX UX_VaccinationCenter_Name_Active
        ON dbo.VaccinationCenter (CenterName)
        WHERE IsActive = 1;
    PRINT 'Created UX_VaccinationCenter_Name_Active.';
END
ELSE
    PRINT 'UX_VaccinationCenter_Name_Active already exists.';
GO
