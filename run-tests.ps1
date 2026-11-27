param(
    [switch]$Quick,
    [switch]$Advanced
)

if ($Advanced) {
    & (Join-Path $PSScriptRoot "run-advanced-tests.ps1")
    exit $LASTEXITCODE
}

$ErrorActionPreference = "Stop"
$srcRoot = $PSScriptRoot
$backendDir = Join-Path $srcRoot "backend"
$frontendDir = Join-Path $srcRoot "frontend"

Write-Host "=================================================================" -ForegroundColor Cyan
Write-Host "  KIM TỰ THÁP KIỂM THỬ TỰ ĐỘNG - HỆ THỐNG QUẢN LÝ ĐỀ TÀI NCKH" -ForegroundColor Cyan
Write-Host "=================================================================" -ForegroundColor Cyan

# Nền tảng: Kiểm thử tĩnh & Biên dịch (Static Type & Build Gate)
Write-Host "`n[0/4] Kiểm thử tĩnh & Đóng gói (TypeScript + Vite + .NET 8 Build)..." -ForegroundColor Yellow
Push-Location $frontendDir
npm.cmd run build
if ($LASTEXITCODE -ne 0) { Pop-Location; exit 1 }
Pop-Location

Push-Location $backendDir
$apiRunning = Get-Process -Name "QLDeTaiNCKH.Api" -ErrorAction SilentlyContinue
if ($null -eq $apiRunning) {
    dotnet build --no-restore -v quiet
} else {
    # Nếu máy chủ API đang chạy trực tiếp, biên dịch dự án Test mà không khóa tệp .exe đang mở
    dotnet build "QLDeTaiNCKH.Tests\QLDeTaiNCKH.Tests.csproj" --no-restore -p:BuildProjectReferences=false -v quiet
}
if ($LASTEXITCODE -ne 0) { Pop-Location; exit 1 }
Pop-Location

# Tầng 1: Unit Tests (Vitest Frontend + xUnit Pure Logic)
Write-Host "`n[1/4] Tầng 1 - Unit Tests (Vitest Frontend & xUnit C# Logic/Biên giá trị)..." -ForegroundColor Yellow
Push-Location $frontendDir
npm.cmd run test:unit
if ($LASTEXITCODE -ne 0) { Pop-Location; exit 1 }
Pop-Location

Push-Location $backendDir
dotnet test "QLDeTaiNCKH.Tests\QLDeTaiNCKH.Tests.csproj" --no-build --filter "FullyQualifiedName~QLDeTaiNCKH.Tests.Unit"
if ($LASTEXITCODE -ne 0) { Pop-Location; exit 1 }

# Tầng 2: Integration Tests (CSDL 45 bảng, Trigger & Quy tắc nghiệp vụ R1-R10)
Write-Host "`n[2/4] Tầng 2 - Integration Tests (CSDL SQL Server & Dịch vụ Nghiệp vụ)..." -ForegroundColor Yellow
dotnet test "QLDeTaiNCKH.Tests\QLDeTaiNCKH.Tests.csproj" --no-build --filter "FullyQualifiedName~QLDeTaiNCKH.Tests.Integration|FullyQualifiedName~RuleAndDatabaseTests"
if ($LASTEXITCODE -ne 0) { Pop-Location; exit 1 }

# Tầng 3: HTTP API Functional Tests (WebApplicationFactory M1-M8)
Write-Host "`n[3/4] Tầng 3 - HTTP API Tests (In-Memory WebApplicationFactory cho Auth & M1-M8)..." -ForegroundColor Yellow
dotnet test "QLDeTaiNCKH.Tests\QLDeTaiNCKH.Tests.csproj" --no-build --filter "FullyQualifiedName~QLDeTaiNCKH.Tests.Api"
if ($LASTEXITCODE -ne 0) { Pop-Location; exit 1 }
Pop-Location

# Tầng 4: End-to-End Browser Tests (Playwright)
if (-not $Quick) {
    Write-Host "`n[4/4] Tầng 4 - End-to-End Browser Tests (Playwright Chromium/Edge)..." -ForegroundColor Yellow
    Push-Location $frontendDir
    npm.cmd run test:e2e
    if ($LASTEXITCODE -ne 0) { Pop-Location; exit 1 }
    Pop-Location
} else {
    Write-Host "`n[4/4] Bỏ qua Tầng 4 (chế độ -Quick)." -ForegroundColor DarkGray
}

Write-Host "`n=================================================================" -ForegroundColor Green
Write-Host "  HOÀN TẤT TOÀN BỘ KIM TỰ THÁP KIỂM THỬ: 100% ĐẠT (0 LỖI)!" -ForegroundColor Green
Write-Host "=================================================================" -ForegroundColor Green
