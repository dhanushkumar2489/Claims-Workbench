/*
    01_create_database.sql
    Creates the ClaimsWorkbench database on SQL Server LocalDB.

    Run once, before the first start of the API:
        sqlcmd -S "(localdb)\MSSQLLocalDB" -i database\01_create_database.sql

    Safe to re-run: does nothing if the database already exists.
*/
USE master;
GO

IF DB_ID(N'ClaimsWorkbench') IS NULL
BEGIN
    CREATE DATABASE ClaimsWorkbench;
    PRINT 'Database ClaimsWorkbench created.';
END
ELSE
BEGIN
    PRINT 'Database ClaimsWorkbench already exists - skipped.';
END
GO
