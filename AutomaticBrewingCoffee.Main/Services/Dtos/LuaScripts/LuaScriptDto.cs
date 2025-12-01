namespace Services.Dtos.LuaScripts;

public class LuaScriptDto
{
    public string ScriptId { get; set; } = null!;
    public string Name { get; set; } = null!;
    public string? FileName { get; set; }
    public string? RelativePath { get; set; }
    public string? Description { get; set; }
    public string? Version { get; set; }
    public DateTime CreatedDate { get; set; }
    public DateTime? UpdatedDate { get; set; }
}


