using Services.Base;

namespace Services.Dtos.WorkflowExecution;

public class WorkflowExecutionQueryDto : BaseQuery
{
    public string? OrderId { get; set; }

    public string? KioskId { get; set; } // Query theo kiosk để đồng bộ

    public string? WorkflowId { get; set; }

    public string? Status { get; set; }

    public string? RunId { get; set; }
}

