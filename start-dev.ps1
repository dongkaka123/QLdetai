# =============================================================================
# Kịch bản khởi chạy một chạm: SQL Server LocalDB + Backend ASP.NET Core 8 + React
# Cách chạy: powershell -ExecutionPolicy Bypass -File "D:\QL_DETAI_NCKH\src\start-dev.ps1"
# =============================================================================

$ErrorActionPreference = 'Stop'
$Root = Split-Path -Parent $MyInvocation.MyCommand.Path

Write-Host "1. Khoi dong SQL Server LocalDB (MSSQLLocalDB)..." -ForegroundColor Cyan
sqllocaldb start MSSQLLocalDB

$dbExists = sqlcmd -I -f 65001 -S "(localdb)\MSSQLLocalDB" -h -1 -Q "SET NOCOUNT ON; SELECT CASE WHEN DB_ID('QL_DeTai_NCKH') IS NOT NULL THEN 1 ELSE 0 END;"
if ($dbExists.Trim() -ne "1") {
    Write-Host "   Chua co CSDL QL_DeTai_NCKH -> Dang khoi tao 45 bang & du lieu mau..." -ForegroundColor Yellow
    sqlcmd -I -f 65001 -b -S "(localdb)\MSSQLLocalDB" -i "$Root\database\01_schema_45_tables.sql"
    sqlcmd -I -f 65001 -b -S "(localdb)\MSSQLLocalDB" -i "$Root\database\02_constraints_indexes_triggers.sql"
    sqlcmd -I -f 65001 -b -S "(localdb)\MSSQLLocalDB" -i "$Root\database\03_seed_mta_data.sql"
}

Write-Host "2. Khoi dong Backend ASP.NET Core 8 API tai http://localhost:5180 ..." -ForegroundColor Cyan
Start-Process powershell -ArgumentList "-NoExit", "-Command", "Set-Location '$Root\backend\QLDeTaiNCKH.Api'; dotnet run --urls http://localhost:5180"

Write-Host "3. Khoi dong Frontend React + Vite tai http://localhost:5173 ..." -ForegroundColor Cyan
Start-Process powershell -ArgumentList "-NoExit", "-Command", "Set-Location '$Root\frontend'; npm.cmd run dev"

Write-Host "Hoan tat! Mo trinh duyet tai: http://localhost:5173 (Swagger API: http://localhost:5180/swagger)" -ForegroundColor Green
