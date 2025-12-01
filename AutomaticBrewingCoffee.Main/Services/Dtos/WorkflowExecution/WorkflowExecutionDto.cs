namespace Services.Dtos.WorkflowExecution;

public class WorkflowExecutionDto
{
    public string ExecutionId { get; set; } = null!;

    public string RunId { get; set; } = null!;

    public string? WorkflowId { get; set; }

    public string? OrderId { get; set; }

    public string? KioskId { get; set; }

    public string? ProductId { get; set; }

    public string WorkflowName { get; set; } = null!;

    public string Status { get; set; } = null!;

    public DateTime? QueuedDate { get; set; }

    public DateTime? StartedDate { get; set; }

    public DateTime? CompletedDate { get; set; }

    public DateTime? FailedDate { get; set; }

    public string? ErrorMessage { get; set; }

    public object? ResultsJson { get; set; }

    public int EstimatedTimeSeconds { get; set; }

    public bool CallbackSent { get; set; }

    public DateTime? CallbackSentDate { get; set; }

    public DateTime CreatedDate { get; set; }

    public DateTime? UpdatedDate { get; set; }
}

