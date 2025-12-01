using System.ComponentModel.DataAnnotations;

namespace Services.Dtos.WorkflowExecution;

public class CreateWorkflowExecutionDto
{
    [Required] [StringLength(50)] public string WorkflowId { get; set; } = null!;

    [Required] [StringLength(50)] public string OrderId { get; set; } = null!;

    [StringLength(50)] public string? KioskId { get; set; }

    [StringLength(50)] public string? ProductId { get; set; }

    [Required] [StringLength(100)] public string WorkflowName { get; set; } = null!;

    [StringLength(450)] public string? CallbackUrl { get; set; }

    public Dictionary<string, object>? Parameters { get; set; }
}

