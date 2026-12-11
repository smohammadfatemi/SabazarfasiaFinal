using System.ComponentModel.DataAnnotations;

namespace SabaWorkPortal.Models;

public enum SuggestionStatus
{
    Submitted = 1, UnderReview = 2, NeedsRevision = 3, Approved = 4, Pilot = 5,
    BenefitVerification = 6, BenefitVerified = 7, RewardPending = 8, Implemented = 9, Rejected = 10, Duplicate = 11, Closed = 12
}

public enum SuggestionCategory
{
    SafetyEnvironment = 1, Quality = 2, Production = 3, MaterialsAndWaste = 4,
    Maintenance = 5, Energy = 6, InventoryLogistics = 7, CostProductivity = 8,
    HumanResources = 9, Digitalization = 10, SalesCustomer = 11, Administration = 12
}

public sealed class EmployeeSuggestion
{
    public int CompanyId { get; set; }
    public int Id { get; set; }
    [Required, MaxLength(40)] public string TrackingCode { get; set; } = "";
    [Required, MaxLength(200)] public string Title { get; set; } = "";
    [Required, MaxLength(4000)] public string ProblemStatement { get; set; } = "";
    [Required, MaxLength(4000)] public string ProposedSolution { get; set; } = "";
    [MaxLength(2000)] public string? ExpectedBenefit { get; set; }
    [MaxLength(160)] public string? Department { get; set; }
    [MaxLength(160)] public string? AffectedArea { get; set; }
    public SuggestionCategory Category { get; set; }
    public bool IsUrgent { get; set; }
    public bool IsAnonymousToReviewers { get; set; }
    [Required, MaxLength(450)] public string SubmittedByUserId { get; set; } = "";
    [MaxLength(450)] public string? AssignedReviewerUserId { get; set; }
    public SuggestionStatus Status { get; set; } = SuggestionStatus.Submitted;
    public int? TechnicalScore { get; set; }
    public int? EconomicScore { get; set; }
    public int? SafetyQualityScore { get; set; }
    [MaxLength(3000)] public string? ReviewNotes { get; set; }
    [MaxLength(2000)] public string? DecisionReason { get; set; }
    [MaxLength(450)] public string? ImplementationOwnerUserId { get; set; }
    public DateTime? PilotStartUtc { get; set; }
    public DateTime? PilotEndUtc { get; set; }
    [MaxLength(2000)] public string? PilotBaseline { get; set; }
    [MaxLength(2000)] public string? PilotTarget { get; set; }
    public decimal? VerifiedGrossBenefit { get; set; }
    public decimal? ImplementationCost { get; set; }
    public decimal? VerifiedNetBenefit { get; set; }
    [MaxLength(1000)] public string? BenefitEvidenceReference { get; set; }
    [MaxLength(450)] public string? BenefitVerifiedByUserId { get; set; }
    [MaxLength(2000)] public string? FinanceVerificationNote { get; set; }
    public DateTime? BenefitVerifiedAtUtc { get; set; }
    public decimal? ProposedRewardAmount { get; set; }
    public decimal? ApprovedRewardAmount { get; set; }
    [MaxLength(450)] public string? RewardApprovedByUserId { get; set; }
    [MaxLength(450)] public string? RewardPaidByUserId { get; set; }
    [MaxLength(500)] public string? RolloutReference { get; set; }
    [MaxLength(300)] public string? SopReference { get; set; }
    [MaxLength(300)] public string? TrainingEvidenceReference { get; set; }
    public DateTime? EffectivenessReviewDueAtUtc { get; set; }
    [MaxLength(500)] public string? RewardPaymentReference { get; set; }
    public DateTime? RewardPaidAtUtc { get; set; }
    public DateTime? RewardApprovedAtUtc { get; set; }
    [Required, MaxLength(450)] public string LastUpdatedByUserId { get; set; } = "";
    public DateTime? ReviewDueAtUtc { get; set; }
    public DateTime? FirstReviewedAtUtc { get; set; }
    public DateTime? DecisionDueAtUtc { get; set; }
    public DateTime? DecisionAtUtc { get; set; }
    public DateTime SubmittedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
    public byte[] RowVersion { get; set; } = [];
    public ICollection<SuggestionEvent> Events { get; set; } = new List<SuggestionEvent>();
    public ICollection<SuggestionContributor> Contributors { get; set; } = new List<SuggestionContributor>();
    public ICollection<SuggestionReviewVote> ReviewVotes { get; set; } = new List<SuggestionReviewVote>();
    public ICollection<SuggestionAttachment> Attachments { get; set; } = new List<SuggestionAttachment>();
    public ICollection<SuggestionEffectivenessReview> EffectivenessReviews { get; set; } = new List<SuggestionEffectivenessReview>();
}

