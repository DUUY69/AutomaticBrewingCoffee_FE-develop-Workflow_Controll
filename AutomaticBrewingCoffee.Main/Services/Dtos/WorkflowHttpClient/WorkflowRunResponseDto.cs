namespace Services.Dtos.WorkflowHttpClient;

public class WorkflowRunResponseDto
{
    public bool Ok { get; set; }

    public string? RunId { get; set; }

    public string? WorkflowName { get; set; }

    public string? Status { get; set; }

    public int? EstimatedTime { get; set; }

    public string? Message { get; set; }
}

