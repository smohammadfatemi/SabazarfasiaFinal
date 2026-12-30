using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Models;
using SabaWorkPortal.Services;

namespace SabaWorkPortal.Data;

public class PortalDbContext(DbContextOptions<PortalDbContext> options, ICompanyScope scope)
    : IdentityDbContext<PortalUser>(options)
{
    public int? CurrentCompanyId => scope.CompanyId;
    private bool _allowInitialSetupMembershipWrite;

    public DbSet<ServiceRequest> ServiceRequests => Set<ServiceRequest>();
    public DbSet<WorkProject> Projects => Set<WorkProject>();
    public DbSet<ProjectTask> ProjectTasks => Set<ProjectTask>();
    public DbSet<ProjectMember> ProjectMembers => Set<ProjectMember>();
    public DbSet<PortalModule> PortalModules => Set<PortalModule>();
    public DbSet<Company> Companies => Set<Company>();
    public DbSet<UserCompanyMembership> CompanyMemberships => Set<UserCompanyMembership>();
    public DbSet<CompanyModuleSetting> CompanyModuleSettings => Set<CompanyModuleSetting>();
    public DbSet<PortalNotification> Notifications => Set<PortalNotification>();
    public DbSet<PortalNote> Notes => Set<PortalNote>();
    public DbSet<PortalDirectMessage> DirectMessages => Set<PortalDirectMessage>();
    public DbSet<PortalMessageAttachment> MessageAttachments => Set<PortalMessageAttachment>();
    public DbSet<PortalActivityLog> ActivityLogs => Set<PortalActivityLog>();
    public DbSet<CrmCustomer> CrmCustomers => Set<CrmCustomer>();
    public DbSet<CrmActivity> CrmActivities => Set<CrmActivity>();
    public DbSet<VoipCall> VoipCalls => Set<VoipCall>();
    public DbSet<CrmPriceRequest> CrmPriceRequests => Set<CrmPriceRequest>();
    public DbSet<CrmTargetGroup> CrmTargetGroups => Set<CrmTargetGroup>();
    public DbSet<CrmOpportunity> CrmOpportunities => Set<CrmOpportunity>();
    public DbSet<CrmCampaign> CrmCampaigns => Set<CrmCampaign>();
    public DbSet<EmployeeSuggestion> EmployeeSuggestions => Set<EmployeeSuggestion>();
    public DbSet<SuggestionEvent> SuggestionEvents => Set<SuggestionEvent>();
    public DbSet<SuggestionContributor> SuggestionContributors => Set<SuggestionContributor>();
    public DbSet<SuggestionReviewVote> SuggestionReviewVotes => Set<SuggestionReviewVote>();
    public DbSet<CompanySuggestionPolicy> CompanySuggestionPolicies => Set<CompanySuggestionPolicy>();
    public DbSet<SuggestionAttachment> SuggestionAttachments => Set<SuggestionAttachment>();
    public DbSet<SuggestionEffectivenessReview> SuggestionEffectivenessReviews => Set<SuggestionEffectivenessReview>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        // Bind tenant ownership into UPDATE/DELETE predicates. A detached entity cannot
        // spoof CompanyId to another tenant and still match the stored row.
        builder.Entity<ServiceRequest>().Property(x => x.CompanyId).IsConcurrencyToken();
        builder.Entity<WorkProject>().Property(x => x.CompanyId).IsConcurrencyToken();
        builder.Entity<ProjectTask>().Property(x => x.CompanyId).IsConcurrencyToken();
        builder.Entity<ProjectMember>().Property(x => x.CompanyId).IsConcurrencyToken();
        builder.Entity<CompanyModuleSetting>().Property(x => x.CompanyId).IsConcurrencyToken();
        builder.Entity<PortalNotification>().Property(x => x.CompanyId).IsConcurrencyToken();
        builder.Entity<PortalNote>().Property(x => x.CompanyId).IsConcurrencyToken();
        builder.Entity<PortalDirectMessage>().Property(x => x.CompanyId).IsConcurrencyToken();
        builder.Entity<PortalMessageAttachment>().Property(x => x.CompanyId).IsConcurrencyToken();
        builder.Entity<PortalActivityLog>().Property(x => x.CompanyId).IsConcurrencyToken();
        builder.Entity<UserCompanyMembership>().Property(x => x.CompanyId).IsConcurrencyToken();
        builder.Entity<CrmCustomer>().Property(x => x.CompanyId).IsConcurrencyToken();
        builder.Entity<CrmActivity>().Property(x => x.CompanyId).IsConcurrencyToken();
        builder.Entity<VoipCall>().Property(x => x.CompanyId).IsConcurrencyToken();
        builder.Entity<CrmPriceRequest>().Property(x => x.CompanyId).IsConcurrencyToken();
        builder.Entity<CrmTargetGroup>().Property(x => x.CompanyId).IsConcurrencyToken();
        builder.Entity<CrmOpportunity>().Property(x => x.CompanyId).IsConcurrencyToken();
        builder.Entity<CrmCampaign>().Property(x => x.CompanyId).IsConcurrencyToken();
        builder.Entity<EmployeeSuggestion>().Property(x => x.CompanyId).IsConcurrencyToken();
        builder.Entity<SuggestionEvent>().Property(x => x.CompanyId).IsConcurrencyToken();
        builder.Entity<SuggestionContributor>().Property(x => x.CompanyId).IsConcurrencyToken();
        builder.Entity<SuggestionReviewVote>().Property(x => x.CompanyId).IsConcurrencyToken();
        builder.Entity<CompanySuggestionPolicy>().Property(x => x.CompanyId).IsConcurrencyToken();
        builder.Entity<SuggestionAttachment>().Property(x => x.CompanyId).IsConcurrencyToken();
        builder.Entity<SuggestionEffectivenessReview>().Property(x => x.CompanyId).IsConcurrencyToken();


        // Employee suggestions are tenant-owned. Composite principal keys and foreign keys
        // ensure a child row can never reference a suggestion belonging to another company.
        builder.Entity<EmployeeSuggestion>().HasAlternateKey(x => new { x.CompanyId, x.Id });
        builder.Entity<EmployeeSuggestion>().HasOne<Company>().WithMany()
            .HasForeignKey(x => x.CompanyId).OnDelete(DeleteBehavior.Cascade);
        builder.Entity<EmployeeSuggestion>().Property(x => x.VerifiedGrossBenefit).HasPrecision(18, 2);
        builder.Entity<EmployeeSuggestion>().Property(x => x.ImplementationCost).HasPrecision(18, 2);
        builder.Entity<EmployeeSuggestion>().Property(x => x.VerifiedNetBenefit).HasPrecision(18, 2);
        builder.Entity<EmployeeSuggestion>().Property(x => x.ProposedRewardAmount).HasPrecision(18, 2);
        builder.Entity<EmployeeSuggestion>().Property(x => x.ApprovedRewardAmount).HasPrecision(18, 2);
        builder.Entity<EmployeeSuggestion>().HasIndex(x => new { x.CompanyId, x.TrackingCode }).IsUnique();
        builder.Entity<EmployeeSuggestion>().HasIndex(x => new { x.CompanyId, x.Status, x.SubmittedAtUtc });

        builder.Entity<SuggestionEvent>().HasOne<EmployeeSuggestion>().WithMany(x => x.Events)
            .HasForeignKey(x => new { x.CompanyId, x.SuggestionId })
            .HasPrincipalKey(x => new { x.CompanyId, x.Id })
            .OnDelete(DeleteBehavior.Cascade);
        builder.Entity<SuggestionEvent>().HasIndex(x => new { x.CompanyId, x.SuggestionId, x.OccurredAtUtc });

        builder.Entity<SuggestionContributor>().HasOne<EmployeeSuggestion>().WithMany(x => x.Contributors)
            .HasForeignKey(x => new { x.CompanyId, x.SuggestionId })
            .HasPrincipalKey(x => new { x.CompanyId, x.Id })
            .OnDelete(DeleteBehavior.Cascade);
        builder.Entity<SuggestionContributor>().HasIndex(x => new { x.CompanyId, x.SuggestionId, x.UserId }).IsUnique();

        builder.Entity<SuggestionReviewVote>().HasOne<EmployeeSuggestion>().WithMany(x => x.ReviewVotes)
            .HasForeignKey(x => new { x.CompanyId, x.SuggestionId })
            .HasPrincipalKey(x => new { x.CompanyId, x.Id })
            .OnDelete(DeleteBehavior.Cascade);
        builder.Entity<SuggestionReviewVote>().HasIndex(x => new { x.CompanyId, x.SuggestionId, x.ReviewerUserId }).IsUnique();

        builder.Entity<SuggestionAttachment>().HasOne<EmployeeSuggestion>().WithMany(x => x.Attachments)
            .HasForeignKey(x => new { x.CompanyId, x.SuggestionId })
            .HasPrincipalKey(x => new { x.CompanyId, x.Id })
            .OnDelete(DeleteBehavior.Cascade);
        builder.Entity<SuggestionAttachment>().HasIndex(x => new { x.CompanyId, x.StorageKey }).IsUnique();

        builder.Entity<SuggestionEffectivenessReview>().HasOne<EmployeeSuggestion>().WithMany(x => x.EffectivenessReviews)
            .HasForeignKey(x => new { x.CompanyId, x.SuggestionId })
            .HasPrincipalKey(x => new { x.CompanyId, x.Id })
            .OnDelete(DeleteBehavior.Cascade);
        builder.Entity<SuggestionEffectivenessReview>().HasIndex(x => new { x.CompanyId, x.SuggestionId, x.ReviewPeriodMonths }).IsUnique();
        builder.Entity<SuggestionEffectivenessReview>().Property(x => x.VerifiedNetBenefit).HasPrecision(18, 2);

        builder.Entity<CompanySuggestionPolicy>().HasIndex(x => x.CompanyId).IsUnique();
        builder.Entity<CompanySuggestionPolicy>().HasOne<Company>().WithMany()
            .HasForeignKey(x => x.CompanyId).OnDelete(DeleteBehavior.Cascade);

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
        builder.Entity<VoipCall>().Property(x => x.Provider).HasMaxLength(40).IsRequired();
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
        builder.Entity<ServiceRequest>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<WorkProject>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<ProjectTask>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<ProjectMember>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<CompanyModuleSetting>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<UserCompanyMembership>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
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
        builder.Entity<EmployeeSuggestion>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<SuggestionEvent>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<SuggestionContributor>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<SuggestionReviewVote>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<CompanySuggestionPolicy>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<SuggestionAttachment>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<SuggestionEffectivenessReview>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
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

    // The first installation has no authenticated company context yet. Permit exactly
    // one narrowly validated CompanyAdmin membership for the first SuperAdmin account.
    public async Task<int> SaveInitialSetupMembershipAsync(int companyId, string userId, CancellationToken cancellationToken = default)
    {
        if (CurrentCompanyId is not null)
            throw new InvalidOperationException("Initial setup membership writes are only available before a company context exists.");

        var pending = ChangeTracker.Entries<UserCompanyMembership>()
            .Where(x => x.State == EntityState.Added)
            .ToList();
        if (pending.Count != 1 || pending[0].Entity.CompanyId != companyId
            || pending[0].Entity.UserId != userId || pending[0].Entity.Role != "CompanyAdmin"
            || !pending[0].Entity.IsActive)
            throw new InvalidOperationException("Initial setup may create only the first active CompanyAdmin membership.");

        var isFirstCompanyAndUser = await Companies.CountAsync(cancellationToken) == 1
            && await Users.CountAsync(cancellationToken) == 1
            && await Companies.AnyAsync(x => x.Id == companyId && x.IsActive, cancellationToken);
        var hasGlobalSuperAdmin = await UserRoles.Join(Roles, userRole => userRole.RoleId, role => role.Id,
                (userRole, role) => new { userRole.UserId, role.Name })
            .AnyAsync(x => x.UserId == userId && x.Name == "SuperAdmin", cancellationToken);
        if (!isFirstCompanyAndUser || !hasGlobalSuperAdmin)
            throw new InvalidOperationException("Initial setup membership does not match the first verified SuperAdmin installation.");

        _allowInitialSetupMembershipWrite = true;
        try
        {
            return await SaveChangesAsync(cancellationToken);
        }
        finally
        {
            _allowInitialSetupMembershipWrite = false;
        }
    }

    private void EnforceTenantWriteBoundary()
    {
        var tenantId = CurrentCompanyId;
        foreach (var entry in ChangeTracker.Entries())
        {
            // Fail closed for every mapped entity carrying CompanyId, including future modules.
            if (entry.Metadata.FindProperty(nameof(ServiceRequest.CompanyId)) is null)
                continue;

            if (tenantId is null || tenantId <= 0)
            {
                if (_allowInitialSetupMembershipWrite
                    && entry.Entity is UserCompanyMembership
                    && entry.State == EntityState.Added)
                    continue;
                throw new InvalidOperationException("Tenant-scoped writes are blocked because no validated active company is selected.");
            }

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
