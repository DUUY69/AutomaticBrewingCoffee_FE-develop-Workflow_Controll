using Services.Dtos.WorkflowCallback;

namespace Services.Dtos.WorkflowHttpClient;

public class WorkflowStatusResponseDto
{
    public bool Ok { get; set; }

    public string? RunId { get; set; }

    public string? Status { get; set; }

    public List<WorkflowStepResultDto>? Results { get; set; }

    public string? Message { get; set; }
}