public sealed class SuggestionEvent
{
    public int CompanyId { get; set; }
    public long Id { get; set; }
    public int SuggestionId { get; set; }
    [Required, MaxLength(450)] public string ActorUserId { get; set; } = "";
    [Required, MaxLength(40)] public string EventType { get; set; } = "";
    [MaxLength(1000)] public string? Details { get; set; }
    public DateTime OccurredAtUtc { get; set; } = DateTime.UtcNow;
}

public static class SuggestionCategoryLabels
{
    public static string ToPersian(this SuggestionCategory category) => category switch
    {
        SuggestionCategory.SafetyEnvironment => "ایمنی، بهداشت و محیط زیست",
        SuggestionCategory.Quality => "کیفیت",
        SuggestionCategory.Production => "تولید و فرایندهای ساخت",
        SuggestionCategory.MaterialsAndWaste => "مواد اولیه و کاهش ضایعات",
        SuggestionCategory.Maintenance => "نگهداری و تعمیرات",
        SuggestionCategory.Energy => "انرژی و تأسیسات",
        SuggestionCategory.InventoryLogistics => "انبار و لجستیک",
        SuggestionCategory.CostProductivity => "بهای تمام‌شده و بهره‌وری",
        SuggestionCategory.HumanResources => "منابع انسانی و سرمایه انسانی",
        SuggestionCategory.Digitalization => "دیجیتالی‌سازی و اتوماسیون",
        SuggestionCategory.SalesCustomer => "فروش و مشتریان",
        SuggestionCategory.Administration => "امور اداری",
        _ => "سایر"
    };
}

public sealed class SuggestionContributor
{
    public int CompanyId { get; set; }
    public int Id { get; set; }
    public int SuggestionId { get; set; }
    [Required, MaxLength(450)] public string UserId { get; set; } = "";
    public bool IsPrimarySubmitter { get; set; }
    public DateTime AddedAtUtc { get; set; } = DateTime.UtcNow;
}

public enum SuggestionRecommendation
{
    Approve = 1, Pilot = 2, Revise = 3, Reject = 4, Duplicate = 5
}

public sealed class SuggestionReviewVote
{
    public int CompanyId { get; set; }
    public long Id { get; set; }
    public int SuggestionId { get; set; }
    [Required, MaxLength(450)] public string ReviewerUserId { get; set; } = "";
    public int TechnicalScore { get; set; }
    public int EconomicScore { get; set; }
    public int SafetyQualityScore { get; set; }
    public SuggestionRecommendation Recommendation { get; set; }
    [MaxLength(1000)] public string? Comment { get; set; }
    public DateTime VotedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class CompanySuggestionPolicy
{
    public int Id { get; set; }
    public int CompanyId { get; set; }
    [Range(1, 5)] public int MinimumCommitteeVotes { get; set; } = 2;
    [Range(1, 90)] public int ReviewSlaDays { get; set; } = 3;
    [Range(1, 90)] public int DecisionSlaDays { get; set; } = 7;
    public bool RequirePilotForUrgent { get; set; } = true;
    [MaxLength(2000)] public string? RewardPolicyDescription { get; set; }
    [Required, MaxLength(450)] public string UpdatedByUserId { get; set; } = "";
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class SuggestionAttachment
{
    public int CompanyId { get; set; }
    public int Id { get; set; }
    public int SuggestionId { get; set; }
    [Required, MaxLength(32)] public string StorageKey { get; set; } = "";
    [Required, MaxLength(255)] public string OriginalFileName { get; set; } = "";
    [Required, MaxLength(128)] public string ContentType { get; set; } = "";
    public long Length { get; set; }
    [Required, MaxLength(64)] public string Sha256 { get; set; } = "";
    [Required, MaxLength(450)] public string UploadedByUserId { get; set; } = "";
    public DateTime UploadedAtUtc { get; set; } = DateTime.UtcNow;
}

public enum SuggestionEffectivenessStatus
{
    Pending = 1, VerifiedEffective = 2, NotEffective = 3, Deferred = 4
}

public sealed class SuggestionEffectivenessReview
{
    public int CompanyId { get; set; }
    public int Id { get; set; }
    public int SuggestionId { get; set; }
    public int ReviewPeriodMonths { get; set; }
    public DateTime DueAtUtc { get; set; }
    public DateTime? ReviewedAtUtc { get; set; }
    public decimal? VerifiedNetBenefit { get; set; }
    [MaxLength(2000)] public string? OutcomeSummary { get; set; }
    [MaxLength(500)] public string? EvidenceReference { get; set; }
    [MaxLength(450)] public string? ReviewerUserId { get; set; }
    public bool? IsEffective { get; set; }
    public SuggestionEffectivenessStatus Status { get; set; } = SuggestionEffectivenessStatus.Pending;
}
