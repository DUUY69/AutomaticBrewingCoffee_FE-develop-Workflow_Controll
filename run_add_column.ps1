# Script đơn giản để thêm column FileContent
$server = "LAPTOP-VFF6TJ4B\PRJ301SPRING2025"
$database = "AutoBrewing_BE_v2"

Write-Host "Đang thêm column FileContent vào bảng LuaScripts..." -ForegroundColor Yellow

$sql = @"
USE [$database];
GO

IF NOT EXISTS (
    SELECT 1 FROM sys.columns 
    WHERE object_id = OBJECT_ID(N'[dbo].[LuaScripts]') 
    AND name = 'FileContent'
)
BEGIN
    ALTER TABLE [dbo].[LuaScripts]
    ADD [FileContent] NVARCHAR(MAX) NULL;
    PRINT 'Column FileContent da duoc them';
END
ELSE
BEGIN
    PRINT 'Column FileContent da ton tai';
END
GO
"@

# Thử dùng sqlcmd
$sqlFile = "add_filecontent_column.sql"
if (Test-Path $sqlFile) {
    Write-Host "Chạy SQL script bằng sqlcmd..." -ForegroundColor Cyan
    sqlcmd -S $server -d $database -E -i $sqlFile -C
} else {
    Write-Host "File SQL không tìm thấy, thử chạy trực tiếp..." -ForegroundColor Yellow
    $tempFile = [System.IO.Path]::GetTempFileName() + ".sql"
    $sql | Out-File -FilePath $tempFile -Encoding UTF8
    sqlcmd -S $server -d $database -E -i $tempFile -C
    Remove-Item $tempFile -ErrorAction SilentlyContinue
}

Write-Host ""
Write-Host "Hoàn thành!" -ForegroundColor Green

