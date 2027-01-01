using System.ComponentModel.DataAnnotations;

namespace SabaWorkPortal.Models;

public sealed class WorkflowDefinition
{
    public int Id { get; set; }
    public int CompanyId { get; set; }
    [Required, MaxLength(80)] public string WorkflowKey { get; set; } = "";
    [Required, MaxLength(200)] public string Name { get; set; } = "";
    [MaxLength(2000)] public string? Description { get; set; }
    public int Version { get; set; } = 1;
    public bool IsPublished { get; set; }
    public bool IsActive { get; set; } = true;
    [MaxLength(450)] public string CreatedByUserId { get; set; } = "";
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? PublishedAtUtc { get; set; }
}

public sealed class WorkflowStage
{
    public int Id { get; set; }
    public int CompanyId { get; set; }
    public int DefinitionId { get; set; }
    [Required, MaxLength(80)] public string StageKey { get; set; } = "";
    [Required, MaxLength(160)] public string Name { get; set; } = "";
    public int Sequence { get; set; }
    [MaxLength(80)] public string? RequiredRole { get; set; }
    [MaxLength(450)] public string? AssignedUserId { get; set; }
    public int? SlaHours { get; set; }
    public bool IsStart { get; set; }
    public bool IsTerminal { get; set; }
}

public sealed class WorkflowTransition
{
    public int Id { get; set; }
    public int CompanyId { get; set; }
    public int DefinitionId { get; set; }
    public int FromStageId { get; set; }
    public int ToStageId { get; set; }
    [Required, MaxLength(80)] public string ActionKey { get; set; } = "";
    [Required, MaxLength(160)] public string Label { get; set; } = "";
    [MaxLength(80)] public string? RequiredRole { get; set; }
}

public sealed class WorkflowInstance
{
    public int Id { get; set; }
    public int CompanyId { get; set; }
    public int DefinitionId { get; set; }
    public int DefinitionVersion { get; set; }
    public int CurrentStageId { get; set; }
    [Required, MaxLength(80)] public string ReferenceType { get; set; } = "";
    [Required, MaxLength(120)] public string ReferenceId { get; set; } = "";
    [Required, MaxLength(240)] public string Title { get; set; } = "";
    [Required, MaxLength(32)] public string Status { get; set; } = "InProgress";
    [MaxLength(450)] public string StartedByUserId { get; set; } = "";
    public DateTime StartedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? DueAtUtc { get; set; }
    public DateTime? CompletedAtUtc { get; set; }
    [Required, MaxLength(32)] public string ConcurrencyToken { get; set; } = Guid.NewGuid().ToString("N");
}

public sealed class WorkflowTask
{
    public int Id { get; set; }
    public int CompanyId { get; set; }
    public int InstanceId { get; set; }
    public int StageId { get; set; }
    [MaxLength(450)] public string? AssignedToUserId { get; set; }
    [MaxLength(80)] public string? AssignedRole { get; set; }
    [Required, MaxLength(32)] public string Status { get; set; } = "Pending";
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? DueAtUtc { get; set; }
    public DateTime? CompletedAtUtc { get; set; }
    [MaxLength(450)] public string? CompletedByUserId { get; set; }
    [MaxLength(2000)] public string? DecisionNote { get; set; }
}

public sealed class WorkflowHistory
{
    public long Id { get; set; }
    public int CompanyId { get; set; }
    public int InstanceId { get; set; }
    public int? TaskId { get; set; }
    public int? FromStageId { get; set; }
    public int? ToStageId { get; set; }
    [Required, MaxLength(80)] public string ActionKey { get; set; } = "";
    [MaxLength(450)] public string ActorUserId { get; set; } = "";
    [MaxLength(2000)] public string? Note { get; set; }
    public DateTime OccurredAtUtc { get; set; } = DateTime.UtcNow;
}
