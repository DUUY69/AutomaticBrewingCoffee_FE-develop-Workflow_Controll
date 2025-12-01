using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AutomaticBrewingCoffee.Domain.Models;

public class WorkflowExecution : BaseModel
{
    [Key] [StringLength(50)] [Required] public string ExecutionId { get; set; } = null!;

    [StringLength(50)] [Required] public string RunId { get; set; } = null!;

    [StringLength(50)] public string? WorkflowId { get; set; }

    [StringLength(50)] public string? OrderId { get; set; }

    [StringLength(50)] public string? KioskId { get; set; }

    [StringLength(50)] public string? ProductId { get; set; }

    [StringLength(100)] [Required] public string WorkflowName { get; set; } = null!;

    [StringLength(20)] [Required] public string Status { get; set; } = null!;

    public DateTime? QueuedDate { get; set; }

    public DateTime? StartedDate { get; set; }

    public DateTime? CompletedDate { get; set; }

    public DateTime? FailedDate { get; set; }

    [StringLength(450)] public string? ErrorMessage { get; set; }

    [Column(TypeName = "NVARCHAR(MAX)")] public string? ResultsJson { get; set; }

    [StringLength(450)] public string? CallbackUrl { get; set; }

    public DateTime? CallbackSentDate { get; set; }

    public bool CallbackSent { get; set; } = false;

    public int EstimatedTimeSeconds { get; set; }

    [ForeignKey(nameof(WorkflowId))] public virtual Workflow? Workflow { get; set; }

    [ForeignKey(nameof(OrderId))] public virtual Order? Order { get; set; }

    [ForeignKey(nameof(KioskId))] public virtual Kiosk? Kiosk { get; set; }
}

