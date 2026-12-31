namespace SabaWorkPortal.Models;

/// <summary>Append-only history of customs declaration status transitions.</summary>
public sealed class ForeignCustomsStatusEvent
{
    public int CompanyId { get; set; }
    public int Id { get; set; }
    public int ForeignCustomsDeclarationId { get; set; }
    public ForeignCustomsDeclarationStatus FromStatus { get; set; }
    public ForeignCustomsDeclarationStatus ToStatus { get; set; }
    public string Note { get; set; } = "";
    public string ChangedByUserId { get; set; } = "";
    public DateTime ChangedAtUtc { get; set; } = DateTime.UtcNow;
    public ForeignCustomsDeclaration? Declaration { get; set; }
}
