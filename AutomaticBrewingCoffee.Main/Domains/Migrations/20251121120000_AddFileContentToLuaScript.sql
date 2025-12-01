-- Migration: AddFileContentToLuaScript
-- Date: 2025-11-21
-- Description: Thêm column FileContent vào bảng LuaScripts để lưu nội dung file Lua script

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

