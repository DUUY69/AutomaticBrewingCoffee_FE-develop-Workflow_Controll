# Script để chạy migration thêm column FileContent vào bảng LuaScripts
# Chạy script này từ thư mục AutomaticBrewingCoffee_BE

Write-Host "========================================" -ForegroundColor Cyan
Write-Host "Chạy Migration: AddFileContentToLuaScript" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host ""

$mainPath = "AutomaticBrewingCoffee.Main"
$domainsPath = Join-Path $mainPath "Domains"
$apisPath = Join-Path $mainPath "APIs"

# Kiểm tra thư mục
if (-not (Test-Path $domainsPath)) {
    Write-Host "Lỗi: Không tìm thấy thư mục $domainsPath" -ForegroundColor Red
    exit 1
}

if (-not (Test-Path $apisPath)) {
    Write-Host "Lỗi: Không tìm thấy thư mục $apisPath" -ForegroundColor Red
    exit 1
}

Write-Host "Đang chạy migration..." -ForegroundColor Yellow
Write-Host ""

try {
    # Chạy migration bằng Entity Framework
    $migrationCommand = "dotnet ef database update --project `"$domainsPath\Domains.csproj`" --startup-project `"$apisPath\APIs.csproj`" --context AutoBrewingBeContext"
    
    Write-Host "Lệnh: $migrationCommand" -ForegroundColor Gray
    Write-Host ""
    
    Invoke-Expression $migrationCommand
    
    if ($LASTEXITCODE -eq 0) {
        Write-Host ""
        Write-Host "✓ Migration đã chạy thành công!" -ForegroundColor Green
        Write-Host "Column FileContent đã được thêm vào bảng LuaScripts" -ForegroundColor Green
    } else {
        Write-Host ""
        Write-Host "✗ Migration thất bại. Mã lỗi: $LASTEXITCODE" -ForegroundColor Red
        Write-Host ""
        Write-Host "Bạn có thể chạy SQL script thủ công:" -ForegroundColor Yellow
        Write-Host "File: $domainsPath\Migrations\20251121120000_AddFileContentToLuaScript.sql" -ForegroundColor Yellow
        exit 1
    }
} catch {
    Write-Host ""
    Write-Host "✗ Lỗi khi chạy migration: $_" -ForegroundColor Red
    Write-Host ""
    Write-Host "Bạn có thể chạy SQL script thủ công:" -ForegroundColor Yellow
    Write-Host "File: $domainsPath\Migrations\20251121120000_AddFileContentToLuaScript.sql" -ForegroundColor Yellow
    exit 1
}

Write-Host ""
Write-Host "========================================" -ForegroundColor Cyan
Write-Host "Hoàn thành!" -ForegroundColor Green
Write-Host "========================================" -ForegroundColor Cyan

