using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AutomaticBrewingCoffee.Domain.Models;

public class LuaScript : BaseModel
{
    [Key]
    [StringLength(50)]
    public string ScriptId { get; set; } = null!;

    [Required]
    [StringLength(100)]
    public string Name { get; set; } = null!;

    [StringLength(200)]
    public string? FileName { get; set; }

    [StringLength(450)]
    public string? RelativePath { get; set; }

    [StringLength(450)]
    public string? Description { get; set; }

    [Column(TypeName = "NVARCHAR(MAX)")]
    public string? ParamsJson { get; set; }

    [StringLength(20)]
    public string? Version { get; set; }

    /// <summary>
    /// Nội dung file Lua script (lưu trong database để có thể restore khi sync)
    /// </summary>
    [Column(TypeName = "NVARCHAR(MAX)")]
    public string? FileContent { get; set; }
}


