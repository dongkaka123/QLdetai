$ErrorActionPreference = "Stop"
$srcRoot = $PSScriptRoot
$backendDir = Join-Path $srcRoot "backend"
$frontendDir = Join-Path $srcRoot "frontend"
$resultsDir = Join-Path $srcRoot "test-results"

Write-Host "=======================================================================" -ForegroundColor Cyan
Write-Host "  BỘ 6 KỸ THUẬT KIỂM THỬ THẾ HỆ MỚI (AI-ERA ADVANCED TESTING SUITE)" -ForegroundColor Cyan
Write-Host "=======================================================================" -ForegroundColor Cyan

# 1. Chạy nền tảng Kim tự tháp + Property-Based Fuzzing (~4.200 lượt sinh ngẫu nhiên)
Write-Host "`n[1/6] Property-Based & Fuzz Testing (FsCheck .NET + fast-check TypeScript)..." -ForegroundColor Yellow
& (Join-Path $srcRoot "run-tests.ps1") -Quick
if ($LASTEXITCODE -ne 0) { exit 1 }

# 2. Kiểm thử Đột biến (Mutation Testing - Stryker Frontend)
Write-Host "`n[2/6] Mutation Testing - Chấm điểm chất lượng Unit Test (Stryker)..." -ForegroundColor Yellow
Push-Location $frontendDir
npm.cmd run test:mutate
if ($LASTEXITCODE -ne 0) { Pop-Location; exit 1 }
Pop-Location

# 3. Kiểm thử Chống lệch Giao diện từng Pixel (Visual Regression)
Write-Host "`n[3/6] Visual Regression Testing (6 Golden Baselines Desktop & Tablet)..." -ForegroundColor Yellow
Push-Location $frontendDir
npm.cmd run test:visual
if ($LASTEXITCODE -ne 0) { Pop-Location; exit 1 }

# 4 & 5. Kiểm thử Phá hủy (Chaos UI) + Trợ năng WCAG AA & Chống giật bố cục CLS
Write-Host "`n[4-5/6] Chaos UI Resilience + Accessibility WCAG AA & Web Vitals CLS..." -ForegroundColor Yellow
npm.cmd run test:chaos-a11y
if ($LASTEXITCODE -ne 0) { Pop-Location; exit 1 }

# Kiểm thử Chuẩn hóa 100% Mẫu biểu & Báo cáo Hành chính (Phông chữ, Cỡ chữ, Lề A4 Dọc/Ngang, PDF MediaBox)
Write-Host "`n[+] Official Forms & Reports 100% Fidelity Verification (16 mẫu biểu/báo cáo)..." -ForegroundColor Yellow
npm.cmd run test:forms
if ($LASTEXITCODE -ne 0) { Pop-Location; exit 1 }

# 6. Quay Video Test 1440x900 + Trace hộp đen hành trình
Write-Host "`n[6/6] Video Test (1440x900 .webm) & Playwright Trace..." -ForegroundColor Yellow
npm.cmd run test:video
if ($LASTEXITCODE -ne 0) { Pop-Location; exit 1 }
Pop-Location

$videoOutDir = Join-Path $resultsDir "videos"
New-Item -ItemType Directory -Force -Path $videoOutDir | Out-Null
$latestVideo = Get-ChildItem (Join-Path $resultsDir "playwright-video-raw") -Recurse -Filter "*.webm" | Sort-Object LastWriteTime -Descending | Select-Object -First 1
$latestTrace = Get-ChildItem (Join-Path $resultsDir "playwright-video-raw") -Recurse -Filter "*.zip" | Sort-Object LastWriteTime -Descending | Select-Object -First 1
if ($latestVideo) {
    Copy-Item $latestVideo.FullName (Join-Path $videoOutDir "hanh-trinh-nckh-1440x900.webm") -Force
}
if ($latestTrace) {
    Copy-Item $latestTrace.FullName (Join-Path $videoOutDir "hanh-trinh-nckh-trace.zip") -Force
}

Write-Host "`n=======================================================================" -ForegroundColor Green
Write-Host "  HOÀN TẤT ĐỦ 6 KỸ THUẬT KIỂM THỬ THẾ HỆ MỚI: 100% ĐẠT (0 LỖI)!" -ForegroundColor Green
Write-Host "  - Video (.webm) & Trace (.zip): $videoOutDir" -ForegroundColor Green
Write-Host "  - Ảnh chuẩn Golden PNG:         $(Join-Path $resultsDir 'visual-baselines')" -ForegroundColor Green
Write-Host "  - Báo cáo Mutation HTML:        $(Join-Path $resultsDir 'mutation')" -ForegroundColor Green
Write-Host "=======================================================================" -ForegroundColor Green
