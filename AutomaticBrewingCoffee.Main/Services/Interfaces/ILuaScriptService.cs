using Services.Base;
using Services.Dtos.LuaScripts;

namespace Services.Interfaces;

public interface ILuaScriptService
{
    Task<BaseResult<string, List<LuaScriptDto>>> GetAllAsync(string? search = null);
    Task<BaseResult<string, LuaSyncResultDto>> SyncFromFilesystemAsync(string basePath);
}


