namespace Services.Dtos.WorkflowHttpClient;

public class WorkflowRunRequestDto
{
    public string WorkflowName { get; set; } = null!;

    public string OrderId { get; set; } = null!;

    public string? KioskId { get; set; }

    public string? CallbackUrl { get; set; }

    public Dictionary<string, object>? Params { get; set; }
}

