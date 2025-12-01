using Microsoft.AspNetCore.Mvc;
using Services.Interfaces;
using AutomaticBrewingCoffee.Repository.Interfaces;
using AutomaticBrewingCoffee.Domain.Models;

namespace AutomaticBrewingCoffee.API.Controllers;

[ApiController]
[Route("api/v1/lua-scripts")]
public class LuaScriptsController : ControllerBase
{
    private readonly ILuaScriptService _luaScriptService;
    private readonly IUnitOfWork _unitOfWork;

    public LuaScriptsController(ILuaScriptService luaScriptService, IUnitOfWork unitOfWork)
    {
        _luaScriptService = luaScriptService;
        _unitOfWork = unitOfWork;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] string? search)
    {
        var result = await _luaScriptService.GetAllAsync(search);
        return StatusCode(result.StatusCode, result);
    }

    [HttpPost("sync")]
    public async Task<IActionResult> SyncFromFolder([FromQuery] string? basePath)
    {
        // Nếu không truyền basePath, mặc định trỏ tới thư mục lua_scripts trong Workflow_Controll
        var path = basePath;
        if (string.IsNullOrEmpty(path))
        {
            // Suy đoán đường dẫn tương đối: đi lên từ BE tới repo root
            // và vào Workflow_Controll/New_code/ArmController/lua_scripts
            var repoRoot = Directory.GetParent(Directory.GetCurrentDirectory())?.Parent?.Parent?.FullName;
            path = Path.Combine(repoRoot ?? Directory.GetCurrentDirectory(),
                "Workflow_Controll", "New_code", "ArmController", "lua_scripts");
        }

        var result = await _luaScriptService.SyncFromFilesystemAsync(path!);
        return StatusCode(result.StatusCode, result);
    }

    [HttpPost("upload")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(10_000_000)] // 10 MB
    public async Task<IActionResult> Upload(IFormFile file, [FromQuery] bool overwrite = false, [FromQuery] string? basePath = null)
    {
        try
        {
            if (file == null || file.Length == 0)
            {
                return BadRequest(new { ok = false, message = "File rỗng" });
            }
            if (!file.FileName.EndsWith(".lua", StringComparison.OrdinalIgnoreCase))
            {
                return BadRequest(new { ok = false, message = "Chỉ chấp nhận file .lua" });
            }

            var targetDir = ResolveLuaFolder(basePath);
            if (targetDir == null)
            {
                return BadRequest(new { ok = false, message = "Không xác định được thư mục lua_scripts. Truyền basePath hoặc kiểm tra cấu trúc thư mục." });
            }
            Directory.CreateDirectory(targetDir);

            var safeName = Path.GetFileName(file.FileName);
            var targetPath = Path.Combine(targetDir, safeName);
            if (System.IO.File.Exists(targetPath) && !overwrite)
            {
                return Conflict(new { ok = false, message = "File đã tồn tại. Thêm overwrite=true để ghi đè." });
            }

            // Đọc file content và lưu vào filesystem cùng lúc
            string fileContent;
            using (var fileStream = file.OpenReadStream())
            {
                // Đọc file content để lưu vào database
                using (var reader = new StreamReader(fileStream, leaveOpen: true))
                {
                    fileContent = await reader.ReadToEndAsync();
                }
                
                // Reset stream position để copy vào filesystem
                fileStream.Position = 0;
                
                // Lưu file vào filesystem
                using (var targetStream = System.IO.File.Create(targetPath))
                {
                    await fileStream.CopyToAsync(targetStream);
                }
            }

            // Lưu vào database với file content
            try
            {
                var luaScriptRepo = _unitOfWork.GetRepository<LuaScript>();
                var existing = await luaScriptRepo.SingleOrDefaultAsync(predicate: x => x.FileName == safeName);
                
                if (existing == null)
                {
                    var newScript = new LuaScript
                    {
                        ScriptId = Guid.NewGuid().ToString(),
                        Name = Path.GetFileNameWithoutExtension(safeName),
                        FileName = safeName,
                        RelativePath = Path.GetRelativePath(targetDir, targetPath).Replace('\\', '/'),
                        FileContent = fileContent, // Lưu file content vào DB
                        CreatedDate = DateTime.UtcNow
                    };
                    await luaScriptRepo.InsertAsync(newScript);
                }
                else
                {
                    existing.FileContent = fileContent; // Cập nhật file content
                    existing.UpdatedDate = DateTime.UtcNow;
                    luaScriptRepo.Update(existing);
                }
                
                await _unitOfWork.CommitAsync();
            }
            catch (Exception dbEx)
            {
                // Nếu lỗi do column FileContent chưa có, chỉ log warning và tiếp tục
                // File đã được lưu vào filesystem, chỉ thiếu metadata trong DB
                if (dbEx.Message.Contains("FileContent") || dbEx.Message.Contains("Invalid column"))
                {
                    // Log warning nhưng không throw error vì file đã được lưu vào filesystem
                    // Người dùng cần chạy migration để thêm column FileContent
                    return Ok(new { 
                        ok = true, 
                        file = Path.GetFileName(targetPath), 
                        synced = 0,
                        warning = "File đã được lưu vào filesystem nhưng chưa lưu vào database. Vui lòng chạy migration để thêm column FileContent."
                    });
                }
                throw; // Re-throw nếu là lỗi khác
            }

            return Ok(new { ok = true, file = Path.GetFileName(targetPath), synced = 1 });
        }
        catch (Exception ex)
        {
            return StatusCode(StatusCodes.Status500InternalServerError, new { ok = false, message = ex.Message });
        }
    }

    [HttpGet("download/{fileName}")]
    public IActionResult Download(string fileName, [FromQuery] string? basePath = null)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(fileName))
            {
                return BadRequest(new { ok = false, message = "Thiếu tên file" });
            }
            if (!fileName.EndsWith(".lua", StringComparison.OrdinalIgnoreCase))
            {
                fileName += ".lua";
            }
            fileName = Path.GetFileName(fileName); // sanitize

            var targetDir = ResolveLuaFolder(basePath);
            if (targetDir == null)
            {
                return BadRequest(new { ok = false, message = "Không xác định được thư mục lua_scripts. Truyền basePath hoặc kiểm tra cấu trúc thư mục." });
            }
            var fullPath = Path.Combine(targetDir, fileName);

            if (!System.IO.File.Exists(fullPath))
            {
                return NotFound(new { ok = false, message = "Không tìm thấy file" });
            }

            var contentType = "text/plain";
            return PhysicalFile(fullPath, contentType, fileName);
        }
        catch (Exception ex)
        {
            return StatusCode(StatusCodes.Status500InternalServerError, new { ok = false, message = ex.Message });
        }
    }

    private static string? ResolveLuaFolder(string? basePath)
    {
        if (!string.IsNullOrWhiteSpace(basePath))
        {
            return basePath;
        }

        // Thử suy đoán từ cấu trúc repo (BE và Workflow_Controll nằm cùng cấp)
        var beCwd = Directory.GetCurrentDirectory();
        var beRoot = Directory.GetParent(beCwd)?.FullName;
        var repoRoot = Directory.GetParent(beRoot ?? beCwd)?.FullName;

        var guessed = Path.Combine(repoRoot ?? beCwd, "Workflow_Controll", "New_code", "ArmController", "lua_scripts");
        return guessed;
    }
}


