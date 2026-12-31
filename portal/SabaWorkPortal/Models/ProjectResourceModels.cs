namespace SabaWorkPortal.Models;

public sealed class ProjectResource
{
    public int CompanyId { get; set; }
    public int Id { get; set; }
    public int ProjectId { get; set; }
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public string ResourceType { get; set; } = "Work";
    public string? UserId { get; set; }
    public int MaxUnitsPercent { get; set; } = 100;
    public decimal StandardRate { get; set; }
    public decimal OvertimeRate { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class ProjectTaskAssignment
{
    public int CompanyId { get; set; }
    public int Id { get; set; }
    public int ProjectId { get; set; }
    public int TaskId { get; set; }
    public int ResourceId { get; set; }
    public int UnitsPercent { get; set; } = 100;
    public decimal WorkHours { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
