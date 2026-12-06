namespace SabaWorkPortal.Models;

public sealed class ServiceRequestMessage
{
    public int CompanyId { get; set; }
    public int Id { get; set; }
    public int ServiceRequestId { get; set; }
    public string AuthorUserId { get; set; } = "";
    public string Body { get; set; } = "";
    public bool IsInternal { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
