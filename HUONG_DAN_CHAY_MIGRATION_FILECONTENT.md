# Hướng dẫn chạy Migration để thêm column FileContent

## Vấn đề
Khi upload Lua script, hệ thống báo lỗi: **"Invalid column name 'FileContent'"**

## Nguyên nhân
Column `FileContent` chưa được thêm vào bảng `LuaScripts` trong database.

## Giải pháp

### Cách 1: Chạy Migration bằng Entity Framework (Khuyến nghị)

1. Mở PowerShell/Command Prompt tại thư mục:
   ```
   AutomaticBrewingCoffee_BE\AutomaticBrewingCoffee.Main
   ```

2. Chạy lệnh:
   ```powershell
   dotnet ef database update --project Domains\Domains.csproj --startup-project APIs\APIs.csproj
   ```

### Cách 2: Chạy SQL Script thủ công

1. Mở SQL Server Management Studio (SSMS) hoặc công cụ quản lý database khác
2. Kết nối đến database của bạn
3. Chạy script SQL sau:

```sql
-- Thêm column FileContent vào bảng LuaScripts
IF NOT EXISTS (
    SELECT 1 
    FROM sys.columns 
    WHERE object_id = OBJECT_ID(N'[dbo].[LuaScripts]') 
    AND name = 'FileContent'
)
BEGIN
    ALTER TABLE [dbo].[LuaScripts]
    ADD [FileContent] NVARCHAR(MAX) NULL;
    
    PRINT 'Column FileContent đã được thêm vào bảng LuaScripts';
END
ELSE
BEGIN
    PRINT 'Column FileContent đã tồn tại trong bảng LuaScripts';
END
GO
```

Script SQL cũng có sẵn tại:
`AutomaticBrewingCoffee_BE\AutomaticBrewingCoffee.Main\Domains\Migrations\20251121120000_AddFileContentToLuaScript.sql`

## Sau khi chạy migration

1. **Restart Backend** để load code mới
2. **Test upload Lua script** → File content sẽ được lưu vào database
3. **Tạo workflow** → File sẽ tự động được restore từ database xuống `lua_scripts/`

## Lưu ý

- Migration file: `20251121120000_AddFileContentToLuaScript.cs`
- Column `FileContent` là `NVARCHAR(MAX)` và có thể NULL
- File content sẽ được lưu khi upload hoặc sync từ filesystem

