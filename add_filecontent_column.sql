-- Script SQL để thêm column FileContent vào bảng LuaScripts
-- Chạy script này trong SQL Server Management Studio hoặc sqlcmd

USE [AutoBrewing_BE_v2];
GO

-- Kiểm tra và thêm column FileContent
IF NOT EXISTS (
    SELECT 1 
    FROM sys.columns 
    WHERE object_id = OBJECT_ID(N'[dbo].[LuaScripts]') 
    AND name = 'FileContent'
)
BEGIN
    ALTER TABLE [dbo].[LuaScripts]
    ADD [FileContent] NVARCHAR(MAX) NULL;
    
    PRINT '✓ Column FileContent đã được thêm vào bảng LuaScripts';
END
ELSE
BEGIN
    PRINT 'ℹ Column FileContent đã tồn tại trong bảng LuaScripts';
END
GO

-- Kiểm tra kết quả
SELECT 
    COLUMN_NAME,
    DATA_TYPE,
    CHARACTER_MAXIMUM_LENGTH,
    IS_NULLABLE
FROM INFORMATION_SCHEMA.COLUMNS
WHERE TABLE_NAME = 'LuaScripts' 
AND COLUMN_NAME = 'FileContent';
GO

