using System.ComponentModel.DataAnnotations;
using System.Collections.Generic;

namespace Services.Dtos.Step;

public class StepNestedDto
{
    [StringLength(100)] public string Name { get; set; } = null!;

    [Required] [StringLength(450)] public string Type { get; set; } = null!;

    /// <summary>
    /// System type: "arm" hoặc "iot"
    /// </summary>
    [StringLength(10)] public string System { get; set; } = "arm";

    /// <summary>
    /// Timeout in seconds
    /// </summary>
    public int Timeout { get; set; } = 20;

    /// <summary>
    /// Request object (sẽ serialize thành RequestJson)
    /// Format cho Robot Arm: { "type": "run_lua", "file": "..." }
    /// Format cho IoT Device: { "command": "...", "device": "...", ... }
    /// </summary>
    public Dictionary<string, object>? Request { get; set; }

    /// <summary>
    /// RequestJson string (nhận từ Frontend, sẽ được parse thành Request object)
    /// </summary>
    public string? RequestJson { get; set; }

    [Required] public string DeviceModelId { get; set; } = null!;

    public int? MaxRetries { get; set; }

    public int Sequence { get; set; }

    [StringLength(50)] public string? CallbackStepId { get; set; }

    public List<StepConditionDto>? Conditions { get; set; }
    [StringLength(50)] public string? CallbackWorkflowId { get; set; }

    [StringLength(500)] public string? Parameters { get; set; }

    /// <summary>
    /// Step code/ID dùng trong workflow JSON (ví dụ: "arm_move_to_ice", "ice_drop")
    /// </summary>
    [StringLength(50)] public string? StepCode { get; set; }

    [StringLength(50)] public string? CallbackStepCode { get; set; }
}