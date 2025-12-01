using Services.Dtos.DeviceModel;
using System.Collections.Generic;

namespace Services.Dtos.Step;

public class StepInsideDto
{
    public string Name { get; set; } = null!;

    public string Type { get; set; } = null!;

    /// <summary>
    /// System type: "arm" hoặc "iot"
    /// </summary>
    public string System { get; set; } = "arm";

    /// <summary>
    /// Timeout in seconds
    /// </summary>
    public int Timeout { get; set; } = 20;

    /// <summary>
    /// Request object (parsed from RequestJson)
    /// </summary>
    public Dictionary<string, object>? Request { get; set; }

    /// <summary>
    /// RequestJson string (nhận từ Frontend, sẽ được parse thành Request object)
    /// </summary>
    public string? RequestJson { get; set; }

    public string DeviceModelId { get; set; } = null!;

    public DeviceModelDto? DeviceModel { get; set; }

    public int? MaxRetries { get; set; }

    public int Sequence { get; set; }

    public string? CallbackStepId { get; set; }

    public List<StepConditionDto>? Conditions { get; set; }

    public string? CallbackWorkflowId { get; set; }

    public string? Parameters { get; set; }

    public string? StepCode { get; set; }

    public string? CallbackStepCode { get; set; }
}