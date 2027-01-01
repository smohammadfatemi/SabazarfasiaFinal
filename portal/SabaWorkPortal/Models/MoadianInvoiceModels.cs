using System.ComponentModel.DataAnnotations;

namespace SabaWorkPortal.Models;

public sealed class MoadianProductMapping
{
    public int Id { get; set; }
    public int CompanyId { get; set; }
    [Required, MaxLength(64)] public string ProductCode { get; set; } = "";
    [Required, MaxLength(13)] public string StandardProductServiceId { get; set; } = "";
    [Required, MaxLength(8)] public string MeasurementUnitCode { get; set; } = "";
    public decimal VatRatePercent { get; set; }
    public bool IsActive { get; set; } = true;
    [MaxLength(450)] public string CreatedByUserId { get; set; } = "";
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    [MaxLength(450)] public string UpdatedByUserId { get; set; } = "";
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class MoadianInvoiceSubmission
{
    public int Id { get; set; }
    public int CompanyId { get; set; }
    public int SalesOrderId { get; set; }
    [Required, MaxLength(64)] public string TaxId { get; set; } = "";
    [Required, MaxLength(24)] public string Status { get; set; } = "Prepared";
    [MaxLength(100)] public string? ExternalUid { get; set; }
    [MaxLength(100)] public string? ReferenceNumber { get; set; }
    [MaxLength(64)] public string? ExternalStatus { get; set; }
    [MaxLength(64)] public string? Article6Status { get; set; }
    [MaxLength(100)] public string? LastErrorCode { get; set; }
    [MaxLength(2000)] public string? LastErrorMessage { get; set; }
    public DateTime? SubmittedAtUtc { get; set; }
    public DateTime? LastInquiryAtUtc { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
    [Required, MaxLength(450)] public string CreatedByUserId { get; set; } = "";
    public SalesOrder? SalesOrder { get; set; }
    public ICollection<MoadianInvoiceEvent> Events { get; set; } = new List<MoadianInvoiceEvent>();
}

public sealed class MoadianInvoiceEvent
{
    public long Id { get; set; }
    public int CompanyId { get; set; }
    public int SubmissionId { get; set; }
    [Required, MaxLength(40)] public string EventType { get; set; } = "";
    [MaxLength(24)] public string? PreviousStatus { get; set; }
    [Required, MaxLength(24)] public string NewStatus { get; set; } = "";
    [MaxLength(100)] public string? ExternalUid { get; set; }
    [MaxLength(100)] public string? ReferenceNumber { get; set; }
    [MaxLength(100)] public string? ErrorCode { get; set; }
    [MaxLength(2000)] public string? Message { get; set; }
    [Required, MaxLength(450)] public string CreatedByUserId { get; set; } = "";
    public DateTime OccurredAtUtc { get; set; } = DateTime.UtcNow;
    public MoadianInvoiceSubmission? Submission { get; set; }
}
