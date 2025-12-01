using AutomaticBrewingCoffee.Domain.Models;
using AutomaticBrewingCoffee.Repository.Interfaces;
using AutoMapper;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Services.Base;
using Services.Dtos.LuaScripts;
using Services.Interfaces;

namespace Services.Implements;

public class LuaScriptService : BaseService<LuaScriptService>, ILuaScriptService
{
    private readonly IConfiguration _configuration;

    public LuaScriptService(
        IUnitOfWork unitOfWork,
        IMapper mapper,
        ILoggerFactory loggerFactory,
        IHttpContextAccessor httpContextAccessor,
        IConfiguration configuration
    ) : base(unitOfWork, mapper, loggerFactory, httpContextAccessor)
    {
        _configuration = configuration;
    }

    public async Task<BaseResult<string, List<LuaScriptDto>>> GetAllAsync(string? search = null)
    {
        var list = await _unitOfWork.GetRepository<LuaScript>()
            .GetListAsync(predicate: x => string.IsNullOrEmpty(search) || (x.Name.Contains(search!) || (x.FileName ?? "").Contains(search!)));
        var dtos = _mapper.Map<List<LuaScriptDto>>(list);
        return new BaseResult<string, List<LuaScriptDto>>
        {
            IsSuccess = true,
            Message = "Read success",
            StatusCode = StatusCodes.Status200OK,
            Request = search ?? string.Empty,
            Response = dtos
        };
    }

    public async Task<BaseResult<string, LuaSyncResultDto>> SyncFromFilesystemAsync(string basePath)
    {
        // basePath: đường dẫn tuyệt đối tới thư mục lua_scripts
        if (!Directory.Exists(basePath))
        {
            return new BaseResult<string, LuaSyncResultDto>
            {
                IsSuccess = false,
                Message = $"Directory not found: {basePath}",
                StatusCode = StatusCodes.Status400BadRequest,
                Request = basePath,
                Response = null
            };
        }

        var files = Directory.GetFiles(basePath, "*.lua", SearchOption.TopDirectoryOnly);
        var repo = _unitOfWork.GetRepository<LuaScript>();
        int upserted = 0;
        foreach (var file in files)
        {
            var fileName = Path.GetFileName(file);
            var name = Path.GetFileNameWithoutExtension(file);
            var relative = GetRelativePath(basePath, file);

            // Đọc file content để lưu vào database
            string fileContent = string.Empty;
            try
            {
                fileContent = await System.IO.File.ReadAllTextAsync(file);
            }
            catch (Exception ex)
            {
                LogMessage(LogLevel.Warning, "Failed to read file content for {FileName}: {Error}", fileName, ex.Message);
            }

            var existing = await repo.SingleOrDefaultAsync(predicate: x => x.FileName == fileName);
            try
            {
                if (existing == null)
                {
                    await repo.InsertAsync(new LuaScript
                    {
                        ScriptId = Guid.NewGuid().ToString(),
                        Name = name,
                        FileName = fileName,
                        RelativePath = relative,
                        FileContent = fileContent, // Lưu file content vào DB
                        Description = null,
                        Version = null
                    });
                }
                else
                {
                    existing.Name = name;
                    existing.RelativePath = relative;
                    existing.FileContent = fileContent; // Cập nhật file content
                    existing.UpdatedDate = DateTime.UtcNow;
                    repo.Update(existing);
                }
                upserted++;
            }
            catch (Exception ex)
            {
                // Nếu lỗi do column FileContent chưa có, vẫn tiếp tục nhưng không lưu FileContent
                if (ex.Message.Contains("FileContent") || ex.Message.Contains("Invalid column"))
                {
                    LogMessage(LogLevel.Warning, 
                        "Column FileContent chưa có trong database. Vui lòng chạy migration. File: {FileName}", 
                        fileName);
                    // Vẫn insert/update nhưng không có FileContent
                    if (existing == null)
                    {
                        await repo.InsertAsync(new LuaScript
                        {
                            ScriptId = Guid.NewGuid().ToString(),
                            Name = name,
                            FileName = fileName,
                            RelativePath = relative,
                            FileContent = null, // Không lưu FileContent
                            Description = null,
                            Version = null
                        });
                    }
                    else
                    {
                        existing.Name = name;
                        existing.RelativePath = relative;
                        // Không cập nhật FileContent
                        existing.UpdatedDate = DateTime.UtcNow;
                        repo.Update(existing);
                    }
                    upserted++;
                }
                else
                {
                    throw; // Re-throw nếu là lỗi khác
                }
            }
        }

        await _unitOfWork.CommitAsync();

        return new BaseResult<string, LuaSyncResultDto>
        {
            IsSuccess = true,
            Message = $"Synced {upserted} lua files",
            StatusCode = StatusCodes.Status200OK,
            Request = basePath,
            Response = new LuaSyncResultDto { Synced = upserted }
        };
    }

    private static string GetRelativePath(string baseDir, string fullPath)
    {
        try
        {
            var rel = Path.GetRelativePath(baseDir, fullPath).Replace('\\', '/');
            return rel;
        }
        catch
        {
            return fullPath;
        }
    }
}


