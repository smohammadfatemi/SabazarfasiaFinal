using System.ComponentModel.DataAnnotations;

namespace SabaWorkPortal.Models;

/// <summary>Immutable versioned industrial investment case; each revision is a separate record.</summary>
public sealed class UmiMomInvestmentCase
{
    public int CompanyId { get; set; }
    public int Id { get; set; }
    [MaxLength(40)] public string CaseCode { get; set; } = "";
    [MaxLength(180)] public string Title { get; set; } = "";
    [MaxLength(3)] public string CurrencyCode { get; set; } = "IRR";
    public int Version { get; set; } = 1;
    public int HorizonPeriods { get; set; }
    public decimal DiscountRatePerPeriod { get; set; }
    public decimal OpeningAvailableCash { get; set; }
    public decimal CvarConfidence { get; set; } = 0.95m;
    [MaxLength(80)] public string ModelVersion { get; set; } = "UMI-MOM-FEASIBILITY-1.0";
    [MaxLength(8000)] public string AssumptionsJson { get; set; } = "{}";
    [MaxLength(64)] public string? SourceSnapshotHash { get; set; }
    [MaxLength(450)] public string CreatedByUserId { get; set; } = "";
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public ICollection<UmiMomInvestmentScenario> Scenarios { get; set; } = new List<UmiMomInvestmentScenario>();
}

/// <summary>Explicit probability-weighted scenario for a specific investment-case revision.</summary>
public sealed class UmiMomInvestmentScenario
{
    public int CompanyId { get; set; }
    public long Id { get; set; }
    public int InvestmentCaseId { get; set; }
    [MaxLength(40)] public string ScenarioCode { get; set; } = "BASE";
    [MaxLength(120)] public string ScenarioName { get; set; } = "";
    public decimal Probability { get; set; }
    public UmiMomInvestmentCase? InvestmentCase { get; set; }
    public ICollection<UmiMomInvestmentPeriod> Periods { get; set; } = new List<UmiMomInvestmentPeriod>();
}

/// <summary>Transparent period drivers; net cash flow is derived, never independently entered.</summary>
public sealed class UmiMomInvestmentPeriod
{
    public int CompanyId { get; set; }
    public long Id { get; set; }
    public long ScenarioId { get; set; }
    public int PeriodNumber { get; set; }
    public decimal Revenue { get; set; }
    public decimal VariableOperatingCost { get; set; }
    public decimal FixedOperatingCost { get; set; }
    public decimal CapitalExpenditure { get; set; }
    public decimal TaxPaid { get; set; }
    public decimal ChangeInWorkingCapital { get; set; }
    public decimal OtherNetCashFlow { get; set; }
    public decimal NetCashFlow => Revenue - VariableOperatingCost - FixedOperatingCost - CapitalExpenditure - TaxPaid - ChangeInWorkingCapital + OtherNetCashFlow;
    public UmiMomInvestmentScenario? Scenario { get; set; }
}
