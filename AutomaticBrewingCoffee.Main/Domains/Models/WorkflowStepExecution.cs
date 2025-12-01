using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AutomaticBrewingCoffee.Domain.Models;

public class WorkflowStepExecution : BaseModel
{
    [Key] [StringLength(50)] [Required] 
    public string StepExecutionId { get; set; } = null!;

    [StringLength(50)] [Required] 
    public string ExecutionId { get; set; } = null!; // FK đến WorkflowExecution

    [StringLength(50)] 
    public string? StepId { get; set; } // ID của step trong workflow (optional)

    [StringLength(100)] 
    public string? StepName { get; set; }

    [Required] [StringLength(10)] 
    public string System { get; set; } = "arm"; // "arm" hoặc "iot"

    public int Sequence { get; set; }

    [Required] [StringLength(20)] 
    public string Status { get; set; } = null!; // pending/running/completed/failed

    [Column(TypeName = "NVARCHAR(MAX)")] 
    public string? RequestJson { get; set; } // Request đã gửi

    [Column(TypeName = "NVARCHAR(MAX)")] 
    public string? ResponseJson { get; set; } // Response nhận được

    public DateTime? StartedDate { get; set; }

    public DateTime? CompletedDate { get; set; }

    public DateTime? FailedDate { get; set; }

    public int DurationMs { get; set; } = 0; // Thời gian thực thi (milliseconds)

    [StringLength(450)] 
    public string? ErrorMessage { get; set; }

    public int RetryCount { get; set; } = 0;

    [ForeignKey(nameof(ExecutionId))] 
    public virtual WorkflowExecution? Execution { get; set; }
}

