@echo off
rem ---------------------------------------------------------------------------
rem  setup-db.cmd
rem  Creates the ClaimsWorkbench database, its tables and the demo data by
rem  running the three SQL scripts in this folder, in order.
rem
rem  Usage (from any folder):
rem      database\setup-db.cmd                      uses (localdb)\MSSQLLocalDB
rem      database\setup-db.cmd "MYPC\SQLEXPRESS"    uses another SQL Server instance
rem
rem  Re-running it resets the database: the tables are dropped, recreated and
rem  re-seeded, so all existing data is lost.
rem ---------------------------------------------------------------------------
setlocal

set "SERVER=%~1"
if "%SERVER%"=="" set "SERVER=(localdb)\MSSQLLocalDB"
set "SCRIPTS=%~dp0"

where sqlcmd >nul 2>&1
if errorlevel 1 (
    echo ERROR: sqlcmd was not found on PATH.
    echo Install the SQL Server command line tools, or run the three .sql files in SSMS / Azure Data Studio.
    exit /b 1
)

if /i "%SERVER%"=="(localdb)\MSSQLLocalDB" (
    echo Starting LocalDB instance MSSQLLocalDB...
    sqllocaldb start MSSQLLocalDB >nul 2>&1
    if errorlevel 1 (
        echo ERROR: Could not start LocalDB. Check that SQL Server LocalDB is installed: sqllocaldb info
        exit /b 1
    )
)

echo.
echo [1/3] Creating database on %SERVER%...
sqlcmd -S "%SERVER%" -b -i "%SCRIPTS%01_create_database.sql" || goto :failed

echo [2/3] Creating tables...
sqlcmd -S "%SERVER%" -d ClaimsWorkbench -b -i "%SCRIPTS%02_create_tables.sql" || goto :failed

echo [3/3] Loading seed data...
sqlcmd -S "%SERVER%" -d ClaimsWorkbench -b -i "%SCRIPTS%03_seed_data.sql" || goto :failed

echo.
echo Done. ClaimsWorkbench is ready on %SERVER%.
exit /b 0

:failed
echo.
echo ERROR: Database setup failed. See the message above.
exit /b 1
