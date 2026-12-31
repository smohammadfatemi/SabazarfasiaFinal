namespace SabaWorkPortal.Models;

public sealed class ProjectWorkCalendar
{
    public int CompanyId { get; set; }
    public int Id { get; set; }
    public int ProjectId { get; set; }
    public string Name { get; set; } = "";
    public string NonWorkingDaysCsv { get; set; } = "Friday";
    public int WorkMinutesPerDay { get; set; } = 480;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class ProjectCalendarException
{
    public int CompanyId { get; set; }
    public int Id { get; set; }
    public int CalendarId { get; set; }
    public DateTime Date { get; set; }
    public bool IsWorkingDay { get; set; }
    public string Name { get; set; } = "";
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
