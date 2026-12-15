using System.ComponentModel.DataAnnotations;

namespace SabaWorkPortal.Models;

public enum CompanyIntegrationKind
{
    [Display(Name = "Active Directory")]
    ActiveDirectory = 1,
    [Display(Name = "REST API")]
    RestApi = 2,
    [Display(Name = "SOAP API")]
    SoapApi = 3,
    [Display(Name = "SQL Server (فقط خواندنی)")]
    SqlServerReadOnly = 4
}

public enum CompanyIntegrationReadProfile
{
    [Display(Name = "تدبیر - دفتر کل و دوره‌های مالی")]
    TadbirFinanceV1 = 1,
    [Display(Name = "نمای استاندارد ERP روی SQL Server")]
    StandardErpViewsV1 = 2,
    [Display(Name = "وب‌سرویس استاندارد JSON")]
    StandardRestJsonV1 = 3
}

public enum CompanyIntegrationAuthMode
{
    [Display(Name = "No authentication")]
    None = 1,
    [Display(Name = "Domain user credentials")]
    UserCredentials = 2,
    [Display(Name = "Basic")]
    Basic = 3,
    [Display(Name = "Bearer Token")]
    Bearer = 4,
    [Display(Name = "SQL Login (فقط خواندنی)")]
    SqlLogin = 5,
    [Display(Name = "Windows Integrated (حساب ماشین Portal)")]
    WindowsIntegrated = 6
}

/// <summary>
/// A tenant-owned connector definition. Secrets are always protected before persistence.
/// </summary>
public sealed class CompanyIntegrationConnection
{
    public int Id { get; set; }
    public int CompanyId { get; set; }

    [Required, MaxLength(120)]
    public string Name { get; set; } = "";

    public CompanyIntegrationKind Kind { get; set; } = CompanyIntegrationKind.ActiveDirectory;

    [Required, MaxLength(255)]
    public string Host { get; set; } = "";

    public int Port { get; set; } = 636;
    public bool UseTls { get; set; } = true;

    [MaxLength(512)]
    public string? BaseDistinguishedName { get; set; }

    [MaxLength(255)]
    public string? UserPrincipalSuffix { get; set; }

    [MaxLength(1200)]
    public string? EndpointUrl { get; set; }

    [MaxLength(128)] public string? DatabaseName { get; set; }
    [MaxLength(128)] public string? SqlUsername { get; set; }
    public CompanyIntegrationReadProfile ReadProfile { get; set; } = CompanyIntegrationReadProfile.TadbirFinanceV1;
    public int ReadIntervalSeconds { get; set; } = 15;
    public DateTime? LastReadAtUtc { get; set; }
    public bool? LastReadSucceeded { get; set; }
    public int LastReadRowCount { get; set; }
    [MaxLength(64)] public string? LastReadHash { get; set; }
    [MaxLength(600)] public string? LastReadSummary { get; set; }

    public CompanyIntegrationAuthMode AuthMode { get; set; } = CompanyIntegrationAuthMode.UserCredentials;

    [MaxLength(4000)]
    public string? ProtectedSecret { get; set; }

    public bool IsEnabled { get; set; }

    public DateTime? LastTestedAtUtc { get; set; }
    public bool? LastTestSucceeded { get; set; }

    [MaxLength(600)]
    public string? LastTestSummary { get; set; }

    [Required, MaxLength(450)]
    public string CreatedByUserId { get; set; } = "";

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;

    [Timestamp]
    public byte[] RowVersion { get; set; } = [];
}