using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Models;
using SabaWorkPortal.Services;

namespace SabaWorkPortal.Data;

public class PortalDbContext(DbContextOptions<PortalDbContext> options, ICompanyScope scope)
    : IdentityDbContext<PortalUser>(options)
{
    public int? CurrentCompanyId => scope.CompanyId;

    public DbSet<ServiceRequest> ServiceRequests => Set<ServiceRequest>();
    public DbSet<ServiceRequestMessage> ServiceRequestMessages => Set<ServiceRequestMessage>();
    public DbSet<ServiceRequestSlaPolicy> ServiceRequestSlaPolicies => Set<ServiceRequestSlaPolicy>();
    public DbSet<WorkProject> Projects => Set<WorkProject>();
    public DbSet<ProjectTask> ProjectTasks => Set<ProjectTask>();
    public DbSet<ProjectMember> ProjectMembers => Set<ProjectMember>();
    public DbSet<PortalModule> PortalModules => Set<PortalModule>();
    public DbSet<Company> Companies => Set<Company>();
    public DbSet<UserCompanyMembership> CompanyMemberships => Set<UserCompanyMembership>();
    public DbSet<CompanyModuleSetting> CompanyModuleSettings => Set<CompanyModuleSetting>();
    public DbSet<CompanyMenuPermission> CompanyMenuPermissions => Set<CompanyMenuPermission>();
    public DbSet<PortalNotification> Notifications => Set<PortalNotification>();
    public DbSet<PortalNote> Notes => Set<PortalNote>();
    public DbSet<PortalDirectMessage> DirectMessages => Set<PortalDirectMessage>();
    public DbSet<PortalMessageAttachment> MessageAttachments => Set<PortalMessageAttachment>();
    public DbSet<PortalActivityLog> ActivityLogs => Set<PortalActivityLog>();
    public DbSet<CrmCustomer> CrmCustomers => Set<CrmCustomer>();
    public DbSet<CrmActivity> CrmActivities => Set<CrmActivity>();
    public DbSet<VoipCall> VoipCalls => Set<VoipCall>();
    public DbSet<CrmPriceRequest> CrmPriceRequests => Set<CrmPriceRequest>();
    public DbSet<CrmQuotation> CrmQuotations => Set<CrmQuotation>();
    public DbSet<CrmQuotationLine> CrmQuotationLines => Set<CrmQuotationLine>();
    public DbSet<CrmQuotationTechnicalSpecification> CrmQuotationTechnicalSpecifications => Set<CrmQuotationTechnicalSpecification>();
    public DbSet<CrmQuotationAuditEvent> CrmQuotationAuditEvents => Set<CrmQuotationAuditEvent>();
    public DbSet<CrmQuotationApproval> CrmQuotationApprovals => Set<CrmQuotationApproval>();
    public DbSet<CrmTargetGroup> CrmTargetGroups => Set<CrmTargetGroup>();
    public DbSet<CrmOpportunity> CrmOpportunities => Set<CrmOpportunity>();
    public DbSet<CrmCampaign> CrmCampaigns => Set<CrmCampaign>();
    public DbSet<CorrespondenceRecord> CorrespondenceRecords => Set<CorrespondenceRecord>();
    public DbSet<InventoryItem> InventoryItems => Set<InventoryItem>();
    public DbSet<WarehouseLocation> WarehouseLocations => Set<WarehouseLocation>();
    public DbSet<InventoryMovement> InventoryMovements => Set<InventoryMovement>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<Company>().HasIndex(x => x.Code).IsUnique();
        builder.Entity<CrmCustomer>().HasAlternateKey(x => new { x.CompanyId, x.Id });
        builder.Entity<CrmActivity>().HasAlternateKey(x => new { x.CompanyId, x.Id });
        builder.Entity<CrmCustomer>().HasIndex(x => new { x.CompanyId, x.Name });
        builder.Entity<CrmCustomer>().HasIndex(x => new { x.CompanyId, x.NextFollowUpAt });
        builder.Entity<CrmActivity>().HasIndex(x => new { x.CompanyId, x.CustomerId, x.OccurredAt });
        builder.Entity<CrmPriceRequest>().Property(x => x.TrackingCode).HasMaxLength(40).IsRequired();
        builder.Entity<CrmPriceRequest>().Property(x => x.Subject).HasMaxLength(160).IsRequired();
        builder.Entity<CrmPriceRequest>().Property(x => x.CurrencyCode).HasMaxLength(3);
        builder.Entity<CrmPriceRequest>().Property(x => x.Amount).HasPrecision(18, 2);
        builder.Entity<CrmPriceRequest>().Property(x => x.InternalNotes).HasMaxLength(2000);
        builder.Entity<CrmPriceRequest>().HasAlternateKey(x => new { x.CompanyId, x.Id });
        builder.Entity<CrmPriceRequest>().HasIndex(x => new { x.CompanyId, x.TrackingCode }).IsUnique();
        builder.Entity<CrmPriceRequest>().HasIndex(x => new { x.CompanyId, x.CustomerId, x.RequestedAtUtc });
        builder.Entity<CrmPriceRequest>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<CrmQuotation>().Property(x => x.DocumentNumber).HasMaxLength(40).IsRequired();
        builder.Entity<CrmQuotation>().Property(x => x.BuyerContact).HasMaxLength(160);
        builder.Entity<CrmQuotation>().Property(x => x.OwnerUserId).HasMaxLength(450).IsRequired();
        builder.Entity<CrmQuotation>().Property(x => x.CreatedByUserId).HasMaxLength(450).IsRequired();
        builder.Entity<CrmQuotation>().Property(x => x.CurrencyCode).HasMaxLength(3).IsRequired();
        builder.Entity<CrmQuotation>().Property(x => x.PaymentTerms).HasMaxLength(500).IsRequired();
        builder.Entity<CrmQuotation>().Property(x => x.DeliveryTerms).HasMaxLength(500).IsRequired();
        builder.Entity<CrmQuotation>().Property(x => x.CommercialNotes).HasMaxLength(4000).IsRequired();
        builder.Entity<CrmQuotation>().Property(x => x.Subtotal).HasPrecision(18, 2);
        builder.Entity<CrmQuotation>().Property(x => x.DiscountTotal).HasPrecision(18, 2);
        builder.Entity<CrmQuotation>().Property(x => x.TaxTotal).HasPrecision(18, 2);
        builder.Entity<CrmQuotation>().Property(x => x.FeesTotal).HasPrecision(18, 2);
        builder.Entity<CrmQuotation>().Property(x => x.GrandTotal).HasPrecision(18, 2);
        builder.Entity<CrmQuotation>().HasAlternateKey(x => new { x.CompanyId, x.Id });
        builder.Entity<CrmQuotation>().HasIndex(x => new { x.CompanyId, x.DocumentNumber, x.RevisionNumber }).IsUnique();
        builder.Entity<CrmQuotation>().HasIndex(x => new { x.CompanyId, x.Status, x.IssueDateUtc });
        builder.Entity<CrmQuotationLine>().Property(x => x.ProductGroup).HasMaxLength(100).IsRequired();
        builder.Entity<CrmQuotationLine>().Property(x => x.ProductCode).HasMaxLength(100);
        builder.Entity<CrmQuotationLine>().Property(x => x.ProductNameSnapshot).HasMaxLength(200).IsRequired();
        builder.Entity<CrmQuotationLine>().Property(x => x.Description).HasMaxLength(2000).IsRequired();
        builder.Entity<CrmQuotationLine>().Property(x => x.Unit).HasMaxLength(40).IsRequired();
        builder.Entity<CrmQuotationLine>().Property(x => x.Quantity).HasPrecision(18, 4);
        builder.Entity<CrmQuotationLine>().Property(x => x.UnitPrice).HasPrecision(18, 4);
        builder.Entity<CrmQuotationLine>().Property(x => x.DiscountAmount).HasPrecision(18, 2);
        builder.Entity<CrmQuotationLine>().Property(x => x.TaxAmount).HasPrecision(18, 2);
        builder.Entity<CrmQuotationLine>().Property(x => x.FeesAmount).HasPrecision(18, 2);
        builder.Entity<CrmQuotationLine>().Property(x => x.LineTotal).HasPrecision(18, 2);
        builder.Entity<CrmQuotationLine>().HasAlternateKey(x => new { x.CompanyId, x.QuotationId, x.Id });
        builder.Entity<CrmQuotationLine>().HasIndex(x => new { x.CompanyId, x.QuotationId, x.LineNumber }).IsUnique();
        builder.Entity<CrmQuotationTechnicalSpecification>().Property(x => x.Name).HasMaxLength(120).IsRequired();
        builder.Entity<CrmQuotationTechnicalSpecification>().Property(x => x.Value).HasMaxLength(500).IsRequired();
        builder.Entity<CrmQuotationTechnicalSpecification>().Property(x => x.Unit).HasMaxLength(40);
        builder.Entity<CrmQuotationTechnicalSpecification>().Property(x => x.SourceNote).HasMaxLength(500);
        builder.Entity<CrmQuotationTechnicalSpecification>().HasIndex(x => new { x.CompanyId, x.QuotationId, x.DisplayOrder });
        builder.Entity<CrmQuotationAuditEvent>().Property(x => x.ActorUserId).HasMaxLength(450).IsRequired();
        builder.Entity<CrmQuotationAuditEvent>().Property(x => x.ActionKey).HasMaxLength(80).IsRequired();
        builder.Entity<CrmQuotationAuditEvent>().Property(x => x.Details).HasMaxLength(1000);
        builder.Entity<CrmQuotationAuditEvent>().HasIndex(x => new { x.CompanyId, x.QuotationId, x.OccurredAtUtc });
        builder.Entity<CrmQuotationApproval>().Property(x => x.ActorUserId).HasMaxLength(450).IsRequired();
        builder.Entity<CrmQuotationApproval>().Property(x => x.Comment).HasMaxLength(1000);
        builder.Entity<CrmQuotationApproval>().HasIndex(x => new { x.CompanyId, x.QuotationId, x.ApprovalType }).IsUnique();
        builder.Entity<CrmTargetGroup>().Property(x => x.Name).HasMaxLength(100).IsRequired();
        builder.Entity<CrmTargetGroup>().Property(x => x.Description).HasMaxLength(500);
        builder.Entity<CrmTargetGroup>().Property(x => x.CriteriaJson).HasMaxLength(2000).IsRequired();
        builder.Entity<CrmTargetGroup>().Property(x => x.CreatedByUserId).HasMaxLength(450).IsRequired();
        builder.Entity<CrmTargetGroup>().HasAlternateKey(x => new { x.CompanyId, x.Id });
        builder.Entity<CrmTargetGroup>().HasIndex(x => new { x.CompanyId, x.Name }).IsUnique();
        builder.Entity<CrmTargetGroup>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<CrmOpportunity>().Property(x => x.Title).HasMaxLength(160).IsRequired();
        builder.Entity<CrmOpportunity>().Property(x => x.Description).HasMaxLength(4000);
        builder.Entity<CrmOpportunity>().Property(x => x.Amount).HasPrecision(18, 2);
        builder.Entity<CrmOpportunity>().Property(x => x.CurrencyCode).HasMaxLength(3);
        builder.Entity<CrmOpportunity>().Property(x => x.OwnerUserId).HasMaxLength(450).IsRequired();
        builder.Entity<CrmOpportunity>().Property(x => x.Source).HasMaxLength(100);
        builder.Entity<CrmOpportunity>().Property(x => x.Competitor).HasMaxLength(160);
        builder.Entity<CrmOpportunity>().Property(x => x.LossReason).HasMaxLength(500);
        builder.Entity<CrmOpportunity>().HasAlternateKey(x => new { x.CompanyId, x.Id });
        builder.Entity<CrmOpportunity>().HasIndex(x => new { x.CompanyId, x.Stage, x.ExpectedCloseAtUtc });
        builder.Entity<CrmOpportunity>().HasIndex(x => new { x.CompanyId, x.CustomerId, x.CreatedAtUtc });
        builder.Entity<CrmOpportunity>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<CrmCampaign>().Property(x => x.Name).HasMaxLength(140).IsRequired();
        builder.Entity<CrmCampaign>().Property(x => x.Subject).HasMaxLength(180);
        builder.Entity<CrmCampaign>().Property(x => x.Message).HasMaxLength(4000);
        builder.Entity<CrmCampaign>().Property(x => x.Objective).HasMaxLength(500);
        builder.Entity<CrmCampaign>().Property(x => x.Budget).HasPrecision(18, 2);
        builder.Entity<CrmCampaign>().Property(x => x.CurrencyCode).HasMaxLength(3);
        builder.Entity<CrmCampaign>().Property(x => x.CreatedByUserId).HasMaxLength(450).IsRequired();
        builder.Entity<CrmCampaign>().HasAlternateKey(x => new { x.CompanyId, x.Id });
        builder.Entity<CrmCampaign>().HasIndex(x => new { x.CompanyId, x.Status, x.ScheduledAtUtc });
        builder.Entity<CrmCampaign>().HasIndex(x => new { x.CompanyId, x.TargetGroupId });
        builder.Entity<CrmCampaign>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<CrmQuotation>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<CrmQuotationLine>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<CrmQuotationTechnicalSpecification>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<CrmQuotationAuditEvent>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<CrmQuotationApproval>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<CrmCampaign>().HasOne<CrmTargetGroup>().WithMany()
            .HasForeignKey(x => new { x.CompanyId, x.TargetGroupId })
            .HasPrincipalKey(x => new { x.CompanyId, x.Id })
            .OnDelete(DeleteBehavior.Restrict);
        builder.Entity<CrmOpportunity>().HasOne<CrmCustomer>().WithMany()
            .HasForeignKey(x => new { x.CompanyId, x.CustomerId })
            .HasPrincipalKey(x => new { x.CompanyId, x.Id })
            .OnDelete(DeleteBehavior.Restrict);
        builder.Entity<CrmActivity>().HasOne<CrmCustomer>().WithMany()
            .HasForeignKey(x => new { x.CompanyId, x.CustomerId })
            .HasPrincipalKey(x => new { x.CompanyId, x.Id })
            .OnDelete(DeleteBehavior.Restrict);
        builder.Entity<CrmPriceRequest>().HasOne(x => x.Customer).WithMany()
            .HasForeignKey(x => new { x.CompanyId, x.CustomerId })
            .HasPrincipalKey(x => new { x.CompanyId, x.Id })
            .OnDelete(DeleteBehavior.Restrict);
        builder.Entity<CorrespondenceRecord>().Property(x => x.TrackingNumber).HasMaxLength(40).IsRequired();
        builder.Entity<CorrespondenceRecord>().Property(x => x.Subject).HasMaxLength(200).IsRequired();
        builder.Entity<CorrespondenceRecord>().Property(x => x.Counterparty).HasMaxLength(160).IsRequired();
        builder.Entity<CorrespondenceRecord>().Property(x => x.ExternalReference).HasMaxLength(100);
        builder.Entity<CorrespondenceRecord>().Property(x => x.Department).HasMaxLength(100);
        builder.Entity<CorrespondenceRecord>().Property(x => x.Body).HasMaxLength(8000);
        builder.Entity<CorrespondenceRecord>().Property(x => x.CreatedByUserId).HasMaxLength(450).IsRequired();
        builder.Entity<CorrespondenceRecord>().Property(x => x.AssignedToUserId).HasMaxLength(450);
        builder.Entity<CorrespondenceRecord>().HasAlternateKey(x => new { x.CompanyId, x.Id });
        builder.Entity<CorrespondenceRecord>().HasIndex(x => new { x.CompanyId, x.TrackingNumber }).IsUnique();
        builder.Entity<CorrespondenceRecord>().HasIndex(x => new { x.CompanyId, x.Direction, x.Status, x.RegisteredAtUtc });
        builder.Entity<CorrespondenceRecord>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);        builder.Entity<InventoryItem>().Property(x => x.Sku).HasMaxLength(64).IsRequired();
        builder.Entity<InventoryItem>().Property(x => x.Name).HasMaxLength(200).IsRequired();
        builder.Entity<InventoryItem>().Property(x => x.Unit).HasMaxLength(30).IsRequired();
        builder.Entity<InventoryItem>().Property(x => x.ReorderPoint).HasPrecision(18, 3);
        builder.Entity<InventoryItem>().HasAlternateKey(x => new { x.CompanyId, x.Id });
        builder.Entity<InventoryItem>().HasIndex(x => new { x.CompanyId, x.Sku }).IsUnique();
        builder.Entity<InventoryItem>().ToTable(t => t.HasCheckConstraint("CK_InventoryItems_ReorderPoint_NonNegative", "[ReorderPoint] >= (0)"));
        builder.Entity<InventoryItem>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);

        builder.Entity<WarehouseLocation>().Property(x => x.Code).HasMaxLength(32).IsRequired();
        builder.Entity<WarehouseLocation>().Property(x => x.Name).HasMaxLength(120).IsRequired();
        builder.Entity<WarehouseLocation>().Property(x => x.Description).HasMaxLength(500);
        builder.Entity<WarehouseLocation>().HasAlternateKey(x => new { x.CompanyId, x.Id });
        builder.Entity<WarehouseLocation>().HasIndex(x => new { x.CompanyId, x.Code }).IsUnique();
        builder.Entity<WarehouseLocation>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);

        builder.Entity<InventoryMovement>().Property(x => x.Quantity).HasPrecision(18, 3);
        builder.Entity<InventoryMovement>().Property(x => x.ReferenceNumber).HasMaxLength(80);
        builder.Entity<InventoryMovement>().Property(x => x.Notes).HasMaxLength(1000);
        builder.Entity<InventoryMovement>().Property(x => x.CreatedByUserId).HasMaxLength(450).IsRequired();
        builder.Entity<InventoryMovement>().HasIndex(x => new { x.CompanyId, x.InventoryItemId, x.WarehouseLocationId, x.OccurredAtUtc });
        builder.Entity<InventoryMovement>().HasIndex(x => new { x.CompanyId, x.WarehouseLocationId });
        builder.Entity<InventoryMovement>().ToTable(t => { t.HasCheckConstraint("CK_InventoryMovements_Quantity_Positive", "[Quantity] > (0)"); t.HasCheckConstraint("CK_InventoryMovements_Type_Valid", "[Type] IN (1, 2, 3, 4)"); });
        builder.Entity<InventoryMovement>().HasOne(x => x.InventoryItem).WithMany().HasForeignKey(x => new { x.CompanyId, x.InventoryItemId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<InventoryMovement>().HasOne(x => x.WarehouseLocation).WithMany().HasForeignKey(x => new { x.CompanyId, x.WarehouseLocationId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<InventoryMovement>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<CrmQuotation>().HasOne(x => x.Customer).WithMany()
            .HasForeignKey(x => new { x.CompanyId, x.CustomerId })
            .HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<CrmQuotation>().HasOne<CrmPriceRequest>().WithMany()
            .HasForeignKey(x => new { x.CompanyId, x.PriceRequestId })
            .HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<CrmQuotation>().HasOne<CrmQuotation>().WithMany()
            .HasForeignKey(x => new { x.CompanyId, x.SupersedesQuotationId })
            .HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<CrmQuotationLine>().HasOne(x => x.Quotation).WithMany(x => x.Lines)
            .HasForeignKey(x => new { x.CompanyId, x.QuotationId })
            .HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Cascade);
        builder.Entity<CrmQuotationTechnicalSpecification>().HasOne<CrmQuotation>().WithMany(x => x.TechnicalSpecifications)
            .HasForeignKey(x => new { x.CompanyId, x.QuotationId })
            .HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Cascade);
        builder.Entity<CrmQuotationTechnicalSpecification>().HasOne<CrmQuotationLine>().WithMany(x => x.TechnicalSpecifications)
            .HasForeignKey(x => new { x.CompanyId, x.QuotationId, x.QuotationLineId })
            .HasPrincipalKey(x => new { x.CompanyId, x.QuotationId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<CrmQuotationAuditEvent>().HasOne<CrmQuotation>().WithMany(x => x.AuditEvents)
            .HasForeignKey(x => new { x.CompanyId, x.QuotationId })
            .HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Cascade);
        builder.Entity<CrmQuotationApproval>().HasOne<CrmQuotation>().WithMany(x => x.Approvals)
            .HasForeignKey(x => new { x.CompanyId, x.QuotationId })
            .HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Cascade);        builder.Entity<VoipCall>().Property(x => x.Provider).HasMaxLength(40).IsRequired();
        builder.Entity<VoipCall>().Property(x => x.ExternalCallId).HasMaxLength(128).IsRequired();
        builder.Entity<VoipCall>().Property(x => x.CallerNumberNormalized).HasMaxLength(32);
        builder.Entity<VoipCall>().Property(x => x.CalledNumberNormalized).HasMaxLength(32);
        builder.Entity<VoipCall>().Property(x => x.Extension).HasMaxLength(32);
        builder.Entity<VoipCall>().Property(x => x.Direction).HasMaxLength(16);
        builder.Entity<VoipCall>().Property(x => x.Disposition).HasMaxLength(32);
        builder.Entity<VoipCall>().Property(x => x.RecordingReference).HasMaxLength(512);
        builder.Entity<VoipCall>().HasIndex(x => new { x.CompanyId, x.Provider, x.ExternalCallId }).IsUnique();
        builder.Entity<VoipCall>().HasIndex(x => new { x.CompanyId, x.CustomerId, x.StartedAtUtc });
        builder.Entity<VoipCall>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<VoipCall>().HasOne(x => x.Customer).WithMany()
            .HasForeignKey(x => new { x.CompanyId, x.CustomerId })
            .HasPrincipalKey(x => new { x.CompanyId, x.Id })
            .OnDelete(DeleteBehavior.Restrict);
        builder.Entity<UserCompanyMembership>().Property(x => x.VoipExtension).HasMaxLength(32);
        builder.Entity<UserCompanyMembership>().HasIndex(x => new { x.UserId, x.CompanyId }).IsUnique();
        builder.Entity<UserCompanyMembership>().HasIndex(x => new { x.CompanyId, x.VoipExtension })
            .IsUnique().HasFilter("[VoipExtension] IS NOT NULL");
        builder.Entity<CompanyModuleSetting>().HasIndex(x => new { x.CompanyId, x.ModuleKey }).IsUnique();
        // Composite alternate key makes task-to-project links tenant-bound at the database level.
        builder.Entity<WorkProject>().HasAlternateKey(x => new { x.CompanyId, x.Id });
        builder.Entity<ProjectMember>().HasIndex(x => new { x.CompanyId, x.ProjectId, x.UserId }).IsUnique();
        builder.Entity<ProjectMember>().HasOne(x => x.Project).WithMany()
            .HasForeignKey(x => new { x.CompanyId, x.ProjectId })
            .HasPrincipalKey(x => new { x.CompanyId, x.Id })
            .OnDelete(DeleteBehavior.Cascade);
        builder.Entity<ProjectTask>().HasOne(x => x.Project).WithMany()
            .HasForeignKey(x => new { x.CompanyId, x.ProjectId })
            .HasPrincipalKey(x => new { x.CompanyId, x.Id })
            .OnDelete(DeleteBehavior.Restrict);

        // Fail-closed: tenant-owned records are invisible without a validated active company.
        builder.Entity<ServiceRequest>().HasAlternateKey(x => new { x.CompanyId, x.Id });
        builder.Entity<ServiceRequestMessage>().Property(x => x.AuthorUserId).HasMaxLength(450).IsRequired();
        builder.Entity<ServiceRequestMessage>().Property(x => x.Body).HasMaxLength(4000).IsRequired();
        builder.Entity<ServiceRequestMessage>().HasIndex(x => new { x.CompanyId, x.ServiceRequestId, x.CreatedAtUtc });
        builder.Entity<ServiceRequestSlaPolicy>().Property(x => x.UpdatedByUserId).HasMaxLength(450).IsRequired();
        builder.Entity<ServiceRequestSlaPolicy>().HasIndex(x => new { x.CompanyId, x.Priority }).IsUnique();
        builder.Entity<ServiceRequestMessage>().HasOne<ServiceRequest>().WithMany()
            .HasForeignKey(x => new { x.CompanyId, x.ServiceRequestId })
            .HasPrincipalKey(x => new { x.CompanyId, x.Id })
            .OnDelete(DeleteBehavior.Cascade);
        // Fail-closed: tenant-owned records are invisible without a validated active company.
        builder.Entity<ServiceRequest>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<ServiceRequestMessage>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<ServiceRequestSlaPolicy>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<WorkProject>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<ProjectTask>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<ProjectMember>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<CompanyModuleSetting>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<CompanyMenuPermission>().HasKey(x => new { x.CompanyId, x.Role, x.MenuKey });
        builder.Entity<CompanyMenuPermission>().Property(x => x.Role).HasMaxLength(40).IsRequired();
        builder.Entity<CompanyMenuPermission>().Property(x => x.MenuKey).HasMaxLength(60).IsRequired();
        builder.Entity<CompanyMenuPermission>().Property(x => x.UpdatedByUserId).HasMaxLength(450).IsRequired();
        builder.Entity<CompanyMenuPermission>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<PortalNotification>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<PortalNote>().Property(x => x.UserId).HasMaxLength(450).IsRequired();
        builder.Entity<PortalNote>().Property(x => x.Title).HasMaxLength(160).IsRequired();
        builder.Entity<PortalNote>().Property(x => x.Body).HasMaxLength(4000).IsRequired();
        builder.Entity<PortalNote>().HasIndex(x => new { x.CompanyId, x.UserId, x.IsCompleted, x.ReminderAtUtc });
        builder.Entity<PortalNote>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<PortalDirectMessage>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<PortalMessageAttachment>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<PortalActivityLog>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<CrmCustomer>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<CrmActivity>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<PortalDirectMessage>().HasAlternateKey(x => new { x.CompanyId, x.Id });
        builder.Entity<PortalDirectMessage>().HasIndex(x => new { x.CompanyId, x.SenderId, x.RecipientId, x.SentAt });
        builder.Entity<PortalMessageAttachment>().HasOne(x => x.Message).WithMany(x => x.Attachments)
            .HasForeignKey(x => new { x.CompanyId, x.MessageId })
            .HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Cascade);
    }

    // Route every EF save overload through the same tenant boundary. Overriding only the
    // parameterless overloads would leave SaveChanges(bool) and SaveChangesAsync(bool, token)
    // as alternate write paths that could bypass tenant validation.
    public override int SaveChanges() => SaveChanges(acceptAllChangesOnSuccess: true);

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        EnforceTenantWriteBoundary();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        => SaveChangesAsync(acceptAllChangesOnSuccess: true, cancellationToken);

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        EnforceTenantWriteBoundary();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    private void EnforceTenantWriteBoundary()
    {
        var tenantId = CurrentCompanyId;
        foreach (var entry in ChangeTracker.Entries())
        {
            if (entry.Entity is not ServiceRequest and not ServiceRequestMessage and not ServiceRequestSlaPolicy and not WorkProject and not ProjectTask and not ProjectMember and not CompanyModuleSetting and not PortalNotification and not PortalNote and not PortalDirectMessage and not PortalMessageAttachment and not PortalActivityLog and not CrmCustomer and not CrmActivity and not VoipCall and not CrmPriceRequest and not CrmTargetGroup and not CrmOpportunity and not CrmCampaign and not CorrespondenceRecord and not CrmQuotation and not CrmQuotationLine and not CrmQuotationTechnicalSpecification and not CrmQuotationAuditEvent and not CrmQuotationApproval and not InventoryItem and not WarehouseLocation and not InventoryMovement and not CompanyMenuPermission)
                continue;

            if (tenantId is null || tenantId <= 0)
                throw new InvalidOperationException("Tenant-scoped writes are blocked because no validated active company is selected.");

            var companyProperty = entry.Property(nameof(ServiceRequest.CompanyId));
            if (entry.State == EntityState.Added)
            {
                companyProperty.CurrentValue = tenantId.Value;
                continue;
            }

            if (entry.State is EntityState.Modified or EntityState.Deleted)
            {
                if (Convert.ToInt32(companyProperty.OriginalValue) != tenantId.Value)
                    throw new InvalidOperationException("Cross-company write blocked by tenant security boundary.");
                if (entry.State == EntityState.Modified)
                    companyProperty.CurrentValue = tenantId.Value;
            }
        }
    }
}