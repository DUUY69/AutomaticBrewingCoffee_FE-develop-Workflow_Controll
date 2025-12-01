# Script PowerShell để chạy SQL migration thêm column FileContent
# Sử dụng sqlcmd để chạy SQL script

Write-Host "========================================" -ForegroundColor Cyan
Write-Host "Chạy SQL Migration: AddFileContentToLuaScript" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host ""

$sqlScript = "add_filecontent_column.sql"
$connectionString = "Data Source=LAPTOP-VFF6TJ4B\PRJ301SPRING2025;Initial Catalog=AutoBrewing_BE_v2;Integrated Security=True;TrustServerCertificate=True;"

# Kiểm tra file SQL
if (-not (Test-Path $sqlScript)) {
    Write-Host "✗ Không tìm thấy file: $sqlScript" -ForegroundColor Red
    Write-Host "Vui lòng đảm bảo file SQL script tồn tại trong thư mục hiện tại" -ForegroundColor Yellow
    exit 1
}

Write-Host "Đang chạy SQL script: $sqlScript" -ForegroundColor Yellow
Write-Host ""

# Kiểm tra sqlcmd có sẵn không
$sqlcmdPath = Get-Command sqlcmd -ErrorAction SilentlyContinue
if (-not $sqlcmdPath) {
    Write-Host "✗ Không tìm thấy sqlcmd trong PATH" -ForegroundColor Red
    Write-Host ""
    Write-Host "Bạn có thể:" -ForegroundColor Yellow
    Write-Host "1. Chạy script SQL thủ công trong SQL Server Management Studio" -ForegroundColor Yellow
    Write-Host "2. File SQL: $sqlScript" -ForegroundColor Yellow
    Write-Host ""
    Write-Host "Hoặc cài đặt SQL Server Command Line Utilities" -ForegroundColor Yellow
    exit 1
}

try {
    # Chạy SQL script
    $result = sqlcmd -S "LAPTOP-VFF6TJ4B\PRJ301SPRING2025" -d "AutoBrewing_BE_v2" -E -i $sqlScript
    
    if ($LASTEXITCODE -eq 0) {
        Write-Host ""
        Write-Host "✓ SQL script đã chạy thành công!" -ForegroundColor Green
        Write-Host "Column FileContent đã được thêm vào bảng LuaScripts" -ForegroundColor Green
    } else {
        Write-Host ""
        Write-Host "✗ SQL script thất bại. Mã lỗi: $LASTEXITCODE" -ForegroundColor Red
        Write-Host "Output: $result" -ForegroundColor Red
        exit 1
    }
} catch {
    Write-Host ""
    Write-Host "✗ Lỗi khi chạy SQL script: $_" -ForegroundColor Red
    Write-Host ""
    Write-Host "Bạn có thể chạy SQL script thủ công trong SQL Server Management Studio" -ForegroundColor Yellow
    Write-Host "File: $sqlScript" -ForegroundColor Yellow
    exit 1
}

Write-Host ""
Write-Host "========================================" -ForegroundColor Cyan
Write-Host "Hoàn thành!" -ForegroundColor Green
Write-Host "========================================" -ForegroundColor Cyan
Write-Host ""
Write-Host "Bây giờ bạn có thể:" -ForegroundColor Yellow
Write-Host "1. Restart Backend" -ForegroundColor White
Write-Host "2. Upload Lua script → File content sẽ được lưu vào database" -ForegroundColor White
Write-Host "3. Tạo workflow → File sẽ tự động restore từ database" -ForegroundColor White

