namespace Services.Dtos.WorkflowHttpClient;

public class WorkflowSyncResponseDto
{
    public bool Ok { get; set; }
    public string? Message { get; set; }
    public string? WorkflowName { get; set; }
}

