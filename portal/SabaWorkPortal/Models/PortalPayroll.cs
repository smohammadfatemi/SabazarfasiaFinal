[Reading 56 lines from start (total: 56 lines, 0 remaining)]

namespace SabaWorkPortal.Models;

/// <summary>Tenant-scoped payroll period managed natively by the portal.</summary>
public sealed class PortalPayrollPeriod
{
    public int Id { get; set; }
    public int CompanyId { get; set; }
    public int PersianYear { get; set; }
    public int PersianMonth { get; set; }
    public DateTime PayDate { get; set; }
    public string Status { get; set; } = "Open";
    public string CreatedByUserId { get; set; } = "";
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public string? ClosedByUserId { get; set; }
    public DateTime? ClosedAtUtc { get; set; }
}

/// <summary>Payroll header; all totals are explicitly entered/reconciled, never guessed.</summary>
public sealed class PortalPayrollSlip
{
    public int Id { get; set; }
    public int CompanyId { get; set; }
    public int PeriodId { get; set; }
    public int PersonnelId { get; set; }
    public string EmployeeNumberSnapshot { get; set; } = "";
    public string EmployeeNameSnapshot { get; set; } = "";
    public decimal BaseAmount { get; set; }
    public decimal BenefitsTotal { get; set; }
    public decimal DeductionsTotal { get; set; }
    public decimal EmployerCostTotal { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal EmployeeInsuranceAmount { get; set; }
    public decimal EmployerInsuranceAmount { get; set; }
    public decimal NetPay { get; set; }
    public string Status { get; set; } = "Draft";
    public string? Notes { get; set; }
    public string CreatedByUserId { get; set; } = "";
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public string? ApprovedByUserId { get; set; }
    public DateTime? ApprovedAtUtc { get; set; }
    public string? IssuedByUserId { get; set; }
    public DateTime? IssuedAtUtc { get; set; }
}

/// <summary>Itemized payroll component. Kind is Benefit, Deduction or EmployerCost.</summary>
public sealed class PortalPayrollSlipLine
{
    public int Id { get; set; }
    public int CompanyId { get; set; }
    public int SlipId { get; set; }
    public string Title { get; set; } = "";
    public string Kind { get; set; } = "";
    public decimal Amount { get; set; }
    public string CreatedByUserId { get; set; } = "";
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

[executed on device: Portal (0e727ccb-1e0f-41e8-ab49-c729c80f35d0)]