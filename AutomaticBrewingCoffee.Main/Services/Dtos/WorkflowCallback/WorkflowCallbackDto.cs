namespace Services.Dtos.WorkflowCallback;

public class WorkflowCallbackDto
{
    public string RunId { get; set; } = null!;

    public string OrderId { get; set; } = null!;

    public string WorkflowName { get; set; } = null!;

    public string Status { get; set; } = null!; // "completed" | "failed"

    public string? CompletedAt { get; set; } // ISO 8601 string

    public string? FailedAt { get; set; } // ISO 8601 string

    public string? Error { get; set; }

    public List<WorkflowStepResultDto>? Results { get; set; }

    /// <summary>
    /// Optional: KioskId được gửi từ Workflow_Controll trong callback để phân biệt kiosk
    /// </summary>
    public string? KioskId { get; set; }
}

public class WorkflowStepResultDto
{
    public string Step { get; set; } = null!;

    public object Response { get; set; } = null!;
}

