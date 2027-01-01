using System.Security.Claims;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Models;
using SabaWorkPortal.Services;

namespace SabaWorkPortal.Data;

public partial class PortalDbContext(DbContextOptions<PortalDbContext> options, ICompanyScope scope, IHttpContextAccessor? httpContextAccessor = null)
    : IdentityDbContext<PortalUser>(options)
{
    public int? CurrentCompanyId => scope.CompanyId;
    public string? CurrentUserId => httpContextAccessor?.HttpContext?.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value;

    public DbSet<ServiceRequest> ServiceRequests => Set<ServiceRequest>();
    public DbSet<WorkProject> Projects => Set<WorkProject>();
    public DbSet<ProjectTask> ProjectTasks => Set<ProjectTask>();
    public DbSet<ProjectMember> ProjectMembers => Set<ProjectMember>();
    public DbSet<ProjectPhase> ProjectPhases => Set<ProjectPhase>();
    public DbSet<ProjectMilestone> ProjectMilestones => Set<ProjectMilestone>();
    public DbSet<ProjectRisk> ProjectRisks => Set<ProjectRisk>();
    public DbSet<ProjectBaseline> ProjectBaselines => Set<ProjectBaseline>();
    public DbSet<ProjectProgressReport> ProjectProgressReports => Set<ProjectProgressReport>();
    public DbSet<PortalModule> PortalModules => Set<PortalModule>();
    public DbSet<Company> Companies => Set<Company>();
    public DbSet<UserCompanyMembership> CompanyMemberships => Set<UserCompanyMembership>();
    public DbSet<CompanyModuleSetting> CompanyModuleSettings => Set<CompanyModuleSetting>();
    public DbSet<CompanyIntegrationConnection> CompanyIntegrationConnections => Set<CompanyIntegrationConnection>();
    public DbSet<PortalNotification> Notifications => Set<PortalNotification>();
    public DbSet<PortalNote> Notes => Set<PortalNote>();
    public DbSet<KnowledgeArticle> KnowledgeArticles => Set<KnowledgeArticle>();
    public DbSet<ControlledDocument> ControlledDocuments => Set<ControlledDocument>();
    public DbSet<DocumentChangeRequest> DocumentChangeRequests => Set<DocumentChangeRequest>();
    public DbSet<WorkflowDefinition> WorkflowDefinitions => Set<WorkflowDefinition>();
    public DbSet<WorkflowStage> WorkflowStages => Set<WorkflowStage>();
    public DbSet<WorkflowTransition> WorkflowTransitions => Set<WorkflowTransition>();
    public DbSet<WorkflowInstance> WorkflowInstances => Set<WorkflowInstance>();
    public DbSet<WorkflowTask> WorkflowTasks => Set<WorkflowTask>();
    public DbSet<WorkflowHistory> WorkflowHistories => Set<WorkflowHistory>();
    public DbSet<PortalDirectMessage> DirectMessages => Set<PortalDirectMessage>();
    public DbSet<PortalMessageAttachment> MessageAttachments => Set<PortalMessageAttachment>();
    public DbSet<PortalActivityLog> ActivityLogs => Set<PortalActivityLog>();
    public DbSet<PortalActivityLogArchive> ActivityLogArchives => Set<PortalActivityLogArchive>();
    public DbSet<DailyQuoteEntry> DailyQuotes => Set<DailyQuoteEntry>();
    public DbSet<CrmCustomer> CrmCustomers => Set<CrmCustomer>();
public DbSet<CrmCustomerProfile> CrmCustomerProfiles => Set<CrmCustomerProfile>();
    public DbSet<CrmContact> CrmContacts => Set<CrmContact>();
public DbSet<CrmContactCustomerLink> CrmContactCustomerLinks => Set<CrmContactCustomerLink>();
    public DbSet<CrmContactGroup> CrmContactGroups => Set<CrmContactGroup>();
    public DbSet<CrmContactGroupMember> CrmContactGroupMembers => Set<CrmContactGroupMember>();
    public DbSet<CrmActivity> CrmActivities => Set<CrmActivity>();
    public DbSet<VoipCall> VoipCalls => Set<VoipCall>();
    public DbSet<CrmPriceRequest> CrmPriceRequests => Set<CrmPriceRequest>();
    public DbSet<ServiceRequestMessage> ServiceRequestMessages => Set<ServiceRequestMessage>();
    public DbSet<ServiceRequestSlaPolicy> ServiceRequestSlaPolicies => Set<ServiceRequestSlaPolicy>();
    public DbSet<CompanyMenuPermission> CompanyMenuPermissions => Set<CompanyMenuPermission>();
    public DbSet<CrmQuotation> CrmQuotations => Set<CrmQuotation>();
    public DbSet<CrmQuotationLine> CrmQuotationLines => Set<CrmQuotationLine>();
    public DbSet<CrmQuotationTechnicalSpecification> CrmQuotationTechnicalSpecifications => Set<CrmQuotationTechnicalSpecification>();
    public DbSet<CrmQuotationAuditEvent> CrmQuotationAuditEvents => Set<CrmQuotationAuditEvent>();
    public DbSet<CrmQuotationApproval> CrmQuotationApprovals => Set<CrmQuotationApproval>();
    public DbSet<SalesOrder> SalesOrders => Set<SalesOrder>();
    public DbSet<SalesOrderLine> SalesOrderLines => Set<SalesOrderLine>();
    public DbSet<SalesOrderEvent> SalesOrderEvents => Set<SalesOrderEvent>();
    public DbSet<MoadianProductMapping> MoadianProductMappings => Set<MoadianProductMapping>();
    public DbSet<MoadianInvoiceSubmission> MoadianInvoiceSubmissions => Set<MoadianInvoiceSubmission>();
    public DbSet<MoadianInvoiceEvent> MoadianInvoiceEvents => Set<MoadianInvoiceEvent>();
    public DbSet<ForeignExportOrder> ForeignExportOrders => Set<ForeignExportOrder>();
    public DbSet<ForeignCustomsDeclaration> ForeignCustomsDeclarations => Set<ForeignCustomsDeclaration>();
    public DbSet<ForeignCustomsDeclarationLine> ForeignCustomsDeclarationLines => Set<ForeignCustomsDeclarationLine>();
    public DbSet<ForeignTradeDocument> ForeignTradeDocuments => Set<ForeignTradeDocument>();
    public DbSet<ForeignExportCost> ForeignExportCosts => Set<ForeignExportCost>();
    public DbSet<ForeignCustomsStatusEvent> ForeignCustomsStatusEvents => Set<ForeignCustomsStatusEvent>();
    public DbSet<ForeignExportShipment> ForeignExportShipments => Set<ForeignExportShipment>();
    public DbSet<ForeignExportShipmentLine> ForeignExportShipmentLines => Set<ForeignExportShipmentLine>();
    public DbSet<ForeignExportShipmentContainer> ForeignExportShipmentContainers => Set<ForeignExportShipmentContainer>();
    public DbSet<ForeignExportShipmentStatusEvent> ForeignExportShipmentStatusEvents => Set<ForeignExportShipmentStatusEvent>();
    public DbSet<ForeignExportExchangeCommitment> ForeignExportExchangeCommitments => Set<ForeignExportExchangeCommitment>();
    public DbSet<ForeignExportExchangeAllocation> ForeignExportExchangeAllocations => Set<ForeignExportExchangeAllocation>();
    public DbSet<ForeignExportExchangeAllocationReversal> ForeignExportExchangeAllocationReversals => Set<ForeignExportExchangeAllocationReversal>();
    public DbSet<InventoryItem> InventoryItems => Set<InventoryItem>();
    public DbSet<WarehouseLocation> WarehouseLocations => Set<WarehouseLocation>();
    public DbSet<InventoryMovement> InventoryMovements => Set<InventoryMovement>();
    public DbSet<InventoryLot> InventoryLots => Set<InventoryLot>();
    public DbSet<InventoryValuationLayer> InventoryValuationLayers => Set<InventoryValuationLayer>();
    public DbSet<InventoryValuationAllocation> InventoryValuationAllocations => Set<InventoryValuationAllocation>();
    public DbSet<InventoryValuationTransferLine> InventoryValuationTransferLines => Set<InventoryValuationTransferLine>();
    public DbSet<InventoryValuationTransferReversal> InventoryValuationTransferReversals => Set<InventoryValuationTransferReversal>();
    public DbSet<InventoryCategory> InventoryCategories => Set<InventoryCategory>();
    public DbSet<InventoryUnit> InventoryUnits => Set<InventoryUnit>();
    public DbSet<InventoryUnitConversion> InventoryUnitConversions => Set<InventoryUnitConversion>();
    public DbSet<InventoryBin> InventoryBins => Set<InventoryBin>();
    public DbSet<InventoryCount> InventoryCounts => Set<InventoryCount>();
    public DbSet<InventoryCountLine> InventoryCountLines => Set<InventoryCountLine>();
    public DbSet<InventoryRequest> InventoryRequests => Set<InventoryRequest>();
    public DbSet<InventoryRequestLine> InventoryRequestLines => Set<InventoryRequestLine>();
    public DbSet<InventoryReservation> InventoryReservations => Set<InventoryReservation>();
    public DbSet<ProcurementSupplier> ProcurementSuppliers => Set<ProcurementSupplier>();
    public DbSet<PurchaseRequest> PurchaseRequests => Set<PurchaseRequest>();
    public DbSet<PurchaseRequestLine> PurchaseRequestLines => Set<PurchaseRequestLine>();
    public DbSet<ProcurementRfq> ProcurementRfqs => Set<ProcurementRfq>();
    public DbSet<ProcurementRfqInvitation> ProcurementRfqInvitations => Set<ProcurementRfqInvitation>();
    public DbSet<ProcurementQuotation> ProcurementQuotations => Set<ProcurementQuotation>();
    public DbSet<ProcurementQuotationLine> ProcurementQuotationLines => Set<ProcurementQuotationLine>();
    public DbSet<PurchaseOrder> PurchaseOrders => Set<PurchaseOrder>();
    public DbSet<PurchaseOrderLine> PurchaseOrderLines => Set<PurchaseOrderLine>();
    public DbSet<ProcurementGoodsReceipt> ProcurementGoodsReceipts => Set<ProcurementGoodsReceipt>();
    public DbSet<ProcurementGoodsReceiptLine> ProcurementGoodsReceiptLines => Set<ProcurementGoodsReceiptLine>();
    public DbSet<ProcurementServiceAcceptance> ProcurementServiceAcceptances => Set<ProcurementServiceAcceptance>();
    public DbSet<SupplierInvoice> SupplierInvoices => Set<SupplierInvoice>();
    public DbSet<SupplierInvoiceLine> SupplierInvoiceLines => Set<SupplierInvoiceLine>();
    public DbSet<SupplierPayment> SupplierPayments => Set<SupplierPayment>();
    public DbSet<SupplierPaymentAllocation> SupplierPaymentAllocations => Set<SupplierPaymentAllocation>();
    public DbSet<ManufacturingBom> ManufacturingBoms => Set<ManufacturingBom>();
    public DbSet<ManufacturingBomLine> ManufacturingBomLines => Set<ManufacturingBomLine>();
    public DbSet<ProductionOrder> ProductionOrders => Set<ProductionOrder>();
    public DbSet<ProductionMaterialIssue> ProductionMaterialIssues => Set<ProductionMaterialIssue>();
    public DbSet<ProductionMaterialReservation> ProductionMaterialReservations => Set<ProductionMaterialReservation>();
    public DbSet<ProductionOperationEntry> ProductionOperationEntries => Set<ProductionOperationEntry>();
    public DbSet<ProductionOutput> ProductionOutputs => Set<ProductionOutput>();
    public DbSet<ProductionCostEntry> ProductionCostEntries => Set<ProductionCostEntry>();
    public DbSet<ProductionCostingSnapshot> ProductionCostingSnapshots => Set<ProductionCostingSnapshot>();
    public DbSet<ProductionCostingSnapshotLine> ProductionCostingSnapshotLines => Set<ProductionCostingSnapshotLine>();
    public DbSet<ProductionDemand> ProductionDemands => Set<ProductionDemand>();
    public DbSet<ProductionPlanningRun> ProductionPlanningRuns => Set<ProductionPlanningRun>();
    public DbSet<ProductionPlanningLine> ProductionPlanningLines => Set<ProductionPlanningLine>();
    public DbSet<ProductionMaterialRequirement> ProductionMaterialRequirements => Set<ProductionMaterialRequirement>();
    public DbSet<ProductionWorkCenter> ProductionWorkCenters => Set<ProductionWorkCenter>();
    public DbSet<ProductionRoutingOperation> ProductionRoutingOperations => Set<ProductionRoutingOperation>();
    public DbSet<ProductionCapacityLoad> ProductionCapacityLoads => Set<ProductionCapacityLoad>();
    public DbSet<ProductionPlanningCalendarDay> ProductionPlanningCalendarDays => Set<ProductionPlanningCalendarDay>();
    public DbSet<ManufacturingCorrectiveAction> ManufacturingCorrectiveActions => Set<ManufacturingCorrectiveAction>();
    public DbSet<CompanyCostingPolicy> CompanyCostingPolicies => Set<CompanyCostingPolicy>();
    public DbSet<ManufacturingCostRate> ManufacturingCostRates => Set<ManufacturingCostRate>();
    public DbSet<CrmTargetGroup> CrmTargetGroups => Set<CrmTargetGroup>();
    public DbSet<CrmOpportunity> CrmOpportunities => Set<CrmOpportunity>();
    public DbSet<CrmOpportunityStageEvent> CrmOpportunityStageEvents => Set<CrmOpportunityStageEvent>();
    public DbSet<UmiMomMarketIntelligence> UmiMomMarketIntelligenceRecords => Set<UmiMomMarketIntelligence>();
    public DbSet<UmiMomSalesHistory> UmiMomSalesHistoryRecords => Set<UmiMomSalesHistory>();
    public DbSet<UmiMomPriceObservation> UmiMomPriceObservations => Set<UmiMomPriceObservation>();
    public DbSet<UmiMomOpportunityAssessment> UmiMomOpportunityAssessments => Set<UmiMomOpportunityAssessment>();
    public DbSet<UmiMomOrderEvaluation> UmiMomOrderEvaluations => Set<UmiMomOrderEvaluation>();
    public DbSet<UmiMomCashFlowProjection> UmiMomCashFlowProjections => Set<UmiMomCashFlowProjection>();
    public DbSet<UmiMomDecisionApproval> UmiMomDecisionApprovals => Set<UmiMomDecisionApproval>();
    public DbSet<UmiMomInvestmentCase> UmiMomInvestmentCases => Set<UmiMomInvestmentCase>();
    public DbSet<UmiMomInvestmentScenario> UmiMomInvestmentScenarios => Set<UmiMomInvestmentScenario>();
    public DbSet<UmiMomInvestmentPeriod> UmiMomInvestmentPeriods => Set<UmiMomInvestmentPeriod>();
    public DbSet<CrmCampaign> CrmCampaigns => Set<CrmCampaign>();
public DbSet<CrmSyncItem> CrmSyncItems => Set<CrmSyncItem>();
public DbSet<CrmSyncRun> CrmSyncRuns => Set<CrmSyncRun>();
public DbSet<CrmExternalMapping> CrmExternalMappings => Set<CrmExternalMapping>();
    public DbSet<CorrespondenceRegistry> CorrespondenceRegistries => Set<CorrespondenceRegistry>();
    public DbSet<CorrespondenceLetter> CorrespondenceLetters => Set<CorrespondenceLetter>();
    public DbSet<CorrespondenceRoute> CorrespondenceRoutes => Set<CorrespondenceRoute>();
    public DbSet<CorrespondenceAttachment> CorrespondenceAttachments => Set<CorrespondenceAttachment>();
    public DbSet<UserEquipment> UserEquipment => Set<UserEquipment>();
    public DbSet<CompanyUserGroup> CompanyUserGroups => Set<CompanyUserGroup>();
    public DbSet<CompanyUserGroupMember> CompanyUserGroupMembers => Set<CompanyUserGroupMember>();
    public DbSet<PersonnelRecord> Personnel => Set<PersonnelRecord>();
    public DbSet<PersonalDirectoryContact> PersonalDirectoryContacts => Set<PersonalDirectoryContact>();
    public DbSet<PersonnelEmploymentOrder> PersonnelEmploymentOrders => Set<PersonnelEmploymentOrder>();
    public DbSet<PersonnelLeaveRequest> PersonnelLeaveRequests => Set<PersonnelLeaveRequest>();
    public DbSet<EmployeeSuggestion> EmployeeSuggestions => Set<EmployeeSuggestion>();
    public DbSet<SuggestionEvent> SuggestionEvents => Set<SuggestionEvent>();
    public DbSet<SuggestionContributor> SuggestionContributors => Set<SuggestionContributor>();
    public DbSet<SuggestionReviewVote> SuggestionReviewVotes => Set<SuggestionReviewVote>();
    public DbSet<CompanySuggestionPolicy> CompanySuggestionPolicies => Set<CompanySuggestionPolicy>();
    public DbSet<SuggestionAttachment> SuggestionAttachments => Set<SuggestionAttachment>();
    public DbSet<SuggestionEffectivenessReview> SuggestionEffectivenessReviews => Set<SuggestionEffectivenessReview>();
    public DbSet<PortalPayrollPeriod> PayrollPeriods => Set<PortalPayrollPeriod>();
    public DbSet<PortalPayrollSlip> PayrollSlips => Set<PortalPayrollSlip>();
    public DbSet<PortalPayrollSlipLine> PayrollSlipLines => Set<PortalPayrollSlipLine>();
    public DbSet<MaintenanceAsset> MaintenanceAssets => Set<MaintenanceAsset>();
    public DbSet<MaintenancePlan> MaintenancePlans => Set<MaintenancePlan>();
    public DbSet<MaintenanceWorkOrder> MaintenanceWorkOrders => Set<MaintenanceWorkOrder>();
    public DbSet<MaintenanceWorkOrderPart> MaintenanceWorkOrderParts => Set<MaintenanceWorkOrderPart>();
    public DbSet<MaintenanceWorkOrderLaborEntry> MaintenanceWorkOrderLaborEntries => Set<MaintenanceWorkOrderLaborEntry>();
    public DbSet<MaintenanceDowntimeEvent> MaintenanceDowntimeEvents => Set<MaintenanceDowntimeEvent>();
    public DbSet<MaintenanceKpiDefinition> MaintenanceKpiDefinitions => Set<MaintenanceKpiDefinition>();
    public DbSet<MaintenanceRootCauseAnalysis> MaintenanceRootCauseAnalyses => Set<MaintenanceRootCauseAnalysis>();
    public DbSet<MaintenanceCapaAction> MaintenanceCapaActions => Set<MaintenanceCapaAction>();
    public DbSet<MaintenanceReturnToService> MaintenanceReturnToServices => Set<MaintenanceReturnToService>();
    public DbSet<FinanceFiscalPeriod> FinanceFiscalPeriods => Set<FinanceFiscalPeriod>();
    public DbSet<FinanceAccount> FinanceAccounts => Set<FinanceAccount>();
    public DbSet<FinanceDetailAccount> FinanceDetailAccounts => Set<FinanceDetailAccount>();
    public DbSet<FinanceAccountDetailMapping> FinanceAccountDetailMappings => Set<FinanceAccountDetailMapping>();
    public DbSet<FinanceAccountAnalysisMapping> FinanceAccountAnalysisMappings => Set<FinanceAccountAnalysisMapping>();
    public DbSet<FinanceCostCenter> FinanceCostCenters => Set<FinanceCostCenter>();
    public DbSet<FinanceJournal> FinanceJournals => Set<FinanceJournal>();
    public DbSet<FinanceJournalLine> FinanceJournalLines => Set<FinanceJournalLine>();
    public DbSet<FinanceAuditEvent> FinanceAuditEvents => Set<FinanceAuditEvent>();
    public DbSet<FinanceBankAccount> FinanceBankAccounts => Set<FinanceBankAccount>();
    public DbSet<FinancePaymentDocument> FinancePaymentDocuments => Set<FinancePaymentDocument>();
    public DbSet<FinanceExchangeRate> FinanceExchangeRates => Set<FinanceExchangeRate>();
    public DbSet<FinanceBudget> FinanceBudgets => Set<FinanceBudget>();
    public DbSet<FinanceBudgetLine> FinanceBudgetLines => Set<FinanceBudgetLine>();
    public DbSet<FinanceTaxCode> FinanceTaxCodes => Set<FinanceTaxCode>();
    public DbSet<FinanceFixedAsset> FinanceFixedAssets => Set<FinanceFixedAsset>();
    public DbSet<FinanceAssetGroup> FinanceAssetGroups => Set<FinanceAssetGroup>();
    public DbSet<FinanceAssetSubGroup> FinanceAssetSubGroups => Set<FinanceAssetSubGroup>();
    public DbSet<FinanceAssetDepreciationTable> FinanceAssetDepreciationTables => Set<FinanceAssetDepreciationTable>();
    public DbSet<FinanceAssetLocation> FinanceAssetLocations => Set<FinanceAssetLocation>();
    public DbSet<FinanceAssetLocationCodeLength> FinanceAssetLocationCodeLengths => Set<FinanceAssetLocationCodeLength>();
    public DbSet<FinanceAssetPersonnel> FinanceAssetPersonnels => Set<FinanceAssetPersonnel>();
    public DbSet<FinanceFixedAssetPart> FinanceFixedAssetParts => Set<FinanceFixedAssetPart>();
    public DbSet<FinanceFixedAssetOperation> FinanceFixedAssetOperations => Set<FinanceFixedAssetOperation>();
    public DbSet<FinanceCashbox> FinanceCashboxes => Set<FinanceCashbox>();
    public DbSet<FinanceCashTransaction> FinanceCashTransactions => Set<FinanceCashTransaction>();
    public DbSet<FinanceCheckBook> FinanceCheckBooks => Set<FinanceCheckBook>();
    public DbSet<FinanceCheck> FinanceChecks => Set<FinanceCheck>();
    public DbSet<FinanceCheckStatusHistory> FinanceCheckStatusHistories => Set<FinanceCheckStatusHistory>();
    public DbSet<FinanceBankStatement> FinanceBankStatements => Set<FinanceBankStatement>();
    public DbSet<FinanceBankStatementLine> FinanceBankStatementLines => Set<FinanceBankStatementLine>();
    public DbSet<FinanceBankReconciliation> FinanceBankReconciliations => Set<FinanceBankReconciliation>();
    public DbSet<FinanceTadbirImportBatch> FinanceTadbirImportBatches => Set<FinanceTadbirImportBatch>();
    public DbSet<FinanceTadbirImportRow> FinanceTadbirImportRows => Set<FinanceTadbirImportRow>();
    public DbSet<FinanceTadbirAccountMapping> FinanceTadbirAccountMappings => Set<FinanceTadbirAccountMapping>();
    public DbSet<FinanceTadbirJournalImport> FinanceTadbirJournalImports => Set<FinanceTadbirJournalImport>();
    public DbSet<FinanceTadbirJournalLineImport> FinanceTadbirJournalLineImports => Set<FinanceTadbirJournalLineImport>();


    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        ConfigureFinanceTreasury(builder);
        ConfigureFinanceDetails(builder);
        builder.Entity<DailyQuoteEntry>(entity =>
        {
            entity.HasIndex(x => x.SourceId).IsUnique();
            entity.HasIndex(x => new { x.IsActive, x.Id });
            entity.Property(x => x.Text).IsRequired();
        });
        builder.Entity<ControlledDocument>(entity =>
        {
            entity.HasAlternateKey(x => new { x.CompanyId, x.Id });
            entity.HasIndex(x => new { x.CompanyId, x.DocumentCode, x.Version }).IsUnique();
            entity.HasIndex(x => new { x.CompanyId, x.IsCurrent, x.Status });
            entity.Property(x => x.Title).HasMaxLength(200);
        });
        builder.Entity<DocumentChangeRequest>(entity =>
        {
            entity.HasIndex(x => new { x.CompanyId, x.Status, x.RequestedAtUtc });
            entity.HasIndex(x => new { x.CompanyId, x.AssignedControllerUserId, x.Status });
            entity.HasOne<ControlledDocument>()
                .WithMany()
                .HasForeignKey(x => new { x.CompanyId, x.ControlledDocumentId })
                .HasPrincipalKey(x => new { x.CompanyId, x.Id })
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<WorkflowDefinition>(entity =>
        {
            entity.HasAlternateKey(x => new { x.CompanyId, x.Id });
            entity.HasIndex(x => new { x.CompanyId, x.WorkflowKey, x.Version }).IsUnique();
            entity.HasIndex(x => new { x.CompanyId, x.IsPublished, x.IsActive });
            entity.HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        });
        builder.Entity<WorkflowStage>(entity =>
        {
            entity.HasAlternateKey(x => new { x.CompanyId, x.Id });
            entity.HasAlternateKey(x => new { x.CompanyId, x.DefinitionId, x.Id });
            entity.HasIndex(x => new { x.CompanyId, x.DefinitionId, x.StageKey }).IsUnique();
            entity.HasIndex(x => new { x.CompanyId, x.DefinitionId, x.Sequence });
            entity.HasOne<WorkflowDefinition>().WithMany()
                .HasForeignKey(x => new { x.CompanyId, x.DefinitionId })
                .HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            entity.HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        });
        builder.Entity<WorkflowTransition>(entity =>
        {
            entity.HasAlternateKey(x => new { x.CompanyId, x.Id });
            entity.HasIndex(x => new { x.CompanyId, x.DefinitionId, x.FromStageId, x.ActionKey }).IsUnique();
            entity.HasOne<WorkflowDefinition>().WithMany()
                .HasForeignKey(x => new { x.CompanyId, x.DefinitionId })
                .HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<WorkflowStage>().WithMany()
                .HasForeignKey(x => new { x.CompanyId, x.DefinitionId, x.FromStageId })
                .HasPrincipalKey(x => new { x.CompanyId, x.DefinitionId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<WorkflowStage>().WithMany()
                .HasForeignKey(x => new { x.CompanyId, x.DefinitionId, x.ToStageId })
                .HasPrincipalKey(x => new { x.CompanyId, x.DefinitionId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            entity.HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        });
        builder.Entity<WorkflowInstance>(entity =>
        {
            entity.HasAlternateKey(x => new { x.CompanyId, x.Id });
            entity.HasIndex(x => new { x.CompanyId, x.ReferenceType, x.ReferenceId })
                .IsUnique().HasFilter("[Status] = N'InProgress'");
            entity.HasIndex(x => new { x.CompanyId, x.Status, x.DueAtUtc });
            entity.Property(x => x.ConcurrencyToken).HasMaxLength(32).IsRequired().IsConcurrencyToken();
            entity.HasOne<WorkflowDefinition>().WithMany()
                .HasForeignKey(x => new { x.CompanyId, x.DefinitionId })
                .HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<WorkflowStage>().WithMany()
                .HasForeignKey(x => new { x.CompanyId, x.DefinitionId, x.CurrentStageId })
                .HasPrincipalKey(x => new { x.CompanyId, x.DefinitionId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            entity.HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        });
        builder.Entity<WorkflowTask>(entity =>
        {
            entity.HasAlternateKey(x => new { x.CompanyId, x.Id });
            entity.HasIndex(x => new { x.CompanyId, x.AssignedToUserId, x.Status, x.DueAtUtc });
            entity.HasIndex(x => new { x.CompanyId, x.InstanceId, x.StageId, x.Status });
            entity.HasOne<WorkflowInstance>().WithMany()
                .HasForeignKey(x => new { x.CompanyId, x.InstanceId })
                .HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne<WorkflowStage>().WithMany()
                .HasForeignKey(x => new { x.CompanyId, x.StageId })
                .HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            entity.HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        });
        builder.Entity<WorkflowHistory>(entity =>
        {
            entity.HasIndex(x => new { x.CompanyId, x.InstanceId, x.OccurredAtUtc });
            entity.HasOne<WorkflowInstance>().WithMany()
                .HasForeignKey(x => new { x.CompanyId, x.InstanceId })
                .HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Cascade);
            entity.HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        });
        builder.Entity<PersonalDirectoryContact>(entity =>
        {
            entity.ToTable("PersonalDirectoryContacts");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.OwnerUserId).HasMaxLength(450).IsRequired();
            entity.Property(x => x.FullName).HasMaxLength(160).IsRequired();
            entity.Property(x => x.Organization).HasMaxLength(160);
            entity.Property(x => x.Department).HasMaxLength(120);
            entity.Property(x => x.Position).HasMaxLength(120);
            entity.Property(x => x.WorkPhone).HasMaxLength(40);
            entity.Property(x => x.MobilePhone).HasMaxLength(40);
            entity.Property(x => x.Email).HasMaxLength(254);
            entity.Property(x => x.Notes).HasMaxLength(2000);
            entity.HasIndex(x => new { x.CompanyId, x.OwnerUserId, x.FullName });
            entity.HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId && CurrentUserId != null && x.OwnerUserId == CurrentUserId);
        });

        builder.Entity<Company>().Property<DateTime>("SupportStartedAtUtc").HasColumnType("datetime2");
        builder.Entity<Company>().Property<DateTime>("SupportEndsAtUtc").HasColumnType("datetime2");

        builder.Entity<KnowledgeArticle>().HasIndex(x => new { x.CompanyId, x.IsPublished, x.Category });
        builder.Entity<KnowledgeArticle>().HasIndex(x => new { x.CompanyId, x.IsPinned, x.UpdatedAtUtc });
        builder.Entity<KnowledgeArticle>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);

        // Keep tenant query filters and the generated EF model snapshot synchronized across releases.

        // Keep the current EF model aligned with the already-shipped service-desk migrations.
        builder.Entity<ServiceRequest>().HasAlternateKey(x => new { x.CompanyId, x.Id });
        builder.Entity<ServiceRequestMessage>().Property(x => x.AuthorUserId).HasMaxLength(450).IsRequired();
        builder.Entity<ServiceRequestMessage>().Property(x => x.Body).HasMaxLength(4000).IsRequired();
        builder.Entity<ServiceRequestMessage>().HasIndex(x => new { x.CompanyId, x.ServiceRequestId, x.CreatedAtUtc });
        builder.Entity<ServiceRequestMessage>().HasOne<ServiceRequest>().WithMany()
            .HasForeignKey(x => new { x.CompanyId, x.ServiceRequestId })
            .HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Cascade);
        builder.Entity<ServiceRequestSlaPolicy>().Property(x => x.UpdatedByUserId).HasMaxLength(450).IsRequired();
        builder.Entity<ServiceRequestSlaPolicy>().HasIndex(x => new { x.CompanyId, x.Priority }).IsUnique();

        builder.Entity<CorrespondenceRegistry>().Property(x => x.Name).HasMaxLength(120).IsRequired();
        builder.Entity<CorrespondenceRegistry>().Property(x => x.Code).HasMaxLength(20).IsRequired();
        builder.Entity<CorrespondenceRegistry>().Property(x => x.CreatedByUserId).HasMaxLength(450).IsRequired();
        builder.Entity<CorrespondenceRegistry>().HasAlternateKey(x => new { x.CompanyId, x.Id });
        builder.Entity<CorrespondenceRegistry>().HasIndex(x => new { x.CompanyId, x.Code }).IsUnique();
        builder.Entity<CorrespondenceLetter>().Property(x => x.Direction).HasMaxLength(16).IsRequired();
        builder.Entity<CorrespondenceLetter>().Property(x => x.Status).HasMaxLength(20).IsRequired();
        builder.Entity<CorrespondenceLetter>().Property(x => x.Subject).HasMaxLength(300).IsRequired();
        builder.Entity<CorrespondenceLetter>().Property(x => x.SenderName).HasMaxLength(200);
        builder.Entity<CorrespondenceLetter>().Property(x => x.SenderOrganization).HasMaxLength(200);
        builder.Entity<CorrespondenceLetter>().Property(x => x.SenderReferenceNumber).HasMaxLength(80);
        builder.Entity<CorrespondenceLetter>().Property(x => x.RecipientName).HasMaxLength(200);
        builder.Entity<CorrespondenceLetter>().Property(x => x.RecipientOrganization).HasMaxLength(200);
        builder.Entity<CorrespondenceLetter>().Property(x => x.Classification).HasMaxLength(40);
        builder.Entity<CorrespondenceLetter>().Property(x => x.Keywords).HasMaxLength(500);
        builder.Entity<CorrespondenceLetter>().Property(x => x.Summary).HasMaxLength(4000);
        builder.Entity<CorrespondenceLetter>().Property(x => x.CreatedByUserId).HasMaxLength(450).IsRequired();
        builder.Entity<CorrespondenceLetter>().Property(x => x.RegisteredByUserId).HasMaxLength(450);
        builder.Entity<CorrespondenceLetter>().Property(x => x.SignerUserId).HasMaxLength(450);
        builder.Entity<CorrespondenceLetter>().Property(x => x.RegisterCode).HasMaxLength(60);
        builder.Entity<CorrespondenceLetter>().Property(x => x.AnnulmentReason).HasMaxLength(1000);
        builder.Entity<CorrespondenceLetter>().HasAlternateKey(x => new { x.CompanyId, x.Id });
        builder.Entity<CorrespondenceLetter>().HasIndex(x => new { x.CompanyId, x.RegistryId, x.Direction, x.RegisterYear, x.RegisterNumber }).IsUnique().HasFilter("[RegisterNumber] IS NOT NULL");
        builder.Entity<CorrespondenceLetter>().HasIndex(x => new { x.CompanyId, x.Direction, x.Status, x.CreatedAtUtc });
        builder.Entity<CorrespondenceLetter>().HasOne<CorrespondenceRegistry>().WithMany()
            .HasForeignKey(x => new { x.CompanyId, x.RegistryId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<CorrespondenceRoute>().Property(x => x.FromUserId).HasMaxLength(450).IsRequired();
        builder.Entity<CorrespondenceRoute>().Property(x => x.ToUserId).HasMaxLength(450).IsRequired();
        builder.Entity<CorrespondenceRoute>().Property(x => x.Note).HasMaxLength(2000);
        builder.Entity<CorrespondenceRoute>().Property(x => x.ActionNote).HasMaxLength(2000);
        builder.Entity<CorrespondenceRoute>().HasOne<CorrespondenceLetter>().WithMany()
            .HasForeignKey(x => new { x.CompanyId, x.LetterId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Cascade);
        builder.Entity<CorrespondenceRoute>().HasIndex(x => new { x.CompanyId, x.ToUserId, x.ActionedAtUtc, x.RoutedAtUtc });
        builder.Entity<CorrespondenceAttachment>().Property(x => x.StoredName).HasMaxLength(260).IsRequired();
        builder.Entity<CorrespondenceAttachment>().Property(x => x.OriginalName).HasMaxLength(260).IsRequired();
        builder.Entity<CorrespondenceAttachment>().Property(x => x.ContentType).HasMaxLength(160).IsRequired();
        builder.Entity<CorrespondenceAttachment>().Property(x => x.UploadedByUserId).HasMaxLength(450).IsRequired();
        builder.Entity<CorrespondenceAttachment>().HasOne<CorrespondenceLetter>().WithMany()
            .HasForeignKey(x => new { x.CompanyId, x.LetterId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Cascade);

        builder.Entity<MaintenanceAsset>().Property(x => x.AssetCode).HasMaxLength(40).IsRequired();
        builder.Entity<MaintenanceAsset>().Property(x => x.Name).HasMaxLength(160).IsRequired();
        builder.Entity<MaintenanceAsset>().HasAlternateKey(x => new { x.CompanyId, x.Id });
        builder.Entity<MaintenanceAsset>().HasOne<MaintenanceAsset>().WithMany().HasForeignKey(x => new { x.CompanyId, x.ParentAssetId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<MaintenanceAsset>().HasIndex(x => new { x.CompanyId, x.AssetCode }).IsUnique();
        builder.Entity<MaintenanceAsset>().HasIndex(x => new { x.CompanyId, x.Criticality, x.IsActive });
        builder.Entity<MaintenanceAsset>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<MaintenancePlan>().Property(x => x.Title).HasMaxLength(160).IsRequired();
        builder.Entity<MaintenancePlan>().Property(x => x.Checklist).HasMaxLength(3000).IsRequired();
        builder.Entity<MaintenancePlan>().HasAlternateKey(x => new { x.CompanyId, x.Id });
        builder.Entity<MaintenancePlan>().HasIndex(x => new { x.CompanyId, x.IsActive, x.NextDueAtUtc });
        builder.Entity<MaintenancePlan>().HasOne<MaintenanceAsset>().WithMany().HasForeignKey(x => new { x.CompanyId, x.AssetId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<MaintenancePlan>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<MaintenanceWorkOrder>().Property(x => x.WorkOrderNumber).HasMaxLength(48).IsRequired();
        builder.Entity<MaintenanceWorkOrder>().Property(x => x.ResponsibleUserId).HasMaxLength(450).IsRequired();
        builder.Entity<MaintenanceWorkOrder>().Property(x => x.FailureMode).HasMaxLength(160);
        builder.Entity<MaintenanceWorkOrder>().Property(x => x.FailureMechanism).HasMaxLength(160);
        builder.Entity<MaintenanceWorkOrder>().Property(x => x.RootCauseCategory).HasMaxLength(120);
        builder.Entity<MaintenanceWorkOrder>().Property(x => x.RootCauseAnalysis).HasMaxLength(3000);
        builder.Entity<MaintenanceWorkOrder>().Property(x => x.ImmediateAction).HasMaxLength(2000);
        builder.Entity<MaintenanceWorkOrder>().Property(x => x.CorrectiveAction).HasMaxLength(2000);
        builder.Entity<MaintenanceWorkOrder>().Property(x => x.PreventiveAction).HasMaxLength(2000);
        builder.Entity<MaintenanceWorkOrder>().HasIndex(x => new { x.CompanyId, x.WorkOrderNumber }).IsUnique();
        builder.Entity<MaintenanceWorkOrder>().HasIndex(x => new { x.CompanyId, x.AssetId, x.Status, x.ScheduledAtUtc });
        builder.Entity<MaintenanceWorkOrder>().HasOne<MaintenanceAsset>().WithMany().HasForeignKey(x => new { x.CompanyId, x.AssetId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<MaintenanceWorkOrder>().HasOne<MaintenancePlan>().WithMany().HasForeignKey(x => new { x.CompanyId, x.PlanId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<MaintenanceWorkOrder>().HasIndex(x => new { x.CompanyId, x.ProductionOrderId, x.Status });
        builder.Entity<MaintenanceWorkOrder>().HasOne<ProductionOrder>().WithMany().HasForeignKey(x => new { x.CompanyId, x.ProductionOrderId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<MaintenanceWorkOrder>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<MaintenanceKpiDefinition>().Property(x => x.Code).HasMaxLength(40).IsRequired();
        builder.Entity<MaintenanceKpiDefinition>().Property(x => x.Name).HasMaxLength(160).IsRequired();
        builder.Entity<MaintenanceKpiDefinition>().Property(x => x.Formula).HasMaxLength(2000).IsRequired();
        builder.Entity<MaintenanceKpiDefinition>().Property(x => x.Unit).HasMaxLength(80).IsRequired();
        builder.Entity<MaintenanceKpiDefinition>().Property(x => x.CalculationBoundary).HasMaxLength(1000).IsRequired();
        builder.Entity<MaintenanceKpiDefinition>().Property(x => x.DataSource).HasMaxLength(300).IsRequired();
        builder.Entity<MaintenanceKpiDefinition>().Property(x => x.Frequency).HasMaxLength(60).IsRequired();
        builder.Entity<MaintenanceKpiDefinition>().Property(x => x.OwnerUserId).HasMaxLength(450).IsRequired();
        builder.Entity<MaintenanceKpiDefinition>().Property(x => x.CreatedByUserId).HasMaxLength(450).IsRequired();
        builder.Entity<MaintenanceKpiDefinition>().Property(x => x.ApprovedByUserId).HasMaxLength(450);
        builder.Entity<MaintenanceKpiDefinition>().HasAlternateKey(x => new { x.CompanyId, x.Id });
        builder.Entity<MaintenanceKpiDefinition>().HasIndex(x => new { x.CompanyId, x.Code }).IsUnique();
        builder.Entity<MaintenanceKpiDefinition>().HasIndex(x => new { x.CompanyId, x.IsActive, x.IsApproved });
        builder.Entity<MaintenanceKpiDefinition>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<MaintenanceRootCauseAnalysis>().HasAlternateKey(x => new { x.CompanyId, x.Id });
        builder.Entity<MaintenanceRootCauseAnalysis>().HasIndex(x => new { x.CompanyId, x.AnalysisNumber }).IsUnique();
        builder.Entity<MaintenanceRootCauseAnalysis>().HasOne<MaintenanceWorkOrder>().WithMany()
            .HasForeignKey(x => new { x.CompanyId, x.WorkOrderId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<MaintenanceRootCauseAnalysis>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);

        builder.Entity<MaintenanceCapaAction>().HasAlternateKey(x => new { x.CompanyId, x.Id });
        builder.Entity<MaintenanceCapaAction>().HasIndex(x => new { x.CompanyId, x.ActionNumber }).IsUnique();
        builder.Entity<MaintenanceCapaAction>().HasIndex(x => new { x.CompanyId, x.Status, x.DueAtUtc });
        builder.Entity<MaintenanceCapaAction>().HasOne<MaintenanceWorkOrder>().WithMany()
            .HasForeignKey(x => new { x.CompanyId, x.WorkOrderId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<MaintenanceCapaAction>().HasOne<MaintenanceRootCauseAnalysis>().WithMany()
            .HasForeignKey(x => new { x.CompanyId, x.RcaId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<MaintenanceCapaAction>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<MaintenanceReturnToService>().HasAlternateKey(x => new { x.CompanyId, x.Id });
        builder.Entity<MaintenanceReturnToService>().HasIndex(x => new { x.CompanyId, x.ReleaseNumber }).IsUnique();
        builder.Entity<MaintenanceReturnToService>().HasIndex(x => new { x.CompanyId, x.Status, x.CreatedAtUtc });
        builder.Entity<MaintenanceReturnToService>().HasOne<MaintenanceWorkOrder>().WithMany()
            .HasForeignKey(x => new { x.CompanyId, x.WorkOrderId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<MaintenanceReturnToService>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<MaintenanceWorkOrderPart>().Property(x => x.CurrencyCode).HasMaxLength(3).IsRequired();
        builder.Entity<MaintenanceWorkOrderPart>().Property(x => x.IssuedByUserId).HasMaxLength(450).IsRequired();
        builder.Entity<MaintenanceWorkOrderPart>().HasIndex(x => new { x.CompanyId, x.WorkOrderId, x.IssuedAtUtc });
        builder.Entity<MaintenanceWorkOrderPart>().HasIndex(x => new { x.CompanyId, x.InventoryMovementId }).IsUnique();
        builder.Entity<MaintenanceWorkOrderPart>().HasOne<MaintenanceWorkOrder>().WithMany()
            .HasForeignKey(x => new { x.CompanyId, x.WorkOrderId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<MaintenanceWorkOrderPart>().HasOne<InventoryItem>().WithMany()
            .HasForeignKey(x => new { x.CompanyId, x.InventoryItemId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<MaintenanceWorkOrderPart>().HasOne<InventoryLot>().WithMany()
            .HasForeignKey(x => new { x.CompanyId, x.InventoryItemId, x.InventoryLotId }).HasPrincipalKey(x => new { x.CompanyId, x.InventoryItemId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<MaintenanceWorkOrderPart>().HasOne<WarehouseLocation>().WithMany()
            .HasForeignKey(x => new { x.CompanyId, x.WarehouseLocationId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<MaintenanceWorkOrderPart>().HasOne<InventoryMovement>().WithMany()
            .HasForeignKey(x => new { x.CompanyId, x.InventoryMovementId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<MaintenanceWorkOrderPart>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<MaintenanceWorkOrderLaborEntry>().HasAlternateKey(x => new { x.CompanyId, x.Id });
        builder.Entity<MaintenanceWorkOrderLaborEntry>().HasIndex(x => new { x.CompanyId, x.WorkOrderId, x.StartedAtUtc });
        builder.Entity<MaintenanceWorkOrderLaborEntry>().HasOne<MaintenanceWorkOrder>().WithMany()
            .HasForeignKey(x => new { x.CompanyId, x.WorkOrderId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<MaintenanceWorkOrderLaborEntry>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<MaintenanceDowntimeEvent>().HasAlternateKey(x => new { x.CompanyId, x.Id });
        builder.Entity<MaintenanceDowntimeEvent>().HasIndex(x => new { x.CompanyId, x.WorkOrderId, x.StartedAtUtc });
        builder.Entity<MaintenanceDowntimeEvent>().HasOne<MaintenanceWorkOrder>().WithMany()
            .HasForeignKey(x => new { x.CompanyId, x.WorkOrderId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<MaintenanceDowntimeEvent>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);

        builder.Entity<UserEquipment>().Property(x => x.AssetTag).HasMaxLength(40).IsRequired();
        builder.Entity<UserEquipment>().Property(x => x.Title).HasMaxLength(160).IsRequired();
        builder.Entity<UserEquipment>().Property(x => x.Category).HasMaxLength(80).IsRequired();
        builder.Entity<UserEquipment>().Property(x => x.Manufacturer).HasMaxLength(100);
        builder.Entity<UserEquipment>().Property(x => x.Model).HasMaxLength(100);
        builder.Entity<UserEquipment>().Property(x => x.SerialNumber).HasMaxLength(120);
        builder.Entity<UserEquipment>().Property(x => x.Location).HasMaxLength(160);
        builder.Entity<UserEquipment>().Property(x => x.Condition).HasMaxLength(40).IsRequired();
        builder.Entity<UserEquipment>().Property(x => x.Status).HasMaxLength(40).IsRequired();
        builder.Entity<UserEquipment>().Property(x => x.AssignedUserId).HasMaxLength(450);
        builder.Entity<UserEquipment>().Property(x => x.CreatedByUserId).HasMaxLength(450).IsRequired();
        builder.Entity<UserEquipment>().Property(x => x.Notes).HasMaxLength(2000);
        builder.Entity<UserEquipment>().Property(x => x.PurchasePrice).HasPrecision(18, 2);
        builder.Entity<UserEquipment>().HasIndex(x => new { x.CompanyId, x.AssetTag }).IsUnique();
        builder.Entity<UserEquipment>().HasIndex(x => new { x.CompanyId, x.AssignedUserId, x.Status });
        builder.Entity<UserEquipment>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<CompanyUserGroup>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<CompanyUserGroupMember>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);

        builder.Entity<MoadianProductMapping>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.ProductCode).HasMaxLength(64).IsRequired();
            entity.Property(x => x.StandardProductServiceId).HasMaxLength(13).IsRequired();
            entity.Property(x => x.MeasurementUnitCode).HasMaxLength(8).IsRequired();
            entity.Property(x => x.VatRatePercent).HasPrecision(9, 4);
            entity.Property(x => x.CreatedByUserId).HasMaxLength(450).IsRequired();
            entity.Property(x => x.UpdatedByUserId).HasMaxLength(450).IsRequired();
            entity.HasIndex(x => new { x.CompanyId, x.ProductCode }).IsUnique();
            entity.HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        });

        builder.Entity<MoadianInvoiceSubmission>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.TaxId).HasMaxLength(64).IsRequired();
            entity.Property(x => x.Status).HasMaxLength(24).IsRequired();
            entity.Property(x => x.ExternalUid).HasMaxLength(100);
            entity.Property(x => x.ReferenceNumber).HasMaxLength(100);
            entity.Property(x => x.ExternalStatus).HasMaxLength(64);
            entity.Property(x => x.Article6Status).HasMaxLength(64);
            entity.Property(x => x.LastErrorCode).HasMaxLength(100);
            entity.Property(x => x.LastErrorMessage).HasMaxLength(2000);
            entity.Property(x => x.CreatedByUserId).HasMaxLength(450).IsRequired();
            entity.HasAlternateKey(x => new { x.CompanyId, x.Id });
            entity.HasIndex(x => new { x.CompanyId, x.SalesOrderId }).IsUnique();
            entity.HasIndex(x => new { x.CompanyId, x.TaxId }).IsUnique();
            entity.HasIndex(x => new { x.CompanyId, x.Status, x.UpdatedAtUtc });
            entity.HasOne(x => x.SalesOrder).WithMany()
                .HasForeignKey(x => new { x.CompanyId, x.SalesOrderId })
                .HasPrincipalKey(x => new { x.CompanyId, x.Id })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        });

        builder.Entity<MoadianInvoiceEvent>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.EventType).HasMaxLength(40).IsRequired();
            entity.Property(x => x.PreviousStatus).HasMaxLength(24);
            entity.Property(x => x.NewStatus).HasMaxLength(24).IsRequired();
            entity.Property(x => x.ExternalUid).HasMaxLength(100);
            entity.Property(x => x.ReferenceNumber).HasMaxLength(100);
            entity.Property(x => x.ErrorCode).HasMaxLength(100);
            entity.Property(x => x.Message).HasMaxLength(2000);
            entity.Property(x => x.CreatedByUserId).HasMaxLength(450).IsRequired();
            entity.HasOne(x => x.Submission).WithMany(x => x.Events)
                .HasForeignKey(x => new { x.CompanyId, x.SubmissionId })
                .HasPrincipalKey(x => new { x.CompanyId, x.Id })
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasIndex(x => new { x.CompanyId, x.SubmissionId, x.OccurredAtUtc });
            entity.HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        });
        builder.Entity<Company>().HasIndex(x => x.Code).IsUnique();
        builder.Entity<ForeignExportOrder>().Property(x => x.ExportContractNumber).HasMaxLength(60).IsRequired();
        builder.Entity<ForeignExportOrder>().Property(x => x.BuyerReference).HasMaxLength(80).IsRequired();
        builder.Entity<ForeignExportOrder>().Property(x => x.DestinationCountry).HasMaxLength(100).IsRequired();
        builder.Entity<ForeignExportOrder>().Property(x => x.DestinationPort).HasMaxLength(120).IsRequired();
        builder.Entity<ForeignExportOrder>().Property(x => x.IncotermsCode).HasMaxLength(3).IsRequired();
        builder.Entity<ForeignExportOrder>().Property(x => x.PaymentInstrument).HasMaxLength(40).IsRequired();
        builder.Entity<ForeignExportOrder>().Property(x => x.CustomsBroker).HasMaxLength(160).IsRequired();
        builder.Entity<ForeignExportOrder>().Property(x => x.ExportLicenseNumber).HasMaxLength(80).IsRequired();
        builder.Entity<ForeignExportOrder>().Property(x => x.Notes).HasMaxLength(2000).IsRequired();
        builder.Entity<ForeignExportOrder>().Property(x => x.CreatedByUserId).HasMaxLength(450).IsRequired();
        builder.Entity<ForeignExportOrder>().Property(x => x.RowVersion).IsRowVersion();
        builder.Entity<ForeignExportOrder>().HasAlternateKey(x => new { x.CompanyId, x.Id });
        builder.Entity<ForeignExportOrder>().HasAlternateKey(x => new { x.CompanyId, x.SalesOrderId, x.Id });
        builder.Entity<ForeignExportOrder>().HasIndex(x => new { x.CompanyId, x.ExportContractNumber }).IsUnique();
        builder.Entity<ForeignExportOrder>().HasIndex(x => new { x.CompanyId, x.SalesOrderId });
        builder.Entity<ForeignExportOrder>().HasIndex(x => new { x.CompanyId, x.Status, x.PlannedShipmentDateUtc });
        builder.Entity<ForeignExportOrder>().HasCheckConstraint("CK_ForeignExportOrders_Status", "[Status] BETWEEN 0 AND 6");
        builder.Entity<ForeignExportOrder>().HasOne(x => x.SalesOrder).WithMany()
            .HasForeignKey(x => new { x.CompanyId, x.SalesOrderId })
            .HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<ForeignExportOrder>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);

        builder.Entity<ForeignExportCost>().Property(x => x.Description).HasMaxLength(240).IsRequired();
        builder.Entity<ForeignExportCost>().Property(x => x.VendorName).HasMaxLength(160).IsRequired();
        builder.Entity<ForeignExportCost>().Property(x => x.InvoiceReference).HasMaxLength(80).IsRequired();
        builder.Entity<ForeignExportCost>().Property(x => x.CurrencyCode).HasMaxLength(3).IsRequired();
        builder.Entity<ForeignExportCost>().Property(x => x.Amount).HasPrecision(19, 4);
        builder.Entity<ForeignExportCost>().Property(x => x.RateToBaseSnapshot).HasPrecision(19, 8);
        builder.Entity<ForeignExportCost>().Property(x => x.BaseAmountSnapshot).HasPrecision(19, 4);
        builder.Entity<ForeignExportCost>().Property(x => x.CreatedByUserId).HasMaxLength(450).IsRequired();
        builder.Entity<ForeignExportCost>().Property(x => x.ApprovedByUserId).HasMaxLength(450);
        builder.Entity<ForeignExportCost>().Property(x => x.VoidedByUserId).HasMaxLength(450);
        builder.Entity<ForeignExportCost>().Property(x => x.VoidReason).HasMaxLength(1000).IsRequired();
        builder.Entity<ForeignExportCost>().Property(x => x.Status).HasDefaultValue(ForeignExportCostStatus.Draft);
        builder.Entity<ForeignExportCost>().Property(x => x.RowVersion).IsRowVersion();
        builder.Entity<ForeignExportCost>().HasAlternateKey(x => new { x.CompanyId, x.Id });
        builder.Entity<ForeignExportCost>().HasIndex(x => new { x.CompanyId, x.ForeignExportOrderId, x.Status, x.ExpenseDate });
        builder.Entity<ForeignExportCost>().HasIndex(x => new { x.CompanyId, x.ShipmentId, x.ExpenseDate });
        builder.Entity<ForeignExportCost>().ToTable(table =>
        {
            table.HasCheckConstraint("CK_ForeignExportCosts_Amounts", "[Amount] > 0 AND [RateToBaseSnapshot] > 0 AND [BaseAmountSnapshot] > 0");
            table.HasCheckConstraint("CK_ForeignExportCosts_Category", "[Category] BETWEEN 0 AND 7");
            table.HasCheckConstraint("CK_ForeignExportCosts_Status", "[Status] BETWEEN 0 AND 2");
        });
        builder.Entity<ForeignExportCost>().HasOne(x => x.ExportOrder).WithMany()
            .HasForeignKey(x => new { x.CompanyId, x.ForeignExportOrderId })
            .HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<ForeignExportCost>().HasOne(x => x.Shipment).WithMany()
            .HasForeignKey(x => new { x.CompanyId, x.ShipmentId })
            .HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<ForeignExportCost>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<ForeignExportExchangeCommitment>().Property(x => x.CommitmentNumber).HasMaxLength(60).IsRequired();
        builder.Entity<ForeignExportExchangeCommitment>().Property(x => x.CurrencyCode).HasMaxLength(3).IsRequired();
        builder.Entity<ForeignExportExchangeCommitment>().Property(x => x.RequiredAmount).HasPrecision(19, 4);
        builder.Entity<ForeignExportExchangeCommitment>().Property(x => x.ObligationBasis).HasMaxLength(80).IsRequired();
        builder.Entity<ForeignExportExchangeCommitment>().Property(x => x.Notes).HasMaxLength(2000).IsRequired();
        builder.Entity<ForeignExportExchangeCommitment>().Property(x => x.CreatedByUserId).HasMaxLength(450).IsRequired();
        builder.Entity<ForeignExportExchangeCommitment>().Property(x => x.RowVersion).IsRowVersion();
        builder.Entity<ForeignExportExchangeCommitment>().HasAlternateKey(x => new { x.CompanyId, x.Id });
        builder.Entity<ForeignExportExchangeCommitment>().HasIndex(x => new { x.CompanyId, x.CommitmentNumber }).IsUnique();
        builder.Entity<ForeignExportExchangeCommitment>().HasIndex(x => new { x.CompanyId, x.ForeignExportOrderId, x.Status });
        builder.Entity<ForeignExportExchangeCommitment>().HasCheckConstraint("CK_ForeignExportExchangeCommitments_Amount", "[RequiredAmount] > 0");
        builder.Entity<ForeignExportExchangeCommitment>().HasCheckConstraint("CK_ForeignExportExchangeCommitments_Currency", "LEN([CurrencyCode]) = 3");
        builder.Entity<ForeignExportExchangeCommitment>().HasCheckConstraint("CK_ForeignExportExchangeCommitments_Percent", "[ObligationPercent] IS NULL OR ([ObligationPercent] > 0 AND [ObligationPercent] <= 100)");
        builder.Entity<ForeignExportExchangeCommitment>().HasCheckConstraint("CK_ForeignExportExchangeCommitments_Status", "[Status] BETWEEN 0 AND 3");
        builder.Entity<ForeignExportExchangeCommitment>().HasOne(x => x.ExportOrder).WithMany()
            .HasForeignKey(x => new { x.CompanyId, x.ForeignExportOrderId })
            .HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<ForeignExportExchangeCommitment>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);

        builder.Entity<ForeignExportExchangeAllocation>().Property(x => x.AllocatedAmount).HasPrecision(19, 4);
        builder.Entity<ForeignExportExchangeAllocation>().Property(x => x.BankFeeAmount).HasPrecision(19, 4);
        builder.Entity<ForeignExportExchangeAllocation>().Property(x => x.RateToBaseSnapshot).HasPrecision(19, 8);
        builder.Entity<ForeignExportExchangeAllocation>().Property(x => x.BaseAmountSnapshot).HasPrecision(19, 4);
        builder.Entity<ForeignExportExchangeAllocation>().Property(x => x.Notes).HasMaxLength(500).IsRequired();
        builder.Entity<ForeignExportExchangeAllocation>().Property(x => x.CreatedByUserId).HasMaxLength(450).IsRequired();
        builder.Entity<ForeignExportExchangeAllocation>().HasAlternateKey(x => new { x.CompanyId, x.Id });
        builder.Entity<ForeignExportExchangeAllocation>().HasIndex(x => new { x.CompanyId, x.CommitmentId, x.ReceiptDocumentId });
        builder.Entity<ForeignExportExchangeAllocation>().HasIndex(x => new { x.CompanyId, x.ReceiptDocumentId });
        builder.Entity<ForeignExportExchangeAllocation>().HasCheckConstraint("CK_ForeignExportExchangeAllocations_Amounts", "[AllocatedAmount] > 0 AND [BankFeeAmount] >= 0 AND [BankFeeAmount] <= [AllocatedAmount] AND [RateToBaseSnapshot] > 0 AND [BaseAmountSnapshot] > 0");
        builder.Entity<ForeignExportExchangeAllocation>().HasOne(x => x.Commitment).WithMany()
            .HasForeignKey(x => new { x.CompanyId, x.CommitmentId })
            .HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<ForeignExportExchangeAllocation>().HasOne(x => x.ReceiptDocument).WithMany()
            .HasForeignKey(x => new { x.CompanyId, ReceiptDocumentId = x.ReceiptDocumentId })
            .HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<ForeignExportExchangeAllocation>().HasOne(x => x.ExchangeRate).WithMany()
            .HasForeignKey(x => new { x.CompanyId, ExchangeRateId = x.ExchangeRateId })
            .HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<ForeignExportExchangeAllocation>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);

        builder.Entity<ForeignExportExchangeAllocationReversal>().Property(x => x.ReversedAmount).HasPrecision(19, 4);
        builder.Entity<ForeignExportExchangeAllocationReversal>().Property(x => x.Reason).HasMaxLength(1000).IsRequired();
        builder.Entity<ForeignExportExchangeAllocationReversal>().Property(x => x.CreatedByUserId).HasMaxLength(450).IsRequired();
        builder.Entity<ForeignExportExchangeAllocationReversal>().HasAlternateKey(x => new { x.CompanyId, x.Id });
        builder.Entity<ForeignExportExchangeAllocationReversal>().HasIndex(x => new { x.CompanyId, x.AllocationId, x.ReversedAtUtc });
        builder.Entity<ForeignExportExchangeAllocationReversal>().HasCheckConstraint("CK_ForeignExportExchangeAllocationReversals_Amount", "[ReversedAmount] > 0");
        builder.Entity<ForeignExportExchangeAllocationReversal>().HasOne(x => x.Allocation).WithMany()
            .HasForeignKey(x => new { x.CompanyId, x.AllocationId })
            .HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<ForeignExportExchangeAllocationReversal>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<ForeignCustomsDeclaration>().Property(x => x.DeclarationNumber).HasMaxLength(50).IsRequired();
        builder.Entity<ForeignCustomsDeclaration>().Property(x => x.CustomsSerialNumber).HasMaxLength(50);
        builder.Entity<ForeignCustomsDeclaration>().Property(x => x.HsCode).HasMaxLength(12).IsRequired();
        builder.Entity<ForeignCustomsDeclaration>().Property(x => x.GoodsDescription).HasMaxLength(500).IsRequired();
        builder.Entity<ForeignCustomsDeclaration>().Property(x => x.CustomsOffice).HasMaxLength(120).IsRequired();
        builder.Entity<ForeignCustomsDeclaration>().Property(x => x.CountryOfOrigin).HasMaxLength(100).IsRequired();
        builder.Entity<ForeignCustomsDeclaration>().Property(x => x.DeclaredValue).HasPrecision(18, 2);
        builder.Entity<ForeignCustomsDeclaration>().Property(x => x.DeclaredValueCurrencyCode).HasMaxLength(3).IsRequired();
        builder.Entity<ForeignCustomsDeclaration>().Property(x => x.NetWeightKg).HasPrecision(18, 3);
        builder.Entity<ForeignCustomsDeclaration>().Property(x => x.GrossWeightKg).HasPrecision(18, 3);
        builder.Entity<ForeignCustomsDeclaration>().Property(x => x.PermitReferences).HasMaxLength(2000).IsRequired();
        builder.Entity<ForeignCustomsDeclaration>().Property(x => x.Notes).HasMaxLength(2000).IsRequired();
        builder.Entity<ForeignCustomsDeclaration>().Property(x => x.CreatedByUserId).HasMaxLength(450).IsRequired();
        builder.Entity<ForeignCustomsDeclaration>().Property(x => x.Status).HasDefaultValue(ForeignCustomsDeclarationStatus.Draft);
        builder.Entity<ForeignCustomsDeclaration>().Property(x => x.RowVersion).IsRowVersion();
        builder.Entity<ForeignCustomsDeclaration>().HasAlternateKey(x => new { x.CompanyId, x.Id });
        builder.Entity<ForeignCustomsDeclaration>().HasAlternateKey(x => new { x.CompanyId, x.ForeignExportOrderId, x.Id });
        builder.Entity<ForeignCustomsDeclaration>().HasIndex(x => new { x.CompanyId, x.DeclarationNumber }).IsUnique();
        builder.Entity<ForeignCustomsDeclaration>().HasIndex(x => new { x.CompanyId, x.CustomsSerialNumber }).IsUnique().HasFilter("[CustomsSerialNumber] IS NOT NULL");
        builder.Entity<ForeignCustomsDeclaration>().HasIndex(x => new { x.CompanyId, x.ForeignExportOrderId, x.Status });
        builder.Entity<ForeignCustomsDeclaration>().HasCheckConstraint("CK_ForeignCustomsDeclarations_DeclaredValue", "[DeclaredValue] >= 0");
        builder.Entity<ForeignCustomsDeclaration>().HasCheckConstraint("CK_ForeignCustomsDeclarations_Weights", "[NetWeightKg] >= 0 AND [GrossWeightKg] >= [NetWeightKg]");
        builder.Entity<ForeignCustomsDeclaration>().HasCheckConstraint("CK_ForeignCustomsDeclarations_PackageCount", "[PackageCount] > 0");
        builder.Entity<ForeignCustomsDeclaration>().HasCheckConstraint("CK_ForeignCustomsDeclarations_Status", "[Status] BETWEEN 0 AND 5");
        builder.Entity<ForeignCustomsDeclaration>().HasOne(x => x.ExportOrder).WithMany()
            .HasForeignKey(x => new { x.CompanyId, x.ForeignExportOrderId })
            .HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<ForeignCustomsDeclaration>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<ForeignCustomsDeclarationLine>(entity =>
        {
            entity.HasAlternateKey(x => new { x.CompanyId, x.Id });
            entity.HasIndex(x => new { x.CompanyId, x.ForeignCustomsDeclarationId, x.LineNumber }).IsUnique();
            entity.Property(x => x.HsCode).HasMaxLength(12).IsRequired();
            entity.Property(x => x.GoodsDescription).HasMaxLength(500).IsRequired();
            entity.Property(x => x.CountryOfOrigin).HasMaxLength(100).IsRequired();
            entity.Property(x => x.Unit).HasMaxLength(30).IsRequired();
            entity.Property(x => x.PackageCount).HasDefaultValue(1).IsRequired();
            entity.Property(x => x.CurrencyCode).HasMaxLength(3).IsRequired();
            entity.Property(x => x.Notes).HasMaxLength(1000).IsRequired();
            entity.HasCheckConstraint("CK_ForeignCustomsDeclarationLines_Quantity", "[Quantity] > 0");
            entity.HasCheckConstraint("CK_ForeignCustomsDeclarationLines_Packages", "[PackageCount] > 0");
            entity.HasCheckConstraint("CK_ForeignCustomsDeclarationLines_Weights", "[NetWeightKg] >= 0 AND [GrossWeightKg] >= [NetWeightKg]");
            entity.HasCheckConstraint("CK_ForeignCustomsDeclarationLines_Value", "[DeclaredValue] >= 0");
            entity.HasOne(x => x.Declaration).WithMany().HasForeignKey(x => new { x.CompanyId, x.ForeignCustomsDeclarationId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            entity.HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        });
        builder.Entity<ForeignTradeDocument>(entity =>
        {
            entity.HasIndex(x => new { x.CompanyId, x.RelatedEntityType, x.RelatedEntityId, x.UploadedAtUtc });
            entity.HasIndex(x => new { x.CompanyId, x.Sha256 });
            entity.Property(x => x.RelatedEntityType).HasMaxLength(24).IsRequired();
            entity.Property(x => x.DocumentCategory).HasMaxLength(40).IsRequired();
            entity.Property(x => x.Title).HasMaxLength(200).IsRequired();
            entity.Property(x => x.OriginalFileName).HasMaxLength(260).IsRequired();
            entity.Property(x => x.FileExtension).HasMaxLength(12).IsRequired();
            entity.Property(x => x.ContentType).HasMaxLength(120).IsRequired();
            entity.Property(x => x.StoredFileName).HasMaxLength(180).IsRequired();
            entity.Property(x => x.Sha256).HasMaxLength(64).IsRequired();
            entity.Property(x => x.Notes).HasMaxLength(1000).IsRequired();
            entity.Property(x => x.UploadedByUserId).HasMaxLength(450).IsRequired();
            entity.HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        });
        builder.Entity<ForeignCustomsStatusEvent>().Property(x => x.Note).HasMaxLength(1000).IsRequired();
        builder.Entity<ForeignCustomsStatusEvent>().Property(x => x.ChangedByUserId).HasMaxLength(450).IsRequired();
        builder.Entity<ForeignCustomsStatusEvent>().HasIndex(x => new { x.CompanyId, x.ForeignCustomsDeclarationId, x.ChangedAtUtc });
        builder.Entity<ForeignCustomsStatusEvent>().HasCheckConstraint("CK_ForeignCustomsStatusEvents_FromStatus", "[FromStatus] BETWEEN 0 AND 5");
        builder.Entity<ForeignCustomsStatusEvent>().HasCheckConstraint("CK_ForeignCustomsStatusEvents_ToStatus", "[ToStatus] BETWEEN 0 AND 5");
        builder.Entity<ForeignCustomsStatusEvent>().HasOne(x => x.Declaration).WithMany()
            .HasForeignKey(x => new { x.CompanyId, x.ForeignCustomsDeclarationId })
            .HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<ForeignCustomsStatusEvent>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<ForeignExportShipment>().Property(x => x.ShipmentNumber).HasMaxLength(50).IsRequired();
        builder.Entity<ForeignExportShipment>().Property(x => x.CarrierName).HasMaxLength(160).IsRequired();
        builder.Entity<ForeignExportShipment>().Property(x => x.CarrierBookingReference).HasMaxLength(80).IsRequired();
        builder.Entity<ForeignExportShipment>().Property(x => x.BillOfLadingNumber).HasMaxLength(100).IsRequired();
        builder.Entity<ForeignExportShipment>().Property(x => x.ContainerNumber).HasMaxLength(30).IsRequired();
        builder.Entity<ForeignExportShipment>().Property(x => x.SealNumber).HasMaxLength(50).IsRequired();
        builder.Entity<ForeignExportShipment>().Property(x => x.VesselOrFlightNumber).HasMaxLength(100).IsRequired();
        builder.Entity<ForeignExportShipment>().Property(x => x.VoyageNumber).HasMaxLength(60).IsRequired();
        builder.Entity<ForeignExportShipment>().Property(x => x.DeparturePort).HasMaxLength(120).IsRequired();
        builder.Entity<ForeignExportShipment>().Property(x => x.DestinationPort).HasMaxLength(120).IsRequired();
        builder.Entity<ForeignExportShipment>().Property(x => x.FreightAmount).HasPrecision(18, 2);
        builder.Entity<ForeignExportShipment>().Property(x => x.FreightCurrencyCode).HasMaxLength(3).IsRequired();
        builder.Entity<ForeignExportShipment>().Property(x => x.InsuranceAmount).HasPrecision(18, 2);
        builder.Entity<ForeignExportShipment>().Property(x => x.InsuranceCurrencyCode).HasMaxLength(3).IsRequired();
        builder.Entity<ForeignExportShipment>().Property(x => x.Notes).HasMaxLength(2000).IsRequired();
        builder.Entity<ForeignExportShipment>().Property(x => x.CreatedByUserId).HasMaxLength(450).IsRequired();
        builder.Entity<ForeignExportShipment>().Property(x => x.RowVersion).IsRowVersion();
        builder.Entity<ForeignExportShipment>().Property(x => x.Status).HasDefaultValue(ForeignExportShipmentStatus.Draft);
        builder.Entity<ForeignExportShipment>().HasAlternateKey(x => new { x.CompanyId, x.Id });
        builder.Entity<ForeignExportShipment>().HasIndex(x => new { x.CompanyId, x.ShipmentNumber }).IsUnique();
        builder.Entity<ForeignExportShipment>().HasIndex(x => new { x.CompanyId, x.Status, x.PlannedDepartureAtUtc });
        builder.Entity<ForeignExportShipment>().HasIndex(x => new { x.CompanyId, x.ForeignCustomsDeclarationId });
        builder.Entity<ForeignExportShipment>().HasCheckConstraint("CK_ForeignExportShipments_Status", "[Status] BETWEEN 0 AND 6");
        builder.Entity<ForeignExportShipment>().HasCheckConstraint("CK_ForeignExportShipments_TransportMode", "[TransportMode] BETWEEN 1 AND 5");
        builder.Entity<ForeignExportShipment>().HasCheckConstraint("CK_ForeignExportShipments_Costs", "[FreightAmount] >= 0 AND [InsuranceAmount] >= 0");
        builder.Entity<ForeignExportShipment>().HasCheckConstraint("CK_ForeignExportShipments_CurrencyCodes", "LEN([FreightCurrencyCode]) = 3 AND LEN([InsuranceCurrencyCode]) = 3");
        builder.Entity<ForeignExportShipment>().HasOne<ForeignExportOrder>().WithMany()
            .HasForeignKey(x => new { x.CompanyId, x.SalesOrderId, x.ForeignExportOrderId })
            .HasPrincipalKey(x => new { x.CompanyId, x.SalesOrderId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<ForeignExportShipment>().HasOne<ForeignCustomsDeclaration>().WithMany()
            .HasForeignKey(x => new { x.CompanyId, x.ForeignExportOrderId, x.ForeignCustomsDeclarationId })
            .HasPrincipalKey(x => new { x.CompanyId, x.ForeignExportOrderId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<ForeignExportShipment>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);

                builder.Entity<ForeignExportShipmentContainer>().Property(x => x.ContainerNumber).HasMaxLength(30).IsRequired();
        builder.Entity<ForeignExportShipmentContainer>().Property(x => x.SealNumber).HasMaxLength(50).IsRequired();
        builder.Entity<ForeignExportShipmentContainer>().Property(x => x.ContainerType).HasMaxLength(20).IsRequired();
        builder.Entity<ForeignExportShipmentContainer>().Property(x => x.SizeCode).HasMaxLength(20).IsRequired();
        builder.Entity<ForeignExportShipmentContainer>().Property(x => x.Notes).HasMaxLength(1000).IsRequired();
        builder.Entity<ForeignExportShipmentContainer>().Property(x => x.CreatedByUserId).HasMaxLength(450).IsRequired();
        builder.Entity<ForeignExportShipmentContainer>().Property(x => x.RowVersion).IsRowVersion();
        builder.Entity<ForeignExportShipmentContainer>().Property(x => x.Status).HasDefaultValue(ForeignExportContainerStatus.Planned);
        builder.Entity<ForeignExportShipmentContainer>().HasAlternateKey(x => new { x.CompanyId, x.Id });
        builder.Entity<ForeignExportShipmentContainer>().HasIndex(x => new { x.CompanyId, x.ContainerNumber }).IsUnique();
        builder.Entity<ForeignExportShipmentContainer>().HasIndex(x => new { x.CompanyId, x.ShipmentId, x.Status });
        builder.Entity<ForeignExportShipmentContainer>().HasCheckConstraint("CK_ForeignExportShipmentContainers_Weights", "[TareWeightKg] >= 0 AND [VerifiedGrossMassKg] >= 0 AND [NetWeightKg] >= 0 AND [GrossWeightKg] >= [NetWeightKg]");
        builder.Entity<ForeignExportShipmentContainer>().HasCheckConstraint("CK_ForeignExportShipmentContainers_Packages", "[PackageCount] >= 0");
        builder.Entity<ForeignExportShipmentContainer>().HasCheckConstraint("CK_ForeignExportShipmentContainers_Status", "[Status] BETWEEN 0 AND 9");
        builder.Entity<ForeignExportShipmentContainer>().HasOne(x => x.Shipment).WithMany(x => x.Containers)
            .HasForeignKey(x => new { x.CompanyId, x.ShipmentId })
            .HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Cascade);
        builder.Entity<ForeignExportShipmentContainer>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
builder.Entity<ForeignExportShipmentLine>().Property(x => x.ProductCodeSnapshot).HasMaxLength(64).IsRequired();
        builder.Entity<ForeignExportShipmentLine>().Property(x => x.ProductNameSnapshot).HasMaxLength(200).IsRequired();
        builder.Entity<ForeignExportShipmentLine>().Property(x => x.Unit).HasMaxLength(40).IsRequired();
        builder.Entity<ForeignExportShipmentLine>().Property(x => x.Quantity).HasPrecision(18, 4);
        builder.Entity<ForeignExportShipmentLine>().Property(x => x.NetWeightKg).HasPrecision(18, 3);
        builder.Entity<ForeignExportShipmentLine>().Property(x => x.GrossWeightKg).HasPrecision(18, 3);
        builder.Entity<ForeignExportShipmentLine>().HasAlternateKey(x => new { x.CompanyId, x.Id });
        builder.Entity<ForeignExportShipmentLine>().HasIndex(x => new { x.CompanyId, x.ShipmentId, x.SalesOrderLineId }).IsUnique();
        builder.Entity<ForeignExportShipmentLine>().HasIndex(x => new { x.CompanyId, x.SalesOrderId, x.SalesOrderLineId });
        builder.Entity<ForeignExportShipmentLine>().HasIndex(x => new { x.CompanyId, x.InventoryItemId, x.InventoryLotId });
        builder.Entity<ForeignExportShipmentLine>().HasCheckConstraint("CK_ForeignExportShipmentLines_Quantity", "[Quantity] > 0 AND [PackageCount] > 0");
        builder.Entity<ForeignExportShipmentLine>().HasCheckConstraint("CK_ForeignExportShipmentLines_LotReference", "[InventoryLotId] IS NULL OR [InventoryItemId] IS NOT NULL");
        builder.Entity<ForeignExportShipmentLine>().HasCheckConstraint("CK_ForeignExportShipmentLines_Weights", "[NetWeightKg] >= 0 AND [GrossWeightKg] >= [NetWeightKg]");
        builder.Entity<ForeignExportShipmentLine>().HasOne<ForeignExportShipment>().WithMany(x => x.Lines)
            .HasForeignKey(x => new { x.CompanyId, x.ShipmentId })
            .HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Cascade);
        builder.Entity<ForeignExportShipmentLine>().HasOne<SalesOrderLine>().WithMany()
            .HasForeignKey(x => new { x.CompanyId, x.SalesOrderId, x.SalesOrderLineId })
            .HasPrincipalKey(x => new { x.CompanyId, x.SalesOrderId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<ForeignExportShipmentLine>().HasOne<InventoryLot>().WithMany()
            .HasForeignKey(x => new { x.CompanyId, x.InventoryItemId, x.InventoryLotId })
            .HasPrincipalKey(x => new { x.CompanyId, x.InventoryItemId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<ForeignExportShipmentLine>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);

        builder.Entity<ForeignExportShipmentStatusEvent>().Property(x => x.Note).HasMaxLength(1000).IsRequired();
        builder.Entity<ForeignExportShipmentStatusEvent>().Property(x => x.ChangedByUserId).HasMaxLength(450).IsRequired();
        builder.Entity<ForeignExportShipmentStatusEvent>().HasIndex(x => new { x.CompanyId, x.ShipmentId, x.ChangedAtUtc });
        builder.Entity<ForeignExportShipmentStatusEvent>().HasCheckConstraint("CK_ForeignExportShipmentStatusEvents_FromStatus", "[FromStatus] BETWEEN 0 AND 6");
        builder.Entity<ForeignExportShipmentStatusEvent>().HasCheckConstraint("CK_ForeignExportShipmentStatusEvents_ToStatus", "[ToStatus] BETWEEN 0 AND 6");
        builder.Entity<ForeignExportShipmentStatusEvent>().HasOne<ForeignExportShipment>().WithMany()
            .HasForeignKey(x => new { x.CompanyId, x.ShipmentId })
            .HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<ForeignExportShipmentStatusEvent>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);



        builder.Entity<SalesOrder>().Property(x => x.OrderNumber).HasMaxLength(40).IsRequired();
        builder.Entity<SalesOrder>().Property(x => x.CurrencyCode).HasMaxLength(3).IsRequired();
        builder.Entity<SalesOrder>().Property(x => x.PaymentTerms).HasMaxLength(500);
        builder.Entity<SalesOrder>().Property(x => x.DeliveryTerms).HasMaxLength(500);
        builder.Entity<SalesOrder>().Property(x => x.Notes).HasMaxLength(4000);
        builder.Entity<SalesOrder>().Property(x => x.OwnerUserId).HasMaxLength(450).IsRequired();
        builder.Entity<SalesOrder>().Property(x => x.CreatedByUserId).HasMaxLength(450).IsRequired();
        builder.Entity<SalesOrder>().Property(x => x.Subtotal).HasPrecision(18, 2);
        builder.Entity<SalesOrder>().Property(x => x.DiscountTotal).HasPrecision(18, 2);
        builder.Entity<SalesOrder>().Property(x => x.TaxTotal).HasPrecision(18, 2);
        builder.Entity<SalesOrder>().Property(x => x.GrandTotal).HasPrecision(18, 2);
        builder.Entity<SalesOrder>().HasAlternateKey(x => new { x.CompanyId, x.Id });
        builder.Entity<SalesOrder>().HasIndex(x => new { x.CompanyId, x.OrderNumber }).IsUnique();
        builder.Entity<SalesOrder>().HasIndex(x => new { x.CompanyId, x.Status, x.OrderDateUtc });
        builder.Entity<SalesOrder>().HasOne(x => x.Customer).WithMany().HasForeignKey(x => new { x.CompanyId, x.CustomerId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<SalesOrder>().HasOne<CrmQuotation>().WithMany().HasForeignKey(x => new { x.CompanyId, x.QuotationId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<SalesOrderLine>().Property(x => x.ProductCode).HasMaxLength(64);
        builder.Entity<SalesOrderLine>().Property(x => x.ProductNameSnapshot).HasMaxLength(200).IsRequired();
        builder.Entity<SalesOrderLine>().Property(x => x.Unit).HasMaxLength(40).IsRequired();
        builder.Entity<SalesOrderLine>().Property(x => x.Description).HasMaxLength(2000);
        builder.Entity<SalesOrderLine>().Property(x => x.Quantity).HasPrecision(18, 4);
        builder.Entity<SalesOrderLine>().Property(x => x.UnitPrice).HasPrecision(18, 4);
        builder.Entity<SalesOrderLine>().Property(x => x.DiscountAmount).HasPrecision(18, 2);
        builder.Entity<SalesOrderLine>().Property(x => x.TaxAmount).HasPrecision(18, 2);
        builder.Entity<SalesOrderLine>().Property(x => x.LineTotal).HasPrecision(18, 2);
        builder.Entity<SalesOrderLine>().HasAlternateKey(x => new { x.CompanyId, x.Id });
        builder.Entity<SalesOrderLine>().HasAlternateKey(x => new { x.CompanyId, x.SalesOrderId, x.Id });
        builder.Entity<SalesOrderLine>().HasIndex(x => new { x.CompanyId, x.SalesOrderId, x.LineNumber }).IsUnique();
        builder.Entity<SalesOrderLine>().HasOne(x => x.SalesOrder).WithMany(x => x.Lines).HasForeignKey(x => new { x.CompanyId, x.SalesOrderId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Cascade);
        builder.Entity<SalesOrderLine>().HasOne(x => x.InventoryItem).WithMany().HasForeignKey(x => new { x.CompanyId, x.InventoryItemId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<SalesOrderEvent>().Property(x => x.ActorUserId).HasMaxLength(450).IsRequired();
        builder.Entity<SalesOrderEvent>().Property(x => x.ActionKey).HasMaxLength(80).IsRequired();
        builder.Entity<SalesOrderEvent>().Property(x => x.Comment).HasMaxLength(1000);
        builder.Entity<SalesOrderEvent>().HasOne(x => x.SalesOrder).WithMany(x => x.Events).HasForeignKey(x => new { x.CompanyId, x.SalesOrderId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Cascade);
        builder.Entity<SalesOrderEvent>().HasIndex(x => new { x.CompanyId, x.SalesOrderId, x.OccurredAtUtc });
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
            .HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Cascade);

        builder.Entity<InventoryItem>().Property(x => x.Sku).HasMaxLength(64).IsRequired();
        builder.Entity<InventoryItem>().Property(x => x.Name).HasMaxLength(200).IsRequired();
        builder.Entity<InventoryItem>().Property(x => x.Unit).HasMaxLength(30).IsRequired();
        builder.Entity<InventoryItem>().Property(x => x.ReorderPoint).HasPrecision(18, 3);
        builder.Entity<InventoryItem>().Property(x => x.MinimumStockLevel).HasPrecision(18, 3);
        builder.Entity<InventoryItem>().Property(x => x.MaximumStockLevel).HasPrecision(18, 3);
        builder.Entity<InventoryItem>().HasAlternateKey(x => new { x.CompanyId, x.Id });
        builder.Entity<InventoryItem>().HasIndex(x => new { x.CompanyId, x.Sku }).IsUnique();
        builder.Entity<InventoryItem>().ToTable(t =>
        {
            t.HasCheckConstraint("CK_InventoryItems_ReorderPoint_NonNegative", "[ReorderPoint] >= (0)");
            t.HasCheckConstraint("CK_InventoryItems_MinimumStockLevel_NonNegative", "[MinimumStockLevel] IS NULL OR [MinimumStockLevel] >= (0)");
            t.HasCheckConstraint("CK_InventoryItems_MaximumStockLevel_NonNegative", "[MaximumStockLevel] IS NULL OR [MaximumStockLevel] >= (0)");
            t.HasCheckConstraint("CK_InventoryItems_StockRange_Valid", "[MinimumStockLevel] IS NULL OR [MaximumStockLevel] IS NULL OR [MaximumStockLevel] >= [MinimumStockLevel]");
        });
        builder.Entity<WarehouseLocation>().Property(x => x.Code).HasMaxLength(32).IsRequired();
        builder.Entity<WarehouseLocation>().Property(x => x.Name).HasMaxLength(120).IsRequired();
        builder.Entity<WarehouseLocation>().Property(x => x.Description).HasMaxLength(500);
        builder.Entity<WarehouseLocation>().HasAlternateKey(x => new { x.CompanyId, x.Id });
        builder.Entity<WarehouseLocation>().HasIndex(x => new { x.CompanyId, x.Code }).IsUnique();
        builder.Entity<InventoryMovement>().HasAlternateKey(x => new { x.CompanyId, x.Id });
        builder.Entity<InventoryMovement>().Property(x => x.Quantity).HasPrecision(18, 6);
        builder.Entity<InventoryMovement>().Property(x => x.ReferenceNumber).HasMaxLength(80);
        builder.Entity<InventoryMovement>().Property(x => x.Notes).HasMaxLength(1000);
        builder.Entity<InventoryMovement>().Property(x => x.CreatedByUserId).HasMaxLength(450).IsRequired();
        builder.Entity<InventoryLot>().Property(x => x.LotCode).HasMaxLength(48).IsRequired();
        builder.Entity<InventoryLot>().Property(x => x.SupplierName).HasMaxLength(160);
        builder.Entity<InventoryLot>().Property(x => x.SupplierLotCode).HasMaxLength(80);
        builder.Entity<InventoryLot>().Property(x => x.ReceivingDocumentNumber).HasMaxLength(80);
        builder.Entity<InventoryLot>().Property(x => x.CreatedByUserId).HasMaxLength(450).IsRequired();
        builder.Entity<InventoryLot>().HasAlternateKey(x => new { x.CompanyId, x.Id });
        builder.Entity<InventoryLot>().HasAlternateKey(x => new { x.CompanyId, x.InventoryItemId, x.Id });
builder.Entity<InventoryValuationLayer>().HasAlternateKey(x => new { x.CompanyId, x.Id });
        builder.Entity<InventoryValuationLayer>().Property(x => x.OriginalQuantity).HasPrecision(18, 6);
        builder.Entity<InventoryValuationLayer>().Property(x => x.RemainingQuantity).HasPrecision(18, 6);
        builder.Entity<InventoryValuationLayer>().Property(x => x.UnitCost).HasPrecision(18, 6);
        builder.Entity<InventoryValuationLayer>().Property(x => x.CurrencyCode).HasMaxLength(3).IsRequired();
        builder.Entity<InventoryValuationLayer>().Property(x => x.CreatedByUserId).HasMaxLength(450).IsRequired();
        builder.Entity<InventoryValuationLayer>().HasIndex(x => new { x.CompanyId, x.InventoryItemId, x.WarehouseLocationId, x.EffectiveAtUtc });
        builder.Entity<InventoryValuationLayer>().HasIndex(x => new { x.CompanyId, x.SourceMovementId }).IsUnique();
        builder.Entity<InventoryValuationLayer>().HasOne<InventoryLot>().WithMany().HasForeignKey(x => new { x.CompanyId, x.InventoryItemId, x.InventoryLotId }).HasPrincipalKey(x => new { x.CompanyId, x.InventoryItemId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<InventoryValuationLayer>().HasOne<WarehouseLocation>().WithMany().HasForeignKey(x => new { x.CompanyId, x.WarehouseLocationId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<InventoryValuationLayer>().HasOne<InventoryMovement>().WithMany().HasForeignKey(x => new { x.CompanyId, x.SourceMovementId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<InventoryValuationLayer>().ToTable(t => t.HasCheckConstraint("CK_InventoryValuationLayers_Quantities", "[OriginalQuantity] > 0 AND [RemainingQuantity] >= 0 AND [RemainingQuantity] <= [OriginalQuantity]"));
        builder.Entity<InventoryValuationAllocation>().HasAlternateKey(x => new { x.CompanyId, x.Id });
        builder.Entity<InventoryValuationAllocation>().Property(x => x.Quantity).HasPrecision(18, 6);
        builder.Entity<InventoryValuationAllocation>().Property(x => x.UnitCostSnapshot).HasPrecision(18, 6);
        builder.Entity<InventoryValuationAllocation>().Property(x => x.ExtendedCost).HasPrecision(18, 2);
        builder.Entity<InventoryValuationAllocation>().Property(x => x.CurrencyCode).HasMaxLength(3).IsRequired();
        builder.Entity<InventoryValuationAllocation>().Property(x => x.CreatedByUserId).HasMaxLength(450).IsRequired();
        builder.Entity<InventoryValuationAllocation>().HasOne<InventoryValuationLayer>().WithMany().HasForeignKey(x => new { x.CompanyId, x.InventoryValuationLayerId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<InventoryValuationAllocation>().HasOne<InventoryMovement>().WithMany().HasForeignKey(x => new { x.CompanyId, x.InventoryMovementId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<InventoryValuationAllocation>().HasIndex(x => new { x.CompanyId, x.InventoryMovementId });
        builder.Entity<InventoryValuationAllocation>().HasOne<ProductionMaterialIssue>().WithMany().HasForeignKey(x => new { x.CompanyId, x.ProductionMaterialIssueId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<InventoryValuationAllocation>().ToTable(t => t.HasCheckConstraint("CK_InventoryValuationAllocations_Quantity_Positive", "[Quantity] > 0"));
        builder.Entity<InventoryValuationTransferLine>().HasAlternateKey(x => new { x.CompanyId, x.Id });
        builder.Entity<InventoryValuationTransferLine>().Property(x => x.TransferReference).HasMaxLength(80).IsRequired();
        builder.Entity<InventoryValuationTransferLine>().Property(x => x.Quantity).HasPrecision(18, 6);
        builder.Entity<InventoryValuationTransferLine>().Property(x => x.UnitCostSnapshot).HasPrecision(18, 6);
        builder.Entity<InventoryValuationTransferLine>().Property(x => x.ExtendedCost).HasPrecision(18, 2);
        builder.Entity<InventoryValuationTransferLine>().Property(x => x.CurrencyCode).HasMaxLength(3).IsRequired();
        builder.Entity<InventoryValuationTransferLine>().Property(x => x.CreatedByUserId).HasMaxLength(450).IsRequired();
        builder.Entity<InventoryValuationTransferLine>().HasIndex(x => new { x.CompanyId, x.TransferReference, x.SourceValuationLayerId }).IsUnique();
        builder.Entity<InventoryValuationTransferLine>().HasOne<InventoryMovement>().WithMany().HasForeignKey(x => new { x.CompanyId, x.SourceMovementId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<InventoryValuationTransferLine>().HasOne<InventoryMovement>().WithMany().HasForeignKey(x => new { x.CompanyId, x.DestinationMovementId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<InventoryValuationTransferLine>().HasOne<InventoryValuationLayer>().WithMany().HasForeignKey(x => new { x.CompanyId, x.SourceValuationLayerId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<InventoryValuationTransferLine>().HasOne<InventoryValuationLayer>().WithMany().HasForeignKey(x => new { x.CompanyId, x.DestinationValuationLayerId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<InventoryValuationTransferLine>().ToTable(t => t.HasCheckConstraint("CK_InventoryValuationTransferLines_Amounts", "[Quantity] > 0 AND [UnitCostSnapshot] >= 0 AND [ExtendedCost] >= 0"));
        builder.Entity<InventoryValuationTransferReversal>().HasAlternateKey(x => new { x.CompanyId, x.Id });
        builder.Entity<InventoryValuationTransferReversal>().Property(x => x.IdempotencyKey).HasMaxLength(80).IsRequired();
        builder.Entity<InventoryValuationTransferReversal>().Property(x => x.ReversalReference).HasMaxLength(80).IsRequired();
        builder.Entity<InventoryValuationTransferReversal>().Property(x => x.Quantity).HasPrecision(18, 6);
        builder.Entity<InventoryValuationTransferReversal>().Property(x => x.UnitCostSnapshot).HasPrecision(18, 6);
        builder.Entity<InventoryValuationTransferReversal>().Property(x => x.ExtendedCost).HasPrecision(18, 2);
        builder.Entity<InventoryValuationTransferReversal>().Property(x => x.CurrencyCode).HasMaxLength(3).IsRequired();
        builder.Entity<InventoryValuationTransferReversal>().Property(x => x.CreatedByUserId).HasMaxLength(450).IsRequired();
        builder.Entity<InventoryValuationTransferReversal>().HasIndex(x => new { x.CompanyId, x.IdempotencyKey, x.OriginalTransferLineId }).IsUnique();
        builder.Entity<InventoryValuationTransferReversal>().HasOne<InventoryValuationTransferLine>().WithMany().HasForeignKey(x => new { x.CompanyId, x.OriginalTransferLineId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<InventoryValuationTransferReversal>().HasOne<InventoryMovement>().WithMany().HasForeignKey(x => new { x.CompanyId, x.SourceMovementId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<InventoryValuationTransferReversal>().HasOne<InventoryMovement>().WithMany().HasForeignKey(x => new { x.CompanyId, x.DestinationMovementId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<InventoryValuationTransferReversal>().HasOne<InventoryValuationLayer>().WithMany().HasForeignKey(x => new { x.CompanyId, x.SourceValuationLayerId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<InventoryValuationTransferReversal>().HasOne<InventoryValuationLayer>().WithMany().HasForeignKey(x => new { x.CompanyId, x.DestinationValuationLayerId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<InventoryValuationTransferReversal>().ToTable(t => t.HasCheckConstraint("CK_InventoryValuationTransferReversals_Amounts", "[Quantity] > 0 AND [UnitCostSnapshot] >= 0 AND [ExtendedCost] >= 0"));
        builder.Entity<InventoryLot>().HasIndex(x => new { x.CompanyId, x.InventoryItemId, x.LotCode }).IsUnique();
        builder.Entity<InventoryLot>().HasOne(x => x.InventoryItem).WithMany().HasForeignKey(x => new { x.CompanyId, x.InventoryItemId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<InventoryMovement>().HasOne(x => x.InventoryLot).WithMany().HasForeignKey(x => new { x.CompanyId, x.InventoryItemId, x.InventoryLotId }).HasPrincipalKey(x => new { x.CompanyId, x.InventoryItemId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<InventoryMovement>().HasIndex(x => new { x.CompanyId, x.InventoryItemId, x.WarehouseLocationId, x.OccurredAtUtc });
        builder.Entity<InventoryMovement>().HasIndex(x => new { x.CompanyId, x.WarehouseLocationId });
        builder.Entity<InventoryMovement>().ToTable(t =>
        {
            t.HasCheckConstraint("CK_InventoryMovements_Quantity_Positive", "[Quantity] > (0)");
            t.HasCheckConstraint("CK_InventoryMovements_Type_Valid", "[Type] IN (1, 2, 3, 4)");
        });
        builder.Entity<InventoryMovement>().HasOne(x => x.InventoryItem).WithMany()
            .HasForeignKey(x => new { x.CompanyId, x.InventoryItemId })
            .HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<InventoryMovement>().HasOne(x => x.WarehouseLocation).WithMany()
            .HasForeignKey(x => new { x.CompanyId, x.WarehouseLocationId })
            .HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<InventoryItem>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<WarehouseLocation>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<InventoryMovement>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<InventoryLot>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<InventoryValuationLayer>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<InventoryValuationAllocation>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<InventoryValuationTransferLine>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<InventoryValuationTransferReversal>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<InventoryCategory>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<InventoryUnit>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<InventoryUnitConversion>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<InventoryCount>().HasAlternateKey(x => new { x.CompanyId, x.Id });
        builder.Entity<InventoryCount>().HasIndex(x => new { x.CompanyId, x.CountNumber }).IsUnique();
        builder.Entity<InventoryCount>().HasIndex(x => new { x.CompanyId, x.WarehouseLocationId }).IsUnique().HasFilter("[Status] = 1");
        builder.Entity<InventoryCount>().Property(x => x.CountNumber).HasMaxLength(32).IsRequired();
        builder.Entity<InventoryCount>().Property(x => x.Notes).HasMaxLength(1000);
        builder.Entity<InventoryCount>().Property(x => x.CreatedByUserId).HasMaxLength(450).IsRequired();
        builder.Entity<InventoryCount>().Property(x => x.ApprovedByUserId).HasMaxLength(450);
        builder.Entity<InventoryCount>().HasOne(x => x.WarehouseLocation).WithMany()
            .HasForeignKey(x => new { x.CompanyId, x.WarehouseLocationId })
            .HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<InventoryCountLine>().HasAlternateKey(x => new { x.CompanyId, x.Id });
        builder.Entity<InventoryCountLine>().Property(x => x.BookQuantity).HasPrecision(18, 6);
        builder.Entity<InventoryCountLine>().Property(x => x.CountedQuantity).HasPrecision(18, 6);
        builder.Entity<InventoryCountLine>().Property(x => x.Notes).HasMaxLength(500);
        builder.Entity<InventoryCountLine>().HasIndex(x => new { x.CompanyId, x.InventoryCountId, x.InventoryItemId }).IsUnique();
        builder.Entity<InventoryCountLine>().HasOne(x => x.InventoryCount).WithMany(x => x.Lines)
            .HasForeignKey(x => new { x.CompanyId, x.InventoryCountId })
            .HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Cascade);
        builder.Entity<InventoryCountLine>().HasOne(x => x.InventoryItem).WithMany()
            .HasForeignKey(x => new { x.CompanyId, x.InventoryItemId })
            .HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<InventoryCount>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<InventoryRequest>().HasAlternateKey(x=>new{x.CompanyId,x.Id});
        builder.Entity<InventoryRequest>().HasIndex(x=>new{x.CompanyId,x.RequestNumber}).IsUnique();
        builder.Entity<InventoryRequest>().Property(x=>x.RequestNumber).HasMaxLength(48).IsRequired();
        builder.Entity<InventoryRequest>().Property(x=>x.RequesterUserId).HasMaxLength(450).IsRequired();
        builder.Entity<InventoryRequest>().Property(x=>x.Purpose).HasMaxLength(300).IsRequired();
        builder.Entity<InventoryRequest>().Property(x=>x.ReviewedByUserId).HasMaxLength(450);
        builder.Entity<InventoryRequest>().Property(x=>x.ReviewComment).HasMaxLength(1000);
        builder.Entity<InventoryRequest>().HasOne(x=>x.WarehouseLocation).WithMany().HasForeignKey(x=>new{x.CompanyId,x.WarehouseLocationId}).HasPrincipalKey(x=>new{x.CompanyId,x.Id}).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<InventoryRequestLine>().HasAlternateKey(x=>new{x.CompanyId,x.Id});
        builder.Entity<InventoryRequestLine>().Property(x=>x.RequestedQuantity).HasPrecision(18,6);
        builder.Entity<InventoryRequestLine>().HasIndex(x=>new{x.CompanyId,x.InventoryRequestId,x.LineNumber}).IsUnique();
        builder.Entity<InventoryRequestLine>().HasIndex(x=>new{x.CompanyId,x.InventoryRequestId,x.InventoryItemId}).IsUnique();
        builder.Entity<InventoryRequestLine>().HasOne(x=>x.InventoryRequest).WithMany(x=>x.Lines).HasForeignKey(x=>new{x.CompanyId,x.InventoryRequestId}).HasPrincipalKey(x=>new{x.CompanyId,x.Id}).OnDelete(DeleteBehavior.Cascade);
        builder.Entity<InventoryRequestLine>().HasOne(x=>x.InventoryItem).WithMany().HasForeignKey(x=>new{x.CompanyId,x.InventoryItemId}).HasPrincipalKey(x=>new{x.CompanyId,x.Id}).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<InventoryRequestLine>().ToTable(t=>t.HasCheckConstraint("CK_InventoryRequestLines_Quantity_Positive","[RequestedQuantity] > (0)"));
        builder.Entity<InventoryReservation>().HasAlternateKey(x=>new{x.CompanyId,x.Id});
        builder.Entity<InventoryReservation>().Property(x=>x.Quantity).HasPrecision(18,6);
        builder.Entity<InventoryReservation>().Property(x=>x.CreatedByUserId).HasMaxLength(450).IsRequired();
        builder.Entity<InventoryReservation>().Property(x=>x.ReleasedByUserId).HasMaxLength(450);
        builder.Entity<InventoryReservation>().HasIndex(x=>new{x.CompanyId,x.InventoryItemId,x.WarehouseLocationId,x.Status});
        builder.Entity<InventoryReservation>().HasIndex(x=>new{x.CompanyId,x.InventoryRequestLineId}).IsUnique();
        builder.Entity<InventoryReservation>().HasOne(x=>x.InventoryRequest).WithMany().HasForeignKey(x=>new{x.CompanyId,x.InventoryRequestId}).HasPrincipalKey(x=>new{x.CompanyId,x.Id}).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<InventoryReservation>().HasOne(x=>x.InventoryRequestLine).WithMany(x=>x.Reservations).HasForeignKey(x=>new{x.CompanyId,x.InventoryRequestLineId}).HasPrincipalKey(x=>new{x.CompanyId,x.Id}).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<InventoryReservation>().HasOne(x=>x.InventoryItem).WithMany().HasForeignKey(x=>new{x.CompanyId,x.InventoryItemId}).HasPrincipalKey(x=>new{x.CompanyId,x.Id}).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<InventoryReservation>().HasOne(x=>x.WarehouseLocation).WithMany().HasForeignKey(x=>new{x.CompanyId,x.WarehouseLocationId}).HasPrincipalKey(x=>new{x.CompanyId,x.Id}).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<InventoryReservation>().ToTable(t=>t.HasCheckConstraint("CK_InventoryReservations_Quantity_Positive","[Quantity] > (0)"));
        builder.Entity<InventoryRequest>().HasQueryFilter(x=>CurrentCompanyId!=null&&x.CompanyId==CurrentCompanyId);
        builder.Entity<InventoryRequestLine>().HasQueryFilter(x=>CurrentCompanyId!=null&&x.CompanyId==CurrentCompanyId);
        builder.Entity<InventoryReservation>().HasQueryFilter(x=>CurrentCompanyId!=null&&x.CompanyId==CurrentCompanyId);
        builder.Entity<InventoryCountLine>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<InventoryBin>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);

        // Manufacturing: composite company keys prevent cross-tenant BOM, order, lot and cost links.
        builder.Entity<ManufacturingBom>().HasAlternateKey(x => new { x.CompanyId, x.Id });
        builder.Entity<ManufacturingBom>().Property(x => x.Version).HasMaxLength(40).IsRequired();
        builder.Entity<ManufacturingBom>().Property(x => x.CreatedByUserId).HasMaxLength(450).IsRequired();
        builder.Entity<ManufacturingBom>().Property(x => x.ApprovedByUserId).HasMaxLength(450);
        builder.Entity<ManufacturingBom>().HasIndex(x => new { x.CompanyId, x.ProductItemId, x.Version }).IsUnique();
        builder.Entity<ManufacturingBom>().HasOne<InventoryItem>().WithMany()
            .HasForeignKey(x => new { x.CompanyId, x.ProductItemId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<ManufacturingBomLine>().Property(x => x.Notes).HasMaxLength(300);
        builder.Entity<ManufacturingBomLine>().HasIndex(x => new { x.CompanyId, x.BomId, x.Sequence }).IsUnique();
        builder.Entity<ManufacturingBomLine>().HasOne<ManufacturingBom>().WithMany(x => x.Lines)
            .HasForeignKey(x => new { x.CompanyId, x.BomId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Cascade);
        builder.Entity<ManufacturingBomLine>().HasOne<InventoryItem>().WithMany()
            .HasForeignKey(x => new { x.CompanyId, x.ComponentItemId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<ProductionOrder>().HasAlternateKey(x => new { x.CompanyId, x.Id });
        builder.Entity<ProductionOrder>().Property(x => x.OrderNumber).HasMaxLength(48).IsRequired();
        builder.Entity<ProductionOrder>().Property(x => x.CreatedByUserId).HasMaxLength(450).IsRequired();
        builder.Entity<ProductionOrder>().HasIndex(x => new { x.CompanyId, x.OrderNumber }).IsUnique();

        builder.Entity<ProductionOrder>().HasIndex(x => new { x.CompanyId, x.PlanningLineId }).IsUnique().HasFilter("[PlanningLineId] IS NOT NULL");
        builder.Entity<ProductionOrder>().HasOne<ProductionPlanningRun>().WithMany().HasForeignKey(x => new { x.CompanyId, x.PlanningRunId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<ProductionOrder>().HasOne<ProductionPlanningLine>().WithMany().HasForeignKey(x => new { x.CompanyId, x.PlanningLineId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<ProductionOrder>().HasOne<ManufacturingBom>().WithMany()
            .HasForeignKey(x => new { x.CompanyId, x.BomId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<ProductionOrder>().HasOne<InventoryItem>().WithMany()
            .HasForeignKey(x => new { x.CompanyId, x.ProductItemId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<ProductionMaterialIssue>().HasAlternateKey(x => new { x.CompanyId, x.Id });
        builder.Entity<ProductionMaterialIssue>().HasOne<ProductionOrder>().WithMany()
            .HasForeignKey(x => new { x.CompanyId, x.ProductionOrderId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<ProductionMaterialIssue>().HasOne<InventoryLot>().WithMany()
            .HasForeignKey(x => new { x.CompanyId, x.ComponentItemId, x.InventoryLotId }).HasPrincipalKey(x => new { x.CompanyId, x.InventoryItemId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<ProductionMaterialIssue>().Property(x => x.IssuedByUserId).HasMaxLength(450).IsRequired();
        builder.Entity<ProductionMaterialIssue>().HasIndex(x => new { x.CompanyId, x.ProductionOrderId, x.ComponentItemId, x.IssuedAtUtc });
        builder.Entity<ProductionMaterialReservation>().HasAlternateKey(x => new { x.CompanyId, x.Id });
        builder.Entity<ProductionMaterialReservation>().Property(x => x.Quantity).HasPrecision(18, 6);
        builder.Entity<ProductionMaterialReservation>().Property(x => x.CreatedByUserId).HasMaxLength(450).IsRequired();
        builder.Entity<ProductionMaterialReservation>().HasIndex(x => new { x.CompanyId, x.ProductionOrderId, x.ComponentItemId, x.InventoryLotId, x.WarehouseLocationId }).IsUnique();
        builder.Entity<ProductionMaterialReservation>().HasIndex(x => new { x.CompanyId, x.ComponentItemId, x.InventoryLotId, x.WarehouseLocationId, x.Status });
        builder.Entity<ProductionMaterialReservation>().HasIndex(x => new { x.CompanyId, x.InventoryLotId, x.WarehouseLocationId, x.Status });
        builder.Entity<ProductionMaterialReservation>().ToTable(t => t.HasCheckConstraint("CK_ProductionMaterialReservations_Quantity_Positive", "[Quantity] > (0)"));
        builder.Entity<ProductionMaterialReservation>().HasOne<ProductionOrder>().WithMany()
            .HasForeignKey(x => new { x.CompanyId, x.ProductionOrderId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<ProductionMaterialReservation>().HasOne<InventoryItem>().WithMany()
            .HasForeignKey(x => new { x.CompanyId, x.ComponentItemId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<ProductionMaterialReservation>().HasOne<InventoryLot>().WithMany()
            .HasForeignKey(x => new { x.CompanyId, x.ComponentItemId, x.InventoryLotId }).HasPrincipalKey(x => new { x.CompanyId, x.InventoryItemId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<ProductionMaterialReservation>().HasOne<WarehouseLocation>().WithMany()
            .HasForeignKey(x => new { x.CompanyId, x.WarehouseLocationId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<ProductionOperationEntry>().HasAlternateKey(x => new { x.CompanyId, x.Id });
        builder.Entity<ProductionOperationEntry>().HasOne<ProductionOrder>().WithMany()
            .HasForeignKey(x => new { x.CompanyId, x.ProductionOrderId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<ProductionOperationEntry>().Property(x => x.OperationCode).HasMaxLength(40).IsRequired();
        builder.Entity<ProductionOperationEntry>().Property(x => x.OperationName).HasMaxLength(120).IsRequired();
        builder.Entity<ProductionOperationEntry>().Property(x => x.RecordedByUserId).HasMaxLength(450).IsRequired();
        builder.Entity<ProductionOperationEntry>().Property(x => x.DowntimeMinutes).HasPrecision(12, 2);
        builder.Entity<ProductionOperationEntry>().HasIndex(x => new { x.CompanyId, x.ProductionOrderId, x.Sequence, x.StartedAtUtc });
        builder.Entity<ProductionOutput>().HasOne<ProductionOrder>().WithMany()
            .HasForeignKey(x => new { x.CompanyId, x.ProductionOrderId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<ProductionOutput>().HasOne<InventoryLot>().WithMany()
            .HasForeignKey(x => new { x.CompanyId, x.FinishedLotId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<ProductionOutput>().Property(x => x.RecordedByUserId).HasMaxLength(450).IsRequired();
        builder.Entity<ProductionOutput>().HasIndex(x => new { x.CompanyId, x.ProductionOrderId, x.ProducedAtUtc });
        builder.Entity<ProductionCostEntry>().HasOne<ProductionOrder>().WithMany()
            .HasForeignKey(x => new { x.CompanyId, x.ProductionOrderId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<ProductionCostEntry>().Property(x => x.CurrencyCode).HasMaxLength(3).IsRequired();
        builder.Entity<ProductionCostEntry>().Property(x => x.QuantitySnapshot).HasPrecision(18, 6);
        builder.Entity<ProductionCostEntry>().Property(x => x.UnitRateSnapshot).HasPrecision(18, 6);
        builder.Entity<ManufacturingCostRate>().HasAlternateKey(x => new { x.CompanyId, x.Id });
        builder.Entity<ProductionCostEntry>().HasOne<ManufacturingCostRate>().WithMany()
            .HasForeignKey(x => new { x.CompanyId, x.CostRateId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<ProductionCostEntry>().HasOne<ProductionOperationEntry>().WithMany()
            .HasForeignKey(x => new { x.CompanyId, x.SourceOperationEntryId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<ProductionCostEntry>().HasOne<MaintenanceWorkOrderLaborEntry>().WithMany()
            .HasForeignKey(x => new { x.CompanyId, x.SourceMaintenanceLaborEntryId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<ProductionCostEntry>().HasOne<MaintenanceDowntimeEvent>().WithMany()
            .HasForeignKey(x => new { x.CompanyId, x.SourceMaintenanceDowntimeEventId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<ProductionCostEntry>().HasIndex(x => new { x.CompanyId, x.SourceMaintenanceLaborEntryId }).IsUnique().HasFilter("[SourceMaintenanceLaborEntryId] IS NOT NULL");
        builder.Entity<ProductionCostEntry>().HasIndex(x => new { x.CompanyId, x.SourceMaintenanceDowntimeEventId }).IsUnique().HasFilter("[SourceMaintenanceDowntimeEventId] IS NOT NULL");
        builder.Entity<ProductionCostEntry>().HasIndex(x => new { x.CompanyId, x.SourceOperationEntryId, x.CostRateId }).IsUnique()
            .HasFilter("[SourceOperationEntryId] IS NOT NULL AND [CostRateId] IS NOT NULL");
        builder.Entity<ProductionCostEntry>().Property(x => x.Description).HasMaxLength(300).IsRequired();
        builder.Entity<ProductionCostEntry>().Property(x => x.RecordedByUserId).HasMaxLength(450).IsRequired();
        builder.Entity<ProductionCostEntry>().HasIndex(x => new { x.CompanyId, x.ProductionOrderId, x.Category, x.OccurredAtUtc });
        builder.Entity<ProductionCostingSnapshot>().HasAlternateKey(x => new { x.CompanyId, x.Id });
        builder.Entity<ProductionCostingSnapshot>().HasIndex(x => new { x.CompanyId, x.ProductionOrderId, x.Version }).IsUnique();
        builder.Entity<ProductionCostingSnapshot>().HasOne<ProductionOrder>().WithMany().HasForeignKey(x => new { x.CompanyId, x.ProductionOrderId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<ProductionCostingSnapshotLine>().HasOne<ProductionCostingSnapshot>().WithMany(x => x.Lines).HasForeignKey(x => new { x.CompanyId, x.SnapshotId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Cascade);
        builder.Entity<ProductionCostingSnapshotLine>().HasOne<ProductionOrder>().WithMany().HasForeignKey(x => new { x.CompanyId, x.ProductionOrderId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<ProductionCostingSnapshotLine>().HasOne<InventoryLot>().WithMany().HasForeignKey(x => new { x.CompanyId, x.FinishedLotId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<ProductionCostingSnapshotLine>().HasIndex(x => new { x.CompanyId, x.SnapshotId, x.FinishedLotId, x.SourceType, x.SourceId });
        // Production planning: tenant-safe demand, MPS, MRP and CRP snapshots.
        builder.Entity<ProductionDemand>().HasAlternateKey(x => new { x.CompanyId, x.Id });
        builder.Entity<ProductionDemand>().Property(x => x.DemandNumber).HasMaxLength(48).IsRequired();
        builder.Entity<ProductionDemand>().Property(x => x.SourceReference).HasMaxLength(100);
        builder.Entity<ProductionDemand>().Property(x => x.CreatedByUserId).HasMaxLength(450).IsRequired();
        builder.Entity<ProductionDemand>().HasIndex(x => new { x.CompanyId, x.DemandNumber }).IsUnique();
        builder.Entity<ProductionDemand>().HasIndex(x => new { x.CompanyId, x.Status, x.DueAtUtc, x.Priority });
        builder.Entity<ProductionDemand>().HasOne<InventoryItem>().WithMany()
            .HasForeignKey(x => new { x.CompanyId, x.ProductItemId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<ProductionDemand>().ToTable(t => t.HasCheckConstraint("CK_ProductionDemands_Quantities", "[Quantity] > (0) AND [PlannedQuantity] >= (0) AND [PlannedQuantity] <= [Quantity] AND [Priority] BETWEEN 1 AND 5"));

        builder.Entity<ProductionPlanningRun>().HasAlternateKey(x => new { x.CompanyId, x.Id });
        builder.Entity<ProductionPlanningRun>().Property(x => x.RunNumber).HasMaxLength(48).IsRequired();
        builder.Entity<ProductionPlanningRun>().Property(x => x.CreatedByUserId).HasMaxLength(450).IsRequired();
        builder.Entity<ProductionPlanningRun>().Property(x => x.ApprovedByUserId).HasMaxLength(450);
        builder.Entity<ProductionPlanningRun>().HasIndex(x => new { x.CompanyId, x.RunNumber }).IsUnique();
        builder.Entity<ProductionPlanningRun>().HasIndex(x => new { x.CompanyId, x.Status, x.HorizonStartUtc, x.HorizonEndUtc });
        builder.Entity<ProductionPlanningRun>().ToTable(t => t.HasCheckConstraint("CK_ProductionPlanningRuns_Horizon", "[HorizonEndUtc] > [HorizonStartUtc]"));

        builder.Entity<ProductionPlanningLine>().HasAlternateKey(x => new { x.CompanyId, x.Id });
        builder.Entity<ProductionPlanningLine>().HasIndex(x => new { x.CompanyId, x.PlanningRunId, x.DemandId }).IsUnique();
        builder.Entity<ProductionPlanningLine>().HasOne<ProductionPlanningRun>().WithMany()
            .HasForeignKey(x => new { x.CompanyId, x.PlanningRunId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Cascade);
        builder.Entity<ProductionPlanningLine>().HasOne<ProductionDemand>().WithMany()
            .HasForeignKey(x => new { x.CompanyId, x.DemandId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<ProductionPlanningLine>().HasOne<InventoryItem>().WithMany()
            .HasForeignKey(x => new { x.CompanyId, x.ProductItemId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);

        builder.Entity<ProductionMaterialRequirement>().HasIndex(x => new { x.CompanyId, x.PlanningRunId, x.ComponentItemId, x.RequiredAtUtc });
        builder.Entity<ProductionMaterialRequirement>().HasOne<ProductionPlanningRun>().WithMany()
            .HasForeignKey(x => new { x.CompanyId, x.PlanningRunId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<ProductionMaterialRequirement>().HasOne<ProductionPlanningLine>().WithMany()
            .HasForeignKey(x => new { x.CompanyId, x.PlanningLineId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Cascade);
        builder.Entity<ProductionMaterialRequirement>().HasOne<InventoryItem>().WithMany()
            .HasForeignKey(x => new { x.CompanyId, x.ComponentItemId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);

        builder.Entity<ProductionWorkCenter>().HasAlternateKey(x => new { x.CompanyId, x.Id });
        builder.Entity<ProductionWorkCenter>().HasOne<MaintenanceAsset>().WithMany()
            .HasForeignKey(x => new { x.CompanyId, x.MaintenanceAssetId })
            .HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<ProductionWorkCenter>().HasIndex(x => new { x.CompanyId, x.MaintenanceAssetId });
        builder.Entity<ProductionWorkCenter>().Property(x => x.Code).HasMaxLength(32).IsRequired();
        builder.Entity<ProductionWorkCenter>().Property(x => x.Name).HasMaxLength(120).IsRequired();
        builder.Entity<ProductionWorkCenter>().Property(x => x.Location).HasMaxLength(300);
        builder.Entity<ProductionWorkCenter>().HasIndex(x => new { x.CompanyId, x.Code }).IsUnique();
        builder.Entity<ProductionWorkCenter>().ToTable(t => t.HasCheckConstraint("CK_ProductionWorkCenters_Capacity", "[MinutesPerShift] > (0) AND [ShiftsPerDay] BETWEEN 1 AND 4 AND [WorkingDaysPerWeek] BETWEEN 1 AND 7"));

        builder.Entity<ProductionRoutingOperation>().HasIndex(x => new { x.CompanyId, x.ProductItemId, x.Sequence, x.EffectiveFromUtc });
        builder.Entity<ProductionRoutingOperation>().Property(x => x.OperationCode).HasMaxLength(32).IsRequired();
        builder.Entity<ProductionRoutingOperation>().Property(x => x.OperationName).HasMaxLength(120).IsRequired();
        builder.Entity<ProductionRoutingOperation>().HasOne<InventoryItem>().WithMany()
            .HasForeignKey(x => new { x.CompanyId, x.ProductItemId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<ProductionRoutingOperation>().HasOne<ProductionWorkCenter>().WithMany()
            .HasForeignKey(x => new { x.CompanyId, x.WorkCenterId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<ProductionRoutingOperation>().ToTable(t => t.HasCheckConstraint("CK_ProductionRoutingOperations_Times", "[SetupMinutes] >= (0) AND [RunMinutesPerUnit] > (0)"));

        builder.Entity<ProductionPlanningCalendarDay>().HasIndex(x => new { x.CompanyId, x.WorkDate }).IsUnique();
        builder.Entity<ProductionPlanningCalendarDay>().Property(x => x.CreatedByUserId).HasMaxLength(450).IsRequired();
        builder.Entity<ProductionPlanningCalendarDay>().Property(x => x.ShiftPattern).HasMaxLength(80);
        builder.Entity<ProductionPlanningCalendarDay>().Property(x => x.Notes).HasMaxLength(500);
        builder.Entity<ProductionPlanningCalendarDay>().ToTable(t => t.HasCheckConstraint("CK_ProductionPlanningCalendarDays_Minutes", "[AvailableMinutes] >= (0) AND ([IsWorkingDay] = 1 OR [AvailableMinutes] = 0)"));
        builder.Entity<ProductionCapacityLoad>().HasIndex(x => new { x.CompanyId, x.PlanningRunId, x.PlanningLineId, x.WorkCenterId, x.WorkDateUtc }).IsUnique();
        builder.Entity<ProductionCapacityLoad>().HasOne<ProductionPlanningRun>().WithMany()
            .HasForeignKey(x => new { x.CompanyId, x.PlanningRunId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<ProductionCapacityLoad>().HasOne<ProductionPlanningLine>().WithMany()
            .HasForeignKey(x => new { x.CompanyId, x.PlanningLineId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Cascade);
        builder.Entity<ProductionCapacityLoad>().HasOne<ProductionWorkCenter>().WithMany()
            .HasForeignKey(x => new { x.CompanyId, x.WorkCenterId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<ProductionDemand>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<ProductionPlanningRun>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<ProductionPlanningLine>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<ProductionMaterialRequirement>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<ProductionWorkCenter>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<ProductionRoutingOperation>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<ProductionCapacityLoad>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<ProductionPlanningCalendarDay>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
         builder.Entity<CompanyIntegrationConnection>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<ManufacturingCorrectiveAction>().Property(x => x.Title).HasMaxLength(200).IsRequired();
        builder.Entity<ManufacturingCorrectiveAction>().Property(x => x.RootCause).HasMaxLength(2000).IsRequired();
        builder.Entity<ManufacturingCorrectiveAction>().Property(x => x.CorrectiveAction).HasMaxLength(2000).IsRequired();
        builder.Entity<ManufacturingCorrectiveAction>().Property(x => x.OwnerUserId).HasMaxLength(450).IsRequired();
        builder.Entity<ManufacturingCorrectiveAction>().Property(x => x.EffectivenessEvidence).HasMaxLength(2000);
        builder.Entity<ManufacturingCorrectiveAction>().Property(x => x.VerifiedByUserId).HasMaxLength(450);
        builder.Entity<ManufacturingCorrectiveAction>().HasIndex(x => new { x.CompanyId, x.Status, x.DueAtUtc });
        builder.Entity<CompanyCostingPolicy>().HasOne<Company>().WithMany().HasForeignKey(x => x.CompanyId).OnDelete(DeleteBehavior.Cascade);
        builder.Entity<CompanyCostingPolicy>().Property(x => x.ApprovedByUserId).HasMaxLength(450).IsRequired();
        builder.Entity<CompanyCostingPolicy>().HasIndex(x => new { x.CompanyId, x.IsActive }).IsUnique().HasFilter("[IsActive] = 1");
        builder.Entity<ManufacturingCostRate>().HasOne<Company>().WithMany().HasForeignKey(x => x.CompanyId).OnDelete(DeleteBehavior.Cascade);
        builder.Entity<ManufacturingCostRate>().Property(x => x.CurrencyCode).HasMaxLength(3).IsRequired();
        builder.Entity<ManufacturingCostRate>().Property(x => x.CreatedByUserId).HasMaxLength(450).IsRequired();
        builder.Entity<ManufacturingCostRate>().HasIndex(x => new { x.CompanyId, x.RateType, x.EffectiveFromUtc }).IsUnique();


        builder.Entity<CompanyUserGroup>().Property(x => x.Code).HasMaxLength(40).IsRequired();
        builder.Entity<CompanyUserGroup>().Property(x => x.Name).HasMaxLength(120).IsRequired();
        builder.Entity<CompanyUserGroup>().Property(x => x.GroupType).HasMaxLength(40).IsRequired();
        builder.Entity<CompanyUserGroup>().Property(x => x.Description).HasMaxLength(1000);
        builder.Entity<CompanyUserGroup>().Property(x => x.ManagerUserId).HasMaxLength(450);
        builder.Entity<CompanyUserGroup>().Property(x => x.CreatedByUserId).HasMaxLength(450).IsRequired();
        builder.Entity<CompanyUserGroup>().HasAlternateKey(x => new { x.CompanyId, x.Id });
        builder.Entity<CompanyUserGroup>().HasIndex(x => new { x.CompanyId, x.Code }).IsUnique();
        builder.Entity<CompanyUserGroupMember>().HasKey(x => new { x.CompanyId, x.GroupId, x.UserId });
        builder.Entity<CompanyUserGroupMember>().Property(x => x.UserId).HasMaxLength(450);
        builder.Entity<CompanyUserGroupMember>().Property(x => x.AssignedByUserId).HasMaxLength(450).IsRequired();
        builder.Entity<CompanyUserGroupMember>().HasOne(x => x.Group).WithMany(x => x.Members)
            .HasForeignKey(x => new { x.CompanyId, x.GroupId })
            .HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Cascade);

        builder.Entity<CompanyMenuPermission>().HasKey(x => new { x.CompanyId, x.Role, x.MenuKey });
        builder.Entity<CompanyMenuPermission>().Property(x => x.Role).HasMaxLength(40).IsRequired();
        builder.Entity<CompanyMenuPermission>().Property(x => x.MenuKey).HasMaxLength(60).IsRequired();
        builder.Entity<CompanyMenuPermission>().Property(x => x.UpdatedByUserId).HasMaxLength(450).IsRequired();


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
        builder.Entity<UmiMomMarketIntelligence>().HasAlternateKey(x => new { x.CompanyId, x.Id });
        builder.Entity<UmiMomMarketIntelligence>().Property(x => x.ProductCode).HasMaxLength(80).IsRequired();
        builder.Entity<UmiMomMarketIntelligence>().Property(x => x.ProductName).HasMaxLength(160).IsRequired();
        builder.Entity<UmiMomMarketIntelligence>().Property(x => x.MarketSegment).HasMaxLength(120).IsRequired();
        builder.Entity<UmiMomMarketIntelligence>().Property(x => x.RegionCode).HasMaxLength(40).IsRequired();
        builder.Entity<UmiMomMarketIntelligence>().Property(x => x.UnitCode).HasMaxLength(40).IsRequired();
        builder.Entity<UmiMomMarketIntelligence>().Property(x => x.ScenarioCode).HasMaxLength(20).IsRequired();
        builder.Entity<UmiMomMarketIntelligence>().Property(x => x.PriceBasis).HasMaxLength(120).IsRequired();
        builder.Entity<UmiMomMarketIntelligence>().Property(x => x.CurrencyCode).HasMaxLength(3).IsRequired();
        builder.Entity<UmiMomMarketIntelligence>().Property(x => x.SourceName).HasMaxLength(120).IsRequired();
        builder.Entity<UmiMomMarketIntelligence>().Property(x => x.SourceReference).HasMaxLength(500).IsRequired();
        builder.Entity<UmiMomMarketIntelligence>().Property(x => x.ModelVersion).HasMaxLength(80).IsRequired();
        builder.Entity<UmiMomMarketIntelligence>().Property(x => x.CreatedByUserId).HasMaxLength(450).IsRequired();
        builder.Entity<UmiMomMarketIntelligence>().Property(x => x.ForecastQuantity).HasPrecision(18, 4);
        builder.Entity<UmiMomMarketIntelligence>().Property(x => x.LowerQuantity).HasPrecision(18, 4);
        builder.Entity<UmiMomMarketIntelligence>().Property(x => x.UpperQuantity).HasPrecision(18, 4);
        builder.Entity<UmiMomMarketIntelligence>().Property(x => x.ExpectedNetPrice).HasPrecision(18, 4);
        builder.Entity<UmiMomMarketIntelligence>().Property(x => x.ConfidenceLevel).HasPrecision(9, 6);
        builder.Entity<UmiMomMarketIntelligence>().Property(x => x.DataQualityScore).HasPrecision(9, 6);
        foreach (var metric in new[] { "ForecastMae", "ForecastRmse", "ForecastWape", "ForecastBias" })
            builder.Entity<UmiMomMarketIntelligence>().Property<decimal?>(metric).HasPrecision(18, 6);
        builder.Entity<UmiMomMarketIntelligence>().Property(x => x.TrainingDataSnapshotHash).HasMaxLength(64);
        builder.Entity<UmiMomMarketIntelligence>().HasIndex(x => new { x.CompanyId, x.ProductCode, x.MarketSegment, x.PeriodStart, x.ModelVersion, x.ScenarioCode }).IsUnique();
        builder.Entity<UmiMomMarketIntelligence>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<UmiMomMarketIntelligence>().ToTable(t => t.HasCheckConstraint("CK_UmiMomMarketIntelligence_ForecastBand", "[LowerQuantity] >= 0 AND [ForecastQuantity] >= [LowerQuantity] AND [UpperQuantity] >= [ForecastQuantity] AND [PeriodEnd] >= [PeriodStart] AND [DataQualityScore] BETWEEN 0 AND 1 AND [ScenarioCode] IN ('BASE', 'LOW', 'HIGH', 'STRESS')"));

        builder.Entity<UmiMomSalesHistory>().HasAlternateKey(x => new { x.CompanyId, x.Id });
        builder.Entity<UmiMomSalesHistory>().Property(x => x.SoldQuantity).HasPrecision(18, 4);
        builder.Entity<UmiMomSalesHistory>().Property(x => x.DataQualityScore).HasPrecision(9, 6);
        builder.Entity<UmiMomSalesHistory>().Property(x => x.NetUnitPrice).HasPrecision(18, 4);
        builder.Entity<UmiMomSalesHistory>().HasIndex(x => new { x.CompanyId, x.ProductCode, x.MarketSegment, x.RegionCode, x.PeriodStart }).IsUnique();
        builder.Entity<UmiMomSalesHistory>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<UmiMomSalesHistory>().ToTable(t => t.HasCheckConstraint("CK_UmiMomSalesHistory_Valid", "[SoldQuantity] >= 0 AND ([NetUnitPrice] IS NULL OR [NetUnitPrice] >= 0) AND [DataQualityScore] BETWEEN 0 AND 1 AND [PeriodEnd] >= [PeriodStart]"));

        builder.Entity<UmiMomPriceObservation>().HasAlternateKey(x => new { x.CompanyId, x.Id });
        builder.Entity<UmiMomPriceObservation>().Property(x => x.ObservedUnitPrice).HasPrecision(18, 4);
        builder.Entity<UmiMomPriceObservation>().Property(x => x.VolumeQuantity).HasPrecision(18, 4);
        builder.Entity<UmiMomPriceObservation>().HasIndex(x => new { x.CompanyId, x.ProductCode, x.GradeSpecification, x.GeographyCode, x.CurrencyCode, x.ObservedOn });
        builder.Entity<UmiMomPriceObservation>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<UmiMomPriceObservation>().ToTable(t => t.HasCheckConstraint("CK_UmiMomPriceObservations_Valid", "[ObservedUnitPrice] > 0 AND ([VolumeQuantity] IS NULL OR [VolumeQuantity] > 0)"));
        builder.Entity<UmiMomOpportunityAssessment>().HasAlternateKey(x => new { x.CompanyId, x.Id });
        builder.Entity<UmiMomOpportunityAssessment>().Property(x => x.WinProbability).HasPrecision(9, 6);
        builder.Entity<UmiMomOpportunityAssessment>().Property(x => x.ExpectedRevenue).HasPrecision(18, 2);
        builder.Entity<UmiMomOpportunityAssessment>().Property(x => x.IncrementalVariableCost).HasPrecision(18, 2);
        builder.Entity<UmiMomOpportunityAssessment>().Property(x => x.AttributableFixedCost).HasPrecision(18, 2);
        builder.Entity<UmiMomOpportunityAssessment>().Property(x => x.OpportunityCost).HasPrecision(18, 2);
        builder.Entity<UmiMomOpportunityAssessment>().Property(x => x.ExpectedValue).HasPrecision(18, 2);
        builder.Entity<UmiMomOpportunityAssessment>().Property(x => x.ActionPriorityScore).HasPrecision(9, 4);
        builder.Entity<UmiMomOpportunityAssessment>().Property(x => x.FeatureSnapshotJson).HasMaxLength(4000).IsRequired();
        builder.Entity<UmiMomOpportunityAssessment>().Property(x => x.ModelVersion).HasMaxLength(80).IsRequired();
        builder.Entity<UmiMomOpportunityAssessment>().Property(x => x.AssessedByUserId).HasMaxLength(450).IsRequired();
        builder.Entity<UmiMomOpportunityAssessment>().HasOne<CrmOpportunity>().WithMany().HasForeignKey(x => new { x.CompanyId, x.CrmOpportunityId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<UmiMomOpportunityAssessment>().HasOne<UmiMomMarketIntelligence>().WithMany().HasForeignKey(x => new { x.CompanyId, x.MarketIntelligenceId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<UmiMomOpportunityAssessment>().HasIndex(x => new { x.CompanyId, x.CrmOpportunityId, x.AssessedAtUtc });
        builder.Entity<UmiMomOpportunityAssessment>().ToTable(t => t.HasCheckConstraint("CK_UmiMomOpportunityAssessments_Ranges", "[WinProbability] BETWEEN 0 AND 1 AND [ActionPriorityScore] BETWEEN 0 AND 100 AND [ExpectedRevenue] >= 0 AND [IncrementalVariableCost] >= 0 AND [AttributableFixedCost] >= 0 AND [OpportunityCost] >= 0"));
        builder.Entity<UmiMomOpportunityAssessment>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);

        builder.Entity<UmiMomOrderEvaluation>().HasAlternateKey(x => new { x.CompanyId, x.Id });
        builder.Entity<UmiMomOrderEvaluation>().Property(x => x.EvaluationCode).HasMaxLength(40).IsRequired();
        builder.Entity<UmiMomOrderEvaluation>().Property(x => x.CurrencyCode).HasMaxLength(3).IsRequired();
        builder.Entity<UmiMomOrderEvaluation>().Property(x => x.ModelVersion).HasMaxLength(80).IsRequired();
        builder.Entity<UmiMomOrderEvaluation>().Property(x => x.AssumptionsJson).HasMaxLength(4000).IsRequired();
        builder.Entity<UmiMomOrderEvaluation>().Property(x => x.CreatedByUserId).HasMaxLength(450).IsRequired();
        foreach (var property in new[] { "Revenue", "VariableMaterialCost", "VariableLaborCost", "VariableEnergyCost", "OtherVariableCost", "AttributableFixedCost", "OpportunityCost", "IncrementalFinanceCost", "ExpectedRiskLoss", "SharedOverheadDisclosure", "ContributionMargin", "IncrementalNetValue", "BreakEvenQuantity", "MarginOfSafetyPercent" })
            builder.Entity<UmiMomOrderEvaluation>().Property<decimal>(property).HasPrecision(18, 4);
        builder.Entity<UmiMomOrderEvaluation>().Property<decimal?>(x => x.NetPresentValue).HasPrecision(18, 4);
        builder.Entity<UmiMomOrderEvaluation>().Property<decimal?>(x => x.PeakCashDeficit).HasPrecision(18, 4);
        builder.Entity<UmiMomOrderEvaluation>().Property<decimal?>(x => x.WorkingCapitalNeed).HasPrecision(18, 4);
        builder.Entity<UmiMomOrderEvaluation>().HasOne<SalesOrder>().WithMany().HasForeignKey(x => new { x.CompanyId, x.SalesOrderId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<UmiMomOrderEvaluation>().HasOne<CrmOpportunity>().WithMany().HasForeignKey(x => new { x.CompanyId, x.CrmOpportunityId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<UmiMomOrderEvaluation>().HasIndex(x => new { x.CompanyId, x.EvaluationCode }).IsUnique();
        builder.Entity<UmiMomOrderEvaluation>().HasIndex(x => new { x.CompanyId, x.Status, x.CreatedAtUtc });
        builder.Entity<UmiMomOrderEvaluation>().ToTable(t => t.HasCheckConstraint("CK_UmiMomOrderEvaluations_NonNegativeInputs", "[Revenue] >= 0 AND [VariableMaterialCost] >= 0 AND [VariableLaborCost] >= 0 AND [VariableEnergyCost] >= 0 AND [OtherVariableCost] >= 0 AND [AttributableFixedCost] >= 0 AND [OpportunityCost] >= 0 AND [IncrementalFinanceCost] >= 0 AND [ExpectedRiskLoss] >= 0 AND [SharedOverheadDisclosure] >= 0"));
        builder.Entity<UmiMomOrderEvaluation>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);

        builder.Entity<UmiMomCashFlowProjection>().HasAlternateKey(x => new { x.CompanyId, x.Id });
        foreach (var property in new[] { "OpeningCash", "CertainInflows", "ProbabilisticInflows", "Outflows", "ClosingCash", "DiscountedNetCashFlow" })
            builder.Entity<UmiMomCashFlowProjection>().Property<decimal>(property).HasPrecision(18, 4);
        builder.Entity<UmiMomCashFlowProjection>().Property(x => x.DiscountRate).HasPrecision(18, 8);
        builder.Entity<UmiMomCashFlowProjection>().Property(x => x.ScenarioCode).HasMaxLength(40).IsRequired();
        builder.Entity<UmiMomCashFlowProjection>().HasOne(x => x.Evaluation).WithMany().HasForeignKey(x => new { x.CompanyId, x.EvaluationId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Cascade);
        builder.Entity<UmiMomCashFlowProjection>().HasIndex(x => new { x.CompanyId, x.EvaluationId, x.ScenarioCode, x.PeriodNumber }).IsUnique();
        builder.Entity<UmiMomCashFlowProjection>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<UmiMomCashFlowProjection>().ToTable(t => t.HasCheckConstraint("CK_UmiMomCashFlowProjections_Period", "[PeriodNumber] >= 1 AND [CertainInflows] >= 0 AND [ProbabilisticInflows] >= 0 AND [Outflows] >= 0 AND [DiscountRate] > -1"));

        builder.Entity<UmiMomInvestmentCase>().HasAlternateKey(x => new { x.CompanyId, x.Id });
        builder.Entity<UmiMomInvestmentCase>().Property(x => x.CaseCode).HasMaxLength(40).IsRequired();
        builder.Entity<UmiMomInvestmentCase>().Property(x => x.Title).HasMaxLength(180).IsRequired();
        builder.Entity<UmiMomInvestmentCase>().Property(x => x.CurrencyCode).HasMaxLength(3).IsRequired();
        builder.Entity<UmiMomInvestmentCase>().Property(x => x.DiscountRatePerPeriod).HasPrecision(18, 8);
        builder.Entity<UmiMomInvestmentCase>().Property(x => x.OpeningAvailableCash).HasPrecision(18, 4);
        builder.Entity<UmiMomInvestmentCase>().Property(x => x.CvarConfidence).HasPrecision(9, 6);
        builder.Entity<UmiMomInvestmentCase>().Property(x => x.ModelVersion).HasMaxLength(80).IsRequired();
        builder.Entity<UmiMomInvestmentCase>().Property(x => x.AssumptionsJson).HasMaxLength(8000).IsRequired();
        builder.Entity<UmiMomInvestmentCase>().Property(x => x.SourceSnapshotHash).HasMaxLength(64);
        builder.Entity<UmiMomInvestmentCase>().Property(x => x.CreatedByUserId).HasMaxLength(450).IsRequired();
        builder.Entity<UmiMomInvestmentCase>().HasIndex(x => new { x.CompanyId, x.CaseCode, x.Version }).IsUnique();
        builder.Entity<UmiMomInvestmentCase>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<UmiMomInvestmentCase>().ToTable(t => t.HasCheckConstraint("CK_UmiMomInvestmentCases_Ranges", "[Version] >= 1 AND [HorizonPeriods] >= 2 AND [DiscountRatePerPeriod] > -1 AND [CvarConfidence] > 0 AND [CvarConfidence] < 1 AND [OpeningAvailableCash] >= 0"));
        builder.Entity<UmiMomInvestmentScenario>().HasAlternateKey(x => new { x.CompanyId, x.Id });
        builder.Entity<UmiMomInvestmentScenario>().Property(x => x.ScenarioCode).HasMaxLength(40).IsRequired();
        builder.Entity<UmiMomInvestmentScenario>().Property(x => x.ScenarioName).HasMaxLength(120).IsRequired();
        builder.Entity<UmiMomInvestmentScenario>().Property(x => x.Probability).HasPrecision(9, 6);
        builder.Entity<UmiMomInvestmentScenario>().HasOne(x => x.InvestmentCase).WithMany(x => x.Scenarios).HasForeignKey(x => new { x.CompanyId, x.InvestmentCaseId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Cascade);
        builder.Entity<UmiMomInvestmentScenario>().HasIndex(x => new { x.CompanyId, x.InvestmentCaseId, x.ScenarioCode }).IsUnique();
        builder.Entity<UmiMomInvestmentScenario>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<UmiMomInvestmentScenario>().ToTable(t => t.HasCheckConstraint("CK_UmiMomInvestmentScenarios_Probability", "[Probability] > 0 AND [Probability] <= 1"));
        builder.Entity<UmiMomInvestmentPeriod>().HasAlternateKey(x => new { x.CompanyId, x.Id });
        foreach (var property in new[] { "Revenue", "VariableOperatingCost", "FixedOperatingCost", "CapitalExpenditure", "TaxPaid", "ChangeInWorkingCapital", "OtherNetCashFlow" })
            builder.Entity<UmiMomInvestmentPeriod>().Property<decimal>(property).HasPrecision(18, 4);
        builder.Entity<UmiMomInvestmentPeriod>().HasOne(x => x.Scenario).WithMany(x => x.Periods).HasForeignKey(x => new { x.CompanyId, x.ScenarioId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Cascade);
        builder.Entity<UmiMomInvestmentPeriod>().HasIndex(x => new { x.CompanyId, x.ScenarioId, x.PeriodNumber }).IsUnique();
        builder.Entity<UmiMomInvestmentPeriod>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<UmiMomInvestmentPeriod>().ToTable(t => t.HasCheckConstraint("CK_UmiMomInvestmentPeriods_NonNegativeDrivers", "[PeriodNumber] >= 1 AND [Revenue] >= 0 AND [VariableOperatingCost] >= 0 AND [FixedOperatingCost] >= 0 AND [CapitalExpenditure] >= 0 AND [TaxPaid] >= 0"));
        builder.Entity<UmiMomDecisionApproval>().HasAlternateKey(x => new { x.CompanyId, x.Id });
        builder.Entity<UmiMomDecisionApproval>().Property(x => x.SubjectType).HasMaxLength(80).IsRequired();
        builder.Entity<UmiMomDecisionApproval>().Property(x => x.ApproverUserId).HasMaxLength(450).IsRequired();
        builder.Entity<UmiMomDecisionApproval>().Property(x => x.ApproverRole).HasMaxLength(120).IsRequired();
        builder.Entity<UmiMomDecisionApproval>().Property(x => x.Reason).HasMaxLength(1000).IsRequired();
        builder.Entity<UmiMomDecisionApproval>().HasIndex(x => new { x.CompanyId, x.SubjectType, x.SubjectId, x.DecidedAtUtc });
        builder.Entity<UmiMomDecisionApproval>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<CrmOpportunityStageEvent>().HasAlternateKey(x => new { x.CompanyId, x.Id });
        builder.Entity<CrmOpportunityStageEvent>().Property(x => x.ChangedByUserId).HasMaxLength(450).IsRequired();
        builder.Entity<CrmOpportunityStageEvent>().Property(x => x.LossReason).HasMaxLength(500);
        builder.Entity<CrmOpportunityStageEvent>().Property(x => x.CurrencyCodeSnapshot).HasMaxLength(3);
        builder.Entity<CrmOpportunityStageEvent>().Property(x => x.SourceSnapshot).HasMaxLength(100);
        builder.Entity<CrmOpportunityStageEvent>().Property(x => x.AmountSnapshot).HasPrecision(18, 2);
        builder.Entity<CrmOpportunityStageEvent>().HasOne<CrmOpportunity>().WithMany().HasForeignKey(x => new { x.CompanyId, x.OpportunityId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<CrmOpportunityStageEvent>().HasIndex(x => new { x.CompanyId, x.OpportunityId, x.OccurredAtUtc });
        builder.Entity<CrmOpportunityStageEvent>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);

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
        builder.Entity<CorrespondenceRegistry>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<CorrespondenceLetter>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<CorrespondenceRoute>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<CorrespondenceAttachment>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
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
                 builder.Entity<CompanyIntegrationConnection>().Property(x => x.Name).HasMaxLength(120).IsRequired();
         builder.Entity<CompanyIntegrationConnection>().Property(x => x.Host).HasMaxLength(255).IsRequired();
         builder.Entity<CompanyIntegrationConnection>().Property(x => x.BaseDistinguishedName).HasMaxLength(512);
         builder.Entity<CompanyIntegrationConnection>().Property(x => x.UserPrincipalSuffix).HasMaxLength(255);
         builder.Entity<CompanyIntegrationConnection>().Property(x => x.EndpointUrl).HasMaxLength(1200);
         builder.Entity<CompanyIntegrationConnection>().Property(x => x.ProtectedSecret).HasMaxLength(4000);
         builder.Entity<CompanyIntegrationConnection>().Property(x => x.CreatedByUserId).HasMaxLength(450).IsRequired();
         builder.Entity<CompanyIntegrationConnection>().Property(x => x.LastTestSummary).HasMaxLength(600);
         builder.Entity<CompanyIntegrationConnection>().HasIndex(x => new { x.CompanyId, x.Name }).IsUnique();
         builder.Entity<CompanyIntegrationConnection>().HasIndex(x => new { x.CompanyId, x.Kind, x.IsEnabled });
         builder.Entity<CompanyIntegrationConnection>().HasOne<Company>().WithMany()
             .HasForeignKey(x => x.CompanyId).OnDelete(DeleteBehavior.Cascade);
         builder.Entity<CompanyIntegrationConnection>().ToTable(t => t.HasCheckConstraint(
             "CK_CompanyIntegrationConnections_Port", "[Port] >= (1) AND [Port] <= (65535)"));builder.Entity<CompanyModuleSetting>().HasIndex(x => new { x.CompanyId, x.ModuleKey }).IsUnique();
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


        // Project-control records are tenant-scoped and linked to their parent project
        // through composite keys so a record cannot point to another company's project.
        builder.Entity<ProjectPhase>().HasAlternateKey(x => new { x.CompanyId, x.Id });
        builder.Entity<ProjectPhase>().Property(x => x.Name).HasMaxLength(140).IsRequired();
        builder.Entity<ProjectPhase>().Property(x => x.Description).HasMaxLength(2000);
        builder.Entity<ProjectPhase>().Property(x => x.OwnerUserId).HasMaxLength(450).IsRequired();
        builder.Entity<ProjectPhase>().HasIndex(x => new { x.CompanyId, x.ProjectId, x.SequenceOrder });
        builder.Entity<ProjectPhase>().HasOne(x => x.Project).WithMany()
            .HasForeignKey(x => new { x.CompanyId, x.ProjectId })
            .HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Cascade);
        builder.Entity<ProjectMilestone>().Property(x => x.Title).HasMaxLength(160).IsRequired();
        builder.Entity<ProjectMilestone>().Property(x => x.Description).HasMaxLength(1000);
        builder.Entity<ProjectMilestone>().Property(x => x.OwnerUserId).HasMaxLength(450).IsRequired();
        builder.Entity<ProjectMilestone>().HasIndex(x => new { x.CompanyId, x.ProjectId, x.PlannedAt });
        builder.Entity<ProjectMilestone>().HasOne(x => x.Project).WithMany()
            .HasForeignKey(x => new { x.CompanyId, x.ProjectId })
            .HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Cascade);
        builder.Entity<ProjectMilestone>().HasOne(x => x.Phase).WithMany()
            .HasForeignKey(x => new { x.CompanyId, x.PhaseId })
            .HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<ProjectRisk>().Property(x => x.Title).HasMaxLength(160).IsRequired();
        builder.Entity<ProjectRisk>().Property(x => x.Description).HasMaxLength(2000);
        builder.Entity<ProjectRisk>().Property(x => x.ResponsePlan).HasMaxLength(2000);
        builder.Entity<ProjectRisk>().Property(x => x.OwnerUserId).HasMaxLength(450).IsRequired();
        builder.Entity<ProjectRisk>().Property(x => x.Status).HasMaxLength(32).IsRequired();
        builder.Entity<ProjectRisk>().HasIndex(x => new { x.CompanyId, x.ProjectId, x.Status, x.Impact, x.Probability });
        builder.Entity<ProjectRisk>().HasOne(x => x.Project).WithMany()
            .HasForeignKey(x => new { x.CompanyId, x.ProjectId })
            .HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Cascade);
        builder.Entity<ProjectBaseline>().Property(x => x.Name).HasMaxLength(140).IsRequired();
        builder.Entity<ProjectBaseline>().Property(x => x.CurrencyCode).HasMaxLength(3).IsRequired();
        builder.Entity<ProjectBaseline>().Property(x => x.Notes).HasMaxLength(2000);
        builder.Entity<ProjectBaseline>().Property(x => x.CreatedByUserId).HasMaxLength(450).IsRequired();
        builder.Entity<ProjectBaseline>().Property(x => x.ApprovedBudget).HasPrecision(18, 2);
        builder.Entity<ProjectBaseline>().HasIndex(x => new { x.CompanyId, x.ProjectId, x.Version }).IsUnique();
        builder.Entity<ProjectBaseline>().HasIndex(x => new { x.CompanyId, x.ProjectId }).IsUnique().HasFilter("[IsCurrent] = 1");
        builder.Entity<ProjectBaseline>().HasOne(x => x.Project).WithMany()
            .HasForeignKey(x => new { x.CompanyId, x.ProjectId })
            .HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Cascade);
        builder.Entity<ProjectProgressReport>().Property(x => x.CurrencyCode).HasMaxLength(3).IsRequired();
        builder.Entity<ProjectProgressReport>().Property(x => x.Notes).HasMaxLength(2000);
        builder.Entity<ProjectProgressReport>().Property(x => x.ReportedByUserId).HasMaxLength(450).IsRequired();
        builder.Entity<ProjectProgressReport>().Property(x => x.ActualCost).HasPrecision(18, 2);
        builder.Entity<ProjectProgressReport>().HasIndex(x => new { x.CompanyId, x.ProjectId, x.ReportDate });
        builder.Entity<ProjectProgressReport>().HasOne(x => x.Project).WithMany()
            .HasForeignKey(x => new { x.CompanyId, x.ProjectId })
            .HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Cascade);

        builder.Entity<PersonnelRecord>().Property(x => x.EmployeeNumber).HasMaxLength(32).IsRequired();
        builder.Entity<PersonnelRecord>().Property(x => x.FatherName).HasMaxLength(80);
        builder.Entity<PersonnelRecord>().Property(x => x.NationalCode).HasMaxLength(16);
        builder.Entity<PersonnelRecord>().Property(x => x.EmploymentType).HasMaxLength(80);
        builder.Entity<PersonnelRecord>().Property(x => x.MobilePhone).HasMaxLength(32);
        builder.Entity<PersonnelRecord>().Property(x => x.HomePhone).HasMaxLength(32);
        builder.Entity<PersonnelRecord>().Property(x => x.PersonalEmail).HasMaxLength(160);
        builder.Entity<PersonnelRecord>().Property(x => x.HomeAddress).HasMaxLength(1024);
        builder.Entity<PersonnelRecord>().Property(x => x.ExternalSource).HasMaxLength(32);
        builder.Entity<PersonnelRecord>().Property(x => x.ExternalEmployeeCode).HasMaxLength(32);
        builder.Entity<PersonnelRecord>().Property(x => x.FirstName).HasMaxLength(80).IsRequired();
        builder.Entity<PersonnelRecord>().Property(x => x.LastName).HasMaxLength(80).IsRequired();
        builder.Entity<PersonnelRecord>().Property(x => x.Department).HasMaxLength(100);
        builder.Entity<PersonnelRecord>().Property(x => x.PositionTitle).HasMaxLength(100);
        builder.Entity<PersonnelRecord>().Property(x => x.WorkEmail).HasMaxLength(160);
        builder.Entity<PersonnelRecord>().Property(x => x.WorkPhone).HasMaxLength(32);
        builder.Entity<PersonnelRecord>().Property(x => x.Notes).HasMaxLength(1000);
        builder.Entity<PersonnelRecord>().HasAlternateKey(x => new { x.CompanyId, x.Id });
        builder.Entity<PersonnelRecord>().HasIndex(x => new { x.CompanyId, x.EmployeeNumber }).IsUnique();
        builder.Entity<PersonnelRecord>().HasIndex(x => new { x.CompanyId, x.ExternalSource, x.ExternalRecordId }).IsUnique()
            .HasFilter("[ExternalSource] IS NOT NULL AND [ExternalRecordId] IS NOT NULL");
        builder.Entity<PersonnelRecord>().HasIndex(x => new { x.CompanyId, x.ExternalSource, x.ExternalEmployeeCode }).IsUnique()
            .HasFilter("[ExternalSource] IS NOT NULL AND [ExternalEmployeeCode] IS NOT NULL");
        builder.Entity<PersonnelEmploymentOrder>().Property(x => x.OrderNumber).HasMaxLength(40).IsRequired();
        builder.Entity<PersonnelEmploymentOrder>().Property(x => x.Department).HasMaxLength(100).IsRequired();
        builder.Entity<PersonnelEmploymentOrder>().Property(x => x.PositionTitle).HasMaxLength(100).IsRequired();
        builder.Entity<PersonnelEmploymentOrder>().Property(x => x.JobTitle).HasMaxLength(100);
        builder.Entity<PersonnelEmploymentOrder>().Property(x => x.EmploymentType).HasMaxLength(80);
        builder.Entity<PersonnelEmploymentOrder>().Property(x => x.Notes).HasMaxLength(1000);
        builder.Entity<PersonnelEmploymentOrder>().Property(x => x.CreatedByUserId).HasMaxLength(450).IsRequired();
        builder.Entity<PersonnelEmploymentOrder>().HasAlternateKey(x => new { x.CompanyId, x.Id });
        builder.Entity<PersonnelEmploymentOrder>().HasIndex(x => new { x.CompanyId, x.PersonnelId, x.EffectiveDate });
        builder.Entity<PersonnelEmploymentOrder>().HasOne<PersonnelRecord>().WithMany()
            .HasForeignKey(x => new { x.CompanyId, x.PersonnelId })
            .HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<PersonnelLeaveRequest>().Property(x => x.LeaveType).HasMaxLength(40).IsRequired();
        builder.Entity<PersonnelLeaveRequest>().Property(x => x.Reason).HasMaxLength(1000).IsRequired();
        builder.Entity<PersonnelLeaveRequest>().Property(x => x.RequestedByUserId).HasMaxLength(450).IsRequired();
        builder.Entity<PersonnelLeaveRequest>().Property(x => x.ReviewedByUserId).HasMaxLength(450);
        builder.Entity<PersonnelLeaveRequest>().Property(x => x.ReviewNote).HasMaxLength(1000);
        builder.Entity<PersonnelLeaveRequest>().Property(x => x.RequestedDays).HasPrecision(6, 2);
        builder.Entity<PersonnelLeaveRequest>().HasAlternateKey(x => new { x.CompanyId, x.Id });
        builder.Entity<PersonnelLeaveRequest>().HasIndex(x => new { x.CompanyId, x.PersonnelId, x.Status, x.StartDate });
        builder.Entity<PersonnelLeaveRequest>().HasOne<PersonnelRecord>().WithMany()
            .HasForeignKey(x => new { x.CompanyId, x.PersonnelId })
            .HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        // Fail-closed: tenant-owned records are invisible without a validated active company.
        builder.Entity<ServiceRequest>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<WorkProject>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<ProjectTask>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<ProjectMember>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<ProjectPhase>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<ProjectMilestone>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<ProjectRisk>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<ProjectBaseline>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<ProjectProgressReport>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<CompanyModuleSetting>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<PortalNotification>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<PortalNote>().Property(x => x.UserId).HasMaxLength(450).IsRequired();
        builder.Entity<PortalNote>().Property(x => x.Title).HasMaxLength(160).IsRequired();
        builder.Entity<PortalNote>().Property(x => x.Body).HasMaxLength(4000).IsRequired();
        builder.Entity<PortalNote>().HasIndex(x => new { x.CompanyId, x.UserId, x.IsCompleted, x.ReminderAtUtc });
        builder.Entity<PortalNote>().HasIndex(x => new { x.CompanyId, x.UserId, x.ReminderAtUtc }).HasFilter("[ReminderAtUtc] IS NOT NULL");
        builder.Entity<PortalNote>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<PortalDirectMessage>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<PortalMessageAttachment>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<PortalActivityLog>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<PortalActivityLog>().HasIndex(x => new { x.CompanyId, x.OccurredAt });
        builder.Entity<PortalActivityLogArchive>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<PortalActivityLogArchive>().HasIndex(x => new { x.CompanyId, x.OccurredAt });
        builder.Entity<PortalActivityLogArchive>().HasIndex(x => x.OriginalActivityLogId).IsUnique();

        builder.Entity<CrmContact>().HasAlternateKey(x => new { x.CompanyId, x.Id });
        builder.Entity<CrmContact>().Property(x => x.FullName).HasMaxLength(160).IsRequired();
        builder.Entity<CrmContact>().Property(x => x.JobTitle).HasMaxLength(120);
        builder.Entity<CrmContact>().Property(x => x.Department).HasMaxLength(120);
        builder.Entity<CrmContact>().Property(x => x.Phone).HasMaxLength(40);
        builder.Entity<CrmContact>().Property(x => x.Mobile).HasMaxLength(40);
        builder.Entity<CrmContact>().Property(x => x.Email).HasMaxLength(254);
        builder.Entity<CrmContact>().Property(x => x.Notes).HasMaxLength(2000);
        builder.Entity<CrmContact>().HasIndex(x => new { x.CompanyId, x.CustomerId, x.FullName });
        builder.Entity<CrmContact>().HasOne<CrmCustomer>().WithMany()
            .HasForeignKey(x => new { x.CompanyId, x.CustomerId })
            .HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<CrmContact>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);

        builder.Entity<CrmCustomerProfile>(entity =>
        {
            entity.HasKey(x => new { x.CompanyId, x.CustomerId });
            entity.Property(x => x.Mobile).HasMaxLength(255);
            entity.Property(x => x.Fax).HasMaxLength(64);
            entity.Property(x => x.Website).HasMaxLength(255);
            entity.Property(x => x.AddressLine1).HasMaxLength(1024);
            entity.Property(x => x.AddressLine2).HasMaxLength(1024);
            entity.Property(x => x.PostalCode).HasMaxLength(32);
            entity.Property(x => x.Country).HasMaxLength(64);
            entity.Property(x => x.Province).HasMaxLength(32);
            entity.Property(x => x.City).HasMaxLength(32);
            entity.Property(x => x.Township).HasMaxLength(32);
            entity.Property(x => x.Zone).HasMaxLength(32);
            entity.Property(x => x.EconomicCode).HasMaxLength(64);
            entity.Property(x => x.RegistrationCode).HasMaxLength(64);
            entity.Property(x => x.BuyerNationalId).HasMaxLength(12);
            entity.Property(x => x.ManufacturerNumber).HasMaxLength(64);
            entity.Property(x => x.CeoEmail).HasMaxLength(255);
            entity.Property(x => x.FinanceEmail).HasMaxLength(255);
            entity.Property(x => x.SalesEmail).HasMaxLength(255);
            entity.Property(x => x.WhatsApp).HasMaxLength(64);
            entity.Property(x => x.Telegram).HasMaxLength(255);
            entity.Property(x => x.LinkedIn).HasMaxLength(255);
            entity.Property(x => x.Facebook).HasMaxLength(255);
            entity.Property(x => x.Instagram).HasMaxLength(255);
            entity.Property(x => x.TaxProvinceCode).HasMaxLength(8);
            entity.Property(x => x.TaxTownshipCode).HasMaxLength(8);
            entity.Property(x => x.TaxCityCode).HasMaxLength(8);
            entity.Property(x => x.TaxValidationCode).HasMaxLength(64);
            entity.Property(x => x.TaxBranchCode).HasMaxLength(10);
            entity.HasOne<CrmCustomer>().WithOne().HasForeignKey<CrmCustomerProfile>(x => new { x.CompanyId, x.CustomerId })
                .HasPrincipalKey<CrmCustomer>(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Cascade);
            entity.HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        });

        builder.Entity<CrmExternalMapping>(entity =>
        {
            entity.HasAlternateKey(x => new { x.CompanyId, x.Id });
            entity.Property(x => x.SourceSystem).HasMaxLength(40).IsRequired();
            entity.Property(x => x.SourceEntityType).HasMaxLength(80).IsRequired();
            entity.Property(x => x.ExternalPartition).HasMaxLength(64).IsRequired();
            entity.Property(x => x.ExternalId).HasMaxLength(128).IsRequired();
            entity.Property(x => x.TargetEntityType).HasMaxLength(80).IsRequired();
            entity.Property(x => x.ExternalVersion).HasMaxLength(128);
            entity.Property(x => x.LastPayloadHash).HasMaxLength(128);
            entity.HasIndex(x => new { x.CompanyId, x.SourceSystem, x.SourceEntityType, x.ExternalPartition, x.ExternalId }).IsUnique();
            entity.HasIndex(x => new { x.CompanyId, x.TargetEntityType, x.TargetEntityId });
            entity.HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        });

        builder.Entity<CrmSyncRun>(entity =>
        {
            entity.HasAlternateKey(x => new { x.CompanyId, x.Id });
            entity.Property(x => x.SourceSystem).HasMaxLength(40).IsRequired();
            entity.Property(x => x.Direction).HasMaxLength(16).IsRequired();
            entity.Property(x => x.Trigger).HasMaxLength(32).IsRequired();
            entity.Property(x => x.RequestedByUserId).HasMaxLength(450).IsRequired();
            entity.Property(x => x.CorrelationId).HasMaxLength(128);
            entity.Property(x => x.ErrorSummary).HasMaxLength(2000);
            entity.HasIndex(x => new { x.CompanyId, x.SourceSystem, x.Status, x.StartedAtUtc });
            entity.HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        });

        builder.Entity<CrmSyncItem>(entity =>
        {
            entity.Property(x => x.SourceEntityType).HasMaxLength(80).IsRequired();
            entity.Property(x => x.ExternalPartition).HasMaxLength(64).IsRequired();
            entity.Property(x => x.ExternalId).HasMaxLength(128).IsRequired();
            entity.Property(x => x.TargetEntityType).HasMaxLength(80).IsRequired();
            entity.Property(x => x.Operation).HasMaxLength(24).IsRequired();
            entity.Property(x => x.PayloadHash).HasMaxLength(128);
            entity.Property(x => x.ErrorCode).HasMaxLength(80);
            entity.Property(x => x.ErrorMessage).HasMaxLength(2000);
            entity.HasIndex(x => new { x.CompanyId, x.SyncRunId, x.SourceEntityType, x.ExternalPartition, x.ExternalId }).IsUnique();
            entity.HasIndex(x => new { x.CompanyId, x.Status, x.StartedAtUtc });
            entity.HasOne<CrmSyncRun>().WithMany().HasForeignKey(x => new { x.CompanyId, x.SyncRunId })
                .HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            entity.HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        });

        builder.Entity<CrmContactCustomerLink>().HasKey(x => new { x.CompanyId, x.ContactId, x.CustomerId });
        builder.Entity<CrmContactCustomerLink>().Property(x => x.CreatedByUserId).HasMaxLength(450).IsRequired();
        builder.Entity<CrmContactCustomerLink>().HasIndex(x => new { x.CompanyId, x.ContactId }).IsUnique().HasFilter("[IsPrimary] = 1");
        builder.Entity<CrmContactCustomerLink>().HasOne<CrmContact>().WithMany()
            .HasForeignKey(x => new { x.CompanyId, x.ContactId })
            .HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Cascade);
        builder.Entity<CrmContactCustomerLink>().HasOne<CrmCustomer>().WithMany()
            .HasForeignKey(x => new { x.CompanyId, x.CustomerId })
            .HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<CrmContactCustomerLink>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);


        builder.Entity<CrmContactGroup>().HasAlternateKey(x => new { x.CompanyId, x.Id });
        builder.Entity<CrmContactGroup>().Property(x => x.Name).HasMaxLength(120).IsRequired();
        builder.Entity<CrmContactGroup>().Property(x => x.Description).HasMaxLength(500);
        builder.Entity<CrmContactGroup>().Property(x => x.CreatedByUserId).HasMaxLength(450).IsRequired();
        builder.Entity<CrmContactGroup>().HasIndex(x => new { x.CompanyId, x.Name }).IsUnique();
        builder.Entity<CrmContactGroup>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);

        builder.Entity<CrmContactGroupMember>().HasKey(x => new { x.CompanyId, x.ContactGroupId, x.ContactId });
        builder.Entity<CrmContactGroupMember>().Property(x => x.AddedByUserId).HasMaxLength(450).IsRequired();
        builder.Entity<CrmContactGroupMember>().HasOne<CrmContactGroup>().WithMany()
            .HasForeignKey(x => new { x.CompanyId, x.ContactGroupId })
            .HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Cascade);
        builder.Entity<CrmContactGroupMember>().HasOne<CrmContact>().WithMany()
            .HasForeignKey(x => new { x.CompanyId, x.ContactId })
            .HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Cascade);
        builder.Entity<CrmContactGroupMember>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);

        builder.Entity<CrmCustomer>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<ServiceRequestMessage>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<ServiceRequestSlaPolicy>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<CompanyMenuPermission>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<SalesOrder>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<SalesOrderLine>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<SalesOrderEvent>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<CrmQuotation>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<CrmQuotationLine>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<CrmQuotationTechnicalSpecification>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<CrmQuotationAuditEvent>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<CrmQuotationApproval>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<InventoryItem>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<WarehouseLocation>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<InventoryMovement>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<InventoryLot>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<InventoryValuationLayer>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<InventoryValuationAllocation>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<InventoryValuationTransferLine>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<InventoryValuationTransferReversal>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<InventoryCategory>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<InventoryUnit>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<InventoryUnitConversion>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<InventoryCount>().HasAlternateKey(x => new { x.CompanyId, x.Id });
        builder.Entity<InventoryCount>().HasIndex(x => new { x.CompanyId, x.CountNumber }).IsUnique();
        builder.Entity<InventoryCount>().HasIndex(x => new { x.CompanyId, x.WarehouseLocationId }).IsUnique().HasFilter("[Status] = 1");
        builder.Entity<InventoryCount>().Property(x => x.CountNumber).HasMaxLength(32).IsRequired();
        builder.Entity<InventoryCount>().Property(x => x.Notes).HasMaxLength(1000);
        builder.Entity<InventoryCount>().Property(x => x.CreatedByUserId).HasMaxLength(450).IsRequired();
        builder.Entity<InventoryCount>().Property(x => x.ApprovedByUserId).HasMaxLength(450);
        builder.Entity<InventoryCount>().HasOne(x => x.WarehouseLocation).WithMany()
            .HasForeignKey(x => new { x.CompanyId, x.WarehouseLocationId })
            .HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<InventoryCountLine>().HasAlternateKey(x => new { x.CompanyId, x.Id });
        builder.Entity<InventoryCountLine>().Property(x => x.BookQuantity).HasPrecision(18, 6);
        builder.Entity<InventoryCountLine>().Property(x => x.CountedQuantity).HasPrecision(18, 6);
        builder.Entity<InventoryCountLine>().Property(x => x.Notes).HasMaxLength(500);
        builder.Entity<InventoryCountLine>().HasIndex(x => new { x.CompanyId, x.InventoryCountId, x.InventoryItemId }).IsUnique();
        builder.Entity<InventoryCountLine>().HasOne(x => x.InventoryCount).WithMany(x => x.Lines)
            .HasForeignKey(x => new { x.CompanyId, x.InventoryCountId })
            .HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Cascade);
        builder.Entity<InventoryCountLine>().HasOne(x => x.InventoryItem).WithMany()
            .HasForeignKey(x => new { x.CompanyId, x.InventoryItemId })
            .HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<InventoryCount>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<InventoryRequest>().HasAlternateKey(x=>new{x.CompanyId,x.Id});
        builder.Entity<InventoryRequest>().HasIndex(x=>new{x.CompanyId,x.RequestNumber}).IsUnique();
        builder.Entity<InventoryRequest>().Property(x=>x.RequestNumber).HasMaxLength(48).IsRequired();
        builder.Entity<InventoryRequest>().Property(x=>x.RequesterUserId).HasMaxLength(450).IsRequired();
        builder.Entity<InventoryRequest>().Property(x=>x.Purpose).HasMaxLength(300).IsRequired();
        builder.Entity<InventoryRequest>().Property(x=>x.ReviewedByUserId).HasMaxLength(450);
        builder.Entity<InventoryRequest>().Property(x=>x.ReviewComment).HasMaxLength(1000);
        builder.Entity<InventoryRequest>().HasOne(x=>x.WarehouseLocation).WithMany().HasForeignKey(x=>new{x.CompanyId,x.WarehouseLocationId}).HasPrincipalKey(x=>new{x.CompanyId,x.Id}).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<InventoryRequestLine>().HasAlternateKey(x=>new{x.CompanyId,x.Id});
        builder.Entity<InventoryRequestLine>().Property(x=>x.RequestedQuantity).HasPrecision(18,6);
        builder.Entity<InventoryRequestLine>().HasIndex(x=>new{x.CompanyId,x.InventoryRequestId,x.LineNumber}).IsUnique();
        builder.Entity<InventoryRequestLine>().HasIndex(x=>new{x.CompanyId,x.InventoryRequestId,x.InventoryItemId}).IsUnique();
        builder.Entity<InventoryRequestLine>().HasOne(x=>x.InventoryRequest).WithMany(x=>x.Lines).HasForeignKey(x=>new{x.CompanyId,x.InventoryRequestId}).HasPrincipalKey(x=>new{x.CompanyId,x.Id}).OnDelete(DeleteBehavior.Cascade);
        builder.Entity<InventoryRequestLine>().HasOne(x=>x.InventoryItem).WithMany().HasForeignKey(x=>new{x.CompanyId,x.InventoryItemId}).HasPrincipalKey(x=>new{x.CompanyId,x.Id}).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<InventoryRequestLine>().ToTable(t=>t.HasCheckConstraint("CK_InventoryRequestLines_Quantity_Positive","[RequestedQuantity] > (0)"));
        builder.Entity<InventoryReservation>().HasAlternateKey(x=>new{x.CompanyId,x.Id});
        builder.Entity<InventoryReservation>().Property(x=>x.Quantity).HasPrecision(18,6);
        builder.Entity<InventoryReservation>().Property(x=>x.CreatedByUserId).HasMaxLength(450).IsRequired();
        builder.Entity<InventoryReservation>().Property(x=>x.ReleasedByUserId).HasMaxLength(450);
        builder.Entity<InventoryReservation>().HasIndex(x=>new{x.CompanyId,x.InventoryItemId,x.WarehouseLocationId,x.Status});
        builder.Entity<InventoryReservation>().HasIndex(x=>new{x.CompanyId,x.InventoryRequestLineId}).IsUnique();
        builder.Entity<InventoryReservation>().HasOne(x=>x.InventoryRequest).WithMany().HasForeignKey(x=>new{x.CompanyId,x.InventoryRequestId}).HasPrincipalKey(x=>new{x.CompanyId,x.Id}).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<InventoryReservation>().HasOne(x=>x.InventoryRequestLine).WithMany(x=>x.Reservations).HasForeignKey(x=>new{x.CompanyId,x.InventoryRequestLineId}).HasPrincipalKey(x=>new{x.CompanyId,x.Id}).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<InventoryReservation>().HasOne(x=>x.InventoryItem).WithMany().HasForeignKey(x=>new{x.CompanyId,x.InventoryItemId}).HasPrincipalKey(x=>new{x.CompanyId,x.Id}).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<InventoryReservation>().HasOne(x=>x.WarehouseLocation).WithMany().HasForeignKey(x=>new{x.CompanyId,x.WarehouseLocationId}).HasPrincipalKey(x=>new{x.CompanyId,x.Id}).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<InventoryReservation>().ToTable(t=>t.HasCheckConstraint("CK_InventoryReservations_Quantity_Positive","[Quantity] > (0)"));
        builder.Entity<InventoryRequest>().HasQueryFilter(x=>CurrentCompanyId!=null&&x.CompanyId==CurrentCompanyId);
        builder.Entity<InventoryRequestLine>().HasQueryFilter(x=>CurrentCompanyId!=null&&x.CompanyId==CurrentCompanyId);
        builder.Entity<InventoryReservation>().HasQueryFilter(x=>CurrentCompanyId!=null&&x.CompanyId==CurrentCompanyId);
        builder.Entity<InventoryCountLine>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<InventoryBin>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<ProcurementSupplier>().HasAlternateKey(x => new { x.CompanyId, x.Id });
        builder.Entity<ProcurementSupplier>().HasIndex(x => new { x.CompanyId, x.SupplierCode }).IsUnique();
        builder.Entity<ProcurementSupplier>().HasIndex(x => new { x.CompanyId, x.NationalId });
        builder.Entity<ProcurementSupplier>().Property(x => x.CreatedByUserId).HasMaxLength(450).IsRequired();
        builder.Entity<ProcurementSupplier>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<PurchaseRequest>().HasAlternateKey(x => new { x.CompanyId, x.Id });
        builder.Entity<PurchaseRequest>().HasIndex(x => new { x.CompanyId, x.RequestNumber }).IsUnique();
        builder.Entity<PurchaseRequest>().HasIndex(x => new { x.CompanyId, x.Status, x.RequiredByDate });
        builder.Entity<PurchaseRequest>().Property(x => x.Purpose).IsRequired();
        builder.Entity<PurchaseRequest>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<PurchaseRequestLine>().HasAlternateKey(x => new { x.CompanyId, x.Id });
        builder.Entity<PurchaseRequestLine>().HasIndex(x => new { x.CompanyId, x.PurchaseRequestId, x.LineNumber }).IsUnique();
        builder.Entity<PurchaseRequestLine>().Property(x => x.RequestedQuantity).HasPrecision(18, 6);
        builder.Entity<PurchaseRequestLine>().Property(x => x.EstimatedUnitPrice).HasPrecision(18, 6);
        builder.Entity<PurchaseRequestLine>().HasOne(x => x.PurchaseRequest).WithMany(x => x.Lines)
            .HasForeignKey(x => new { x.CompanyId, x.PurchaseRequestId })
            .HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Cascade);
        builder.Entity<PurchaseRequestLine>().HasOne(x => x.InventoryItem).WithMany()
            .HasForeignKey(x => new { x.CompanyId, x.InventoryItemId })
            .HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<PurchaseRequestLine>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<ProcurementRfq>().HasAlternateKey(x => new { x.CompanyId, x.Id });
        builder.Entity<ProcurementRfq>().HasIndex(x => new { x.CompanyId, x.RfqNumber }).IsUnique();
        builder.Entity<ProcurementRfq>().HasIndex(x => new { x.CompanyId, x.PurchaseRequestId }).IsUnique();
        builder.Entity<ProcurementRfq>().HasOne<PurchaseRequest>().WithMany().HasForeignKey(x => new { x.CompanyId, x.PurchaseRequestId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<ProcurementRfq>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<ProcurementRfqInvitation>().HasAlternateKey(x => new { x.CompanyId, x.Id });
        builder.Entity<ProcurementRfqInvitation>().HasIndex(x => new { x.CompanyId, x.RfqId, x.SupplierId }).IsUnique();
        builder.Entity<ProcurementRfqInvitation>().HasOne(x => x.Rfq).WithMany(x => x.Invitations).HasForeignKey(x => new { x.CompanyId, x.RfqId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Cascade);
        builder.Entity<ProcurementRfqInvitation>().HasOne(x => x.Supplier).WithMany().HasForeignKey(x => new { x.CompanyId, x.SupplierId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<ProcurementRfqInvitation>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<ProcurementQuotation>().HasAlternateKey(x => new { x.CompanyId, x.Id });
        builder.Entity<ProcurementQuotation>().HasIndex(x => new { x.CompanyId, x.RfqId, x.SupplierId }).IsUnique();
        builder.Entity<ProcurementQuotation>().Property(x => x.CurrencyCode).HasMaxLength(3).IsRequired();
        builder.Entity<ProcurementQuotation>().HasOne<ProcurementRfq>().WithMany(x => x.Quotations).HasForeignKey(x => new { x.CompanyId, x.RfqId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<ProcurementQuotation>().HasOne<ProcurementSupplier>().WithMany().HasForeignKey(x => new { x.CompanyId, x.SupplierId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<ProcurementQuotation>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<ProcurementQuotationLine>().HasAlternateKey(x => new { x.CompanyId, x.Id });
        builder.Entity<ProcurementQuotationLine>().HasIndex(x => new { x.CompanyId, x.QuotationId, x.PurchaseRequestLineId }).IsUnique();
        builder.Entity<ProcurementQuotationLine>().Property(x => x.UnitPrice).HasPrecision(18, 6);
        builder.Entity<ProcurementQuotationLine>().Property(x => x.DiscountAmount).HasPrecision(18, 6);
        builder.Entity<ProcurementQuotationLine>().Property(x => x.TaxAmount).HasPrecision(18, 6);
        builder.Entity<ProcurementQuotationLine>().Property(x => x.LeadTimeDays).HasPrecision(10, 2);
        builder.Entity<ProcurementQuotationLine>().HasOne(x => x.Quotation).WithMany(x => x.Lines).HasForeignKey(x => new { x.CompanyId, x.QuotationId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Cascade);
        builder.Entity<ProcurementQuotationLine>().HasOne(x => x.PurchaseRequestLine).WithMany().HasForeignKey(x => new { x.CompanyId, x.PurchaseRequestLineId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<ProcurementQuotationLine>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<PurchaseOrder>().HasAlternateKey(x => new { x.CompanyId, x.Id });
        builder.Entity<PurchaseOrder>().HasIndex(x => new { x.CompanyId, x.OrderNumber }).IsUnique();
        builder.Entity<PurchaseOrder>().HasIndex(x => new { x.CompanyId, x.Status, x.CreatedAtUtc });
        builder.Entity<PurchaseOrder>().HasOne<ProcurementRfq>().WithMany().HasForeignKey(x => new { x.CompanyId, x.RfqId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<PurchaseOrder>().HasOne<ProcurementQuotation>().WithMany().HasForeignKey(x => new { x.CompanyId, x.QuotationId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<PurchaseOrder>().HasOne<ProcurementSupplier>().WithMany().HasForeignKey(x => new { x.CompanyId, x.SupplierId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<PurchaseOrder>().HasOne<PurchaseRequest>().WithMany().HasForeignKey(x => new { x.CompanyId, x.PurchaseRequestId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<PurchaseOrder>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<PurchaseOrderLine>().HasAlternateKey(x => new { x.CompanyId, x.Id });
        builder.Entity<PurchaseOrderLine>().HasIndex(x => new { x.CompanyId, x.PurchaseOrderId, x.PurchaseRequestLineId }).IsUnique();
        builder.Entity<PurchaseOrderLine>().Property(x => x.OrderedQuantity).HasPrecision(18, 6);
        builder.Entity<PurchaseOrderLine>().Property(x => x.ReceivedQuantity).HasPrecision(18, 6);
        builder.Entity<PurchaseOrderLine>().Property(x => x.UnitPrice).HasPrecision(18, 6);
        builder.Entity<PurchaseOrderLine>().Property(x => x.DiscountAmount).HasPrecision(18, 6);
        builder.Entity<PurchaseOrderLine>().Property(x => x.TaxAmount).HasPrecision(18, 6);
        builder.Entity<PurchaseOrderLine>().HasOne(x => x.PurchaseOrder).WithMany(x => x.Lines).HasForeignKey(x => new { x.CompanyId, x.PurchaseOrderId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Cascade);
        builder.Entity<PurchaseOrderLine>().HasOne<PurchaseRequestLine>().WithMany().HasForeignKey(x => new { x.CompanyId, x.PurchaseRequestLineId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<PurchaseOrderLine>().HasOne<ProcurementQuotationLine>().WithMany().HasForeignKey(x => new { x.CompanyId, x.QuotationLineId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<PurchaseOrderLine>().HasOne<InventoryItem>().WithMany().HasForeignKey(x => new { x.CompanyId, x.InventoryItemId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<PurchaseOrderLine>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<ProcurementGoodsReceipt>().HasAlternateKey(x => new { x.CompanyId, x.Id });
        builder.Entity<ProcurementGoodsReceipt>().HasIndex(x => new { x.CompanyId, x.ReceiptNumber }).IsUnique();
        builder.Entity<ProcurementGoodsReceipt>().HasIndex(x => new { x.CompanyId, x.PurchaseOrderId, x.ReceivedAtUtc });
        builder.Entity<ProcurementGoodsReceipt>().HasOne<PurchaseOrder>().WithMany().HasForeignKey(x => new { x.CompanyId, x.PurchaseOrderId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<ProcurementGoodsReceipt>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<ProcurementGoodsReceiptLine>().HasAlternateKey(x => new { x.CompanyId, x.Id });
        builder.Entity<ProcurementGoodsReceiptLine>().HasIndex(x => new { x.CompanyId, x.ReceiptId, x.PurchaseOrderLineId }).IsUnique();
        builder.Entity<ProcurementGoodsReceiptLine>().Property(x => x.Quantity).HasPrecision(18, 6);
        builder.Entity<ProcurementGoodsReceiptLine>().Property(x => x.UnitCost).HasPrecision(18, 6);
        builder.Entity<ProcurementGoodsReceiptLine>().HasOne<ProcurementGoodsReceipt>().WithMany(x => x.Lines).HasForeignKey(x => new { x.CompanyId, x.ReceiptId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Cascade);
        builder.Entity<ProcurementGoodsReceiptLine>().HasOne<PurchaseOrderLine>().WithMany().HasForeignKey(x => new { x.CompanyId, x.PurchaseOrderLineId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<ProcurementGoodsReceiptLine>().HasOne<InventoryLot>().WithMany().HasForeignKey(x => new { x.CompanyId, x.InventoryItemId, x.InventoryLotId }).HasPrincipalKey(x => new { x.CompanyId, x.InventoryItemId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<ProcurementGoodsReceiptLine>().HasOne<InventoryMovement>().WithMany().HasForeignKey(x => new { x.CompanyId, x.InventoryMovementId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<ProcurementGoodsReceiptLine>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<ProcurementServiceAcceptance>().HasAlternateKey(x => new { x.CompanyId, x.Id });
        builder.Entity<ProcurementServiceAcceptance>().HasIndex(x => new { x.CompanyId, x.PurchaseOrderLineId }).IsUnique();
        builder.Entity<ProcurementServiceAcceptance>().Property(x => x.AcceptanceEvidence).HasMaxLength(2000).IsRequired();
        builder.Entity<ProcurementServiceAcceptance>().HasOne<PurchaseOrderLine>().WithMany().HasForeignKey(x => new { x.CompanyId, x.PurchaseOrderLineId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<ProcurementServiceAcceptance>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<SupplierInvoice>().HasAlternateKey(x => new { x.CompanyId, x.Id });
        builder.Entity<SupplierInvoice>().HasIndex(x => new { x.CompanyId, x.SupplierId, x.SupplierInvoiceNumber }).IsUnique().HasFilter("[Status] <> 4");
        builder.Entity<SupplierInvoice>().HasIndex(x => new { x.CompanyId, x.PurchaseOrderId, x.Status, x.InvoiceDateUtc });
        builder.Entity<SupplierInvoice>().Property(x => x.SupplierInvoiceNumber).HasMaxLength(80).IsRequired();
        builder.Entity<SupplierInvoice>().Property(x => x.CurrencyCode).HasMaxLength(3).IsRequired();
        builder.Entity<SupplierInvoice>().Property(x => x.Subtotal).HasPrecision(18, 2);
        builder.Entity<SupplierInvoice>().Property(x => x.DiscountTotal).HasPrecision(18, 2);
        builder.Entity<SupplierInvoice>().Property(x => x.TaxTotal).HasPrecision(18, 2);
        builder.Entity<SupplierInvoice>().Property(x => x.TotalAmount).HasPrecision(18, 2);
        builder.Entity<SupplierInvoice>().HasOne<ProcurementSupplier>().WithMany().HasForeignKey(x => new { x.CompanyId, x.SupplierId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<SupplierInvoice>().HasOne<PurchaseOrder>().WithMany().HasForeignKey(x => new { x.CompanyId, x.PurchaseOrderId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<SupplierInvoice>().HasOne<FinanceJournal>().WithMany().HasForeignKey(x => new { x.CompanyId, x.FinanceJournalId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<SupplierInvoice>().HasIndex(x => new { x.CompanyId, x.FinanceJournalId }).IsUnique().HasFilter("[FinanceJournalId] IS NOT NULL");
        builder.Entity<SupplierInvoice>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<SupplierInvoiceLine>().HasAlternateKey(x => new { x.CompanyId, x.Id });
        builder.Entity<SupplierInvoiceLine>().HasIndex(x => new { x.CompanyId, x.SupplierInvoiceId, x.PurchaseOrderLineId }).IsUnique();
        builder.Entity<SupplierInvoiceLine>().Property(x => x.InvoicedQuantity).HasPrecision(18, 6);
        builder.Entity<SupplierInvoiceLine>().Property(x => x.UnitPrice).HasPrecision(18, 6);
        builder.Entity<SupplierInvoiceLine>().Property(x => x.DiscountAmount).HasPrecision(18, 2);
        builder.Entity<SupplierInvoiceLine>().Property(x => x.TaxAmount).HasPrecision(18, 2);
        builder.Entity<SupplierInvoiceLine>().Property(x => x.LineTotal).HasPrecision(18, 2);
        builder.Entity<SupplierInvoiceLine>().HasOne<SupplierInvoice>().WithMany(x => x.Lines).HasForeignKey(x => new { x.CompanyId, x.SupplierInvoiceId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Cascade);
        builder.Entity<SupplierInvoiceLine>().HasOne<PurchaseOrderLine>().WithMany().HasForeignKey(x => new { x.CompanyId, x.PurchaseOrderLineId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<SupplierInvoiceLine>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<SupplierPayment>().HasAlternateKey(x => new { x.CompanyId, x.Id });
        builder.Entity<SupplierPayment>().HasIndex(x => new { x.CompanyId, x.PaymentNumber }).IsUnique();
        builder.Entity<SupplierPayment>().HasIndex(x => new { x.CompanyId, x.SupplierId, x.Status, x.PaymentDateUtc });
        builder.Entity<SupplierPayment>().Property(x => x.Amount).HasPrecision(18, 2);
        builder.Entity<SupplierPayment>().Property(x => x.CurrencyCode).HasMaxLength(3).IsRequired();
        builder.Entity<SupplierPayment>().Property(x => x.PaymentNumber).HasMaxLength(48).IsRequired();
        builder.Entity<SupplierPayment>().HasOne<ProcurementSupplier>().WithMany().HasForeignKey(x => new { x.CompanyId, x.SupplierId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<SupplierPayment>().HasOne<FinanceBankAccount>().WithMany().HasForeignKey(x => new { x.CompanyId, x.BankAccountId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<SupplierPayment>().HasOne<FinanceJournal>().WithMany().HasForeignKey(x => new { x.CompanyId, x.FinanceJournalId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<SupplierPayment>().HasIndex(x => new { x.CompanyId, x.FinanceJournalId }).IsUnique().HasFilter("[FinanceJournalId] IS NOT NULL");
        builder.Entity<SupplierPayment>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<SupplierPaymentAllocation>().HasAlternateKey(x => new { x.CompanyId, x.Id });
        builder.Entity<SupplierPaymentAllocation>().HasIndex(x => new { x.CompanyId, x.SupplierPaymentId, x.SupplierInvoiceId }).IsUnique();
        builder.Entity<SupplierPaymentAllocation>().Property(x => x.Amount).HasPrecision(18, 2);
        builder.Entity<SupplierPaymentAllocation>().HasOne<SupplierPayment>().WithMany(x => x.Allocations).HasForeignKey(x => new { x.CompanyId, x.SupplierPaymentId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Cascade);
        builder.Entity<SupplierPaymentAllocation>().HasOne<SupplierInvoice>().WithMany().HasForeignKey(x => new { x.CompanyId, x.SupplierInvoiceId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<SupplierPaymentAllocation>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<ManufacturingBom>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<ManufacturingBomLine>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<ProductionOrder>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<ProductionMaterialIssue>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<ProductionMaterialReservation>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<ProductionOperationEntry>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<ProductionOutput>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<ProductionCostEntry>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<ManufacturingCorrectiveAction>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<CompanyCostingPolicy>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<ManufacturingCostRate>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<PortalPayrollPeriod>().HasAlternateKey(x => new { x.CompanyId, x.Id });
        builder.Entity<PortalPayrollPeriod>().HasIndex(x => new { x.CompanyId, x.PersianYear, x.PersianMonth }).IsUnique();
        builder.Entity<PortalPayrollPeriod>().Property(x => x.Status).HasMaxLength(20).IsRequired();
        builder.Entity<PortalPayrollPeriod>().Property(x => x.CreatedByUserId).HasMaxLength(450).IsRequired();
        builder.Entity<PortalPayrollPeriod>().Property(x => x.ClosedByUserId).HasMaxLength(450);
        builder.Entity<PortalPayrollPeriod>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<PortalPayrollSlip>().HasAlternateKey(x => new { x.CompanyId, x.Id });
        builder.Entity<PortalPayrollSlip>().HasIndex(x => new { x.CompanyId, x.PeriodId, x.PersonnelId }).IsUnique();
        builder.Entity<PortalPayrollSlip>().Property(x => x.EmployeeNumberSnapshot).HasMaxLength(40).IsRequired();
        builder.Entity<PortalPayrollSlip>().Property(x => x.EmployeeNameSnapshot).HasMaxLength(180).IsRequired();
        builder.Entity<PortalPayrollSlip>().Property(x => x.Status).HasMaxLength(20).IsRequired();
        builder.Entity<PortalPayrollSlip>().Property(x => x.Notes).HasMaxLength(1000);
        builder.Entity<PortalPayrollSlip>().Property(x => x.CreatedByUserId).HasMaxLength(450).IsRequired();
        builder.Entity<PortalPayrollSlip>().Property(x => x.ApprovedByUserId).HasMaxLength(450);
        builder.Entity<PortalPayrollSlip>().Property(x => x.IssuedByUserId).HasMaxLength(450);
        builder.Entity<PortalPayrollSlip>().HasOne<PortalPayrollPeriod>().WithMany()
            .HasForeignKey(x => new { x.CompanyId, x.PeriodId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<PortalPayrollSlip>().HasOne<PersonnelRecord>().WithMany()
            .HasForeignKey(x => new { x.CompanyId, x.PersonnelId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<PortalPayrollSlip>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<PortalPayrollSlipLine>().HasAlternateKey(x => new { x.CompanyId, x.Id });
        builder.Entity<PortalPayrollSlipLine>().Property(x => x.Title).HasMaxLength(160).IsRequired();
        builder.Entity<PortalPayrollSlipLine>().Property(x => x.Kind).HasMaxLength(20).IsRequired();
        builder.Entity<PortalPayrollSlipLine>().Property(x => x.CreatedByUserId).HasMaxLength(450).IsRequired();
        builder.Entity<PortalPayrollSlipLine>().HasOne<PortalPayrollSlip>().WithMany()
            .HasForeignKey(x => new { x.CompanyId, x.SlipId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Cascade);
        builder.Entity<PortalPayrollSlipLine>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<PersonnelRecord>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<PersonnelEmploymentOrder>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<PersonnelLeaveRequest>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<EmployeeSuggestion>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<SuggestionEvent>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<SuggestionContributor>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<SuggestionReviewVote>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<CompanySuggestionPolicy>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<SuggestionAttachment>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<SuggestionEffectivenessReview>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);

        builder.Entity<CompanySuggestionPolicy>().HasIndex(x => x.CompanyId).IsUnique();
        builder.Entity<CompanySuggestionPolicy>().Property(x => x.UpdatedByUserId).HasMaxLength(450).IsRequired();
        builder.Entity<CompanySuggestionPolicy>().Property(x => x.RewardPolicyDescription).HasMaxLength(2000);
        builder.Entity<CompanySuggestionPolicy>().ToTable(t =>
        {
            t.HasCheckConstraint("CK_CompanySuggestionPolicies_MinimumVotes", "[MinimumCommitteeVotes] BETWEEN 1 AND 5");
            t.HasCheckConstraint("CK_CompanySuggestionPolicies_ReviewSla", "[ReviewSlaDays] BETWEEN 1 AND 90");
            t.HasCheckConstraint("CK_CompanySuggestionPolicies_DecisionSla", "[DecisionSlaDays] BETWEEN 1 AND 90");
        });
        builder.Entity<EmployeeSuggestion>().Property(x => x.TrackingCode).HasMaxLength(40).IsRequired();
        builder.Entity<EmployeeSuggestion>().Property(x => x.Title).HasMaxLength(200).IsRequired();
        builder.Entity<EmployeeSuggestion>().Property(x => x.ProblemStatement).HasMaxLength(4000).IsRequired();
        builder.Entity<EmployeeSuggestion>().Property(x => x.ProposedSolution).HasMaxLength(4000).IsRequired();
        builder.Entity<EmployeeSuggestion>().Property(x => x.SubmittedByUserId).HasMaxLength(450).IsRequired();
        builder.Entity<EmployeeSuggestion>().Property(x => x.LastUpdatedByUserId).HasMaxLength(450).IsRequired();
        builder.Entity<EmployeeSuggestion>().Property(x => x.VerifiedGrossBenefit).HasPrecision(18, 2);
        builder.Entity<EmployeeSuggestion>().Property(x => x.ImplementationCost).HasPrecision(18, 2);
        builder.Entity<EmployeeSuggestion>().Property(x => x.VerifiedNetBenefit).HasPrecision(18, 2);
        builder.Entity<EmployeeSuggestion>().Property(x => x.ProposedRewardAmount).HasPrecision(18, 2);
        builder.Entity<EmployeeSuggestion>().Property(x => x.ApprovedRewardAmount).HasPrecision(18, 2);
        builder.Entity<EmployeeSuggestion>().Property(x => x.RowVersion).IsRowVersion();
        builder.Entity<EmployeeSuggestion>().HasAlternateKey(x => new { x.CompanyId, x.Id });
        builder.Entity<EmployeeSuggestion>().HasIndex(x => new { x.CompanyId, x.TrackingCode }).IsUnique();
        builder.Entity<EmployeeSuggestion>().HasIndex(x => new { x.CompanyId, x.Status, x.SubmittedAtUtc });
        builder.Entity<EmployeeSuggestion>().HasIndex(x => new { x.CompanyId, x.Category, x.SubmittedAtUtc });
        builder.Entity<EmployeeSuggestion>().HasIndex(x => new { x.CompanyId, x.Status, x.ReviewDueAtUtc });
        builder.Entity<EmployeeSuggestion>().HasIndex(x => new { x.CompanyId, x.Status, x.DecisionDueAtUtc });
        builder.Entity<EmployeeSuggestion>().ToTable(t =>
        {
            t.HasCheckConstraint("CK_EmployeeSuggestions_TechnicalScoreRange", "[TechnicalScore] IS NULL OR ([TechnicalScore] BETWEEN 0 AND 100)");
            t.HasCheckConstraint("CK_EmployeeSuggestions_EconomicScoreRange", "[EconomicScore] IS NULL OR ([EconomicScore] BETWEEN 0 AND 100)");
            t.HasCheckConstraint("CK_EmployeeSuggestions_SafetyQualityScoreRange", "[SafetyQualityScore] IS NULL OR ([SafetyQualityScore] BETWEEN 0 AND 100)");
            t.HasCheckConstraint("CK_EmployeeSuggestions_BenefitsNonNegative", "([VerifiedGrossBenefit] IS NULL OR [VerifiedGrossBenefit] >= (0)) AND ([ImplementationCost] IS NULL OR [ImplementationCost] >= (0))");
            t.HasCheckConstraint("CK_EmployeeSuggestions_RewardsNonNegative", "([ProposedRewardAmount] IS NULL OR [ProposedRewardAmount] >= (0)) AND ([ApprovedRewardAmount] IS NULL OR [ApprovedRewardAmount] >= (0))");
        });
        builder.Entity<SuggestionEvent>().Property(x => x.ActorUserId).HasMaxLength(450).IsRequired();
        builder.Entity<SuggestionEvent>().Property(x => x.EventType).HasMaxLength(40).IsRequired();
        builder.Entity<SuggestionEvent>().Property(x => x.Details).HasMaxLength(1000);
        builder.Entity<SuggestionEvent>().HasIndex(x => new { x.CompanyId, x.SuggestionId, x.OccurredAtUtc });
        builder.Entity<SuggestionEvent>().HasIndex(x => new { x.CompanyId, x.SuggestionId, x.EventType }).IsUnique()
            .HasFilter("[EventType] IN ('SlaReviewOverdueNotified', 'SlaDecisionOverdueNotified')");
        builder.Entity<SuggestionEvent>().HasOne<EmployeeSuggestion>().WithMany(x => x.Events)
            .HasForeignKey(x => new { x.CompanyId, x.SuggestionId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Cascade);
        builder.Entity<SuggestionContributor>().Property(x => x.UserId).HasMaxLength(450).IsRequired();
        builder.Entity<SuggestionContributor>().HasIndex(x => new { x.CompanyId, x.SuggestionId, x.UserId }).IsUnique();
        builder.Entity<SuggestionContributor>().HasOne<EmployeeSuggestion>().WithMany(x => x.Contributors)
            .HasForeignKey(x => new { x.CompanyId, x.SuggestionId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Cascade);
        builder.Entity<SuggestionReviewVote>().Property(x => x.ReviewerUserId).HasMaxLength(450).IsRequired();
        builder.Entity<SuggestionReviewVote>().Property(x => x.Comment).HasMaxLength(1000);
        builder.Entity<SuggestionReviewVote>().HasIndex(x => new { x.CompanyId, x.SuggestionId, x.ReviewerUserId }).IsUnique();
        builder.Entity<SuggestionReviewVote>().HasOne<EmployeeSuggestion>().WithMany(x => x.ReviewVotes)
            .HasForeignKey(x => new { x.CompanyId, x.SuggestionId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Cascade);
        builder.Entity<SuggestionReviewVote>().ToTable(t => t.HasCheckConstraint("CK_SuggestionReviewVotes_ScoresRange", "[TechnicalScore] BETWEEN 0 AND 100 AND [EconomicScore] BETWEEN 0 AND 100 AND [SafetyQualityScore] BETWEEN 0 AND 100"));
        builder.Entity<SuggestionAttachment>().Property(x => x.StorageKey).HasMaxLength(32).IsRequired();
        builder.Entity<SuggestionAttachment>().Property(x => x.OriginalFileName).HasMaxLength(255).IsRequired();
        builder.Entity<SuggestionAttachment>().Property(x => x.ContentType).HasMaxLength(128).IsRequired();
        builder.Entity<SuggestionAttachment>().Property(x => x.Sha256).HasMaxLength(64).IsRequired();
        builder.Entity<SuggestionAttachment>().Property(x => x.UploadedByUserId).HasMaxLength(450).IsRequired();
        builder.Entity<SuggestionAttachment>().HasIndex(x => new { x.CompanyId, x.StorageKey }).IsUnique();
        builder.Entity<SuggestionAttachment>().HasIndex(x => new { x.CompanyId, x.SuggestionId, x.UploadedAtUtc });
        builder.Entity<SuggestionAttachment>().HasOne<EmployeeSuggestion>().WithMany(x => x.Attachments)
            .HasForeignKey(x => new { x.CompanyId, x.SuggestionId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Cascade);
        builder.Entity<SuggestionAttachment>().ToTable(t => t.HasCheckConstraint("CK_SuggestionAttachments_Length", "[Length] BETWEEN 1 AND 5242880"));
        builder.Entity<SuggestionEffectivenessReview>().Property(x => x.OutcomeSummary).HasMaxLength(2000);
        builder.Entity<SuggestionEffectivenessReview>().Property(x => x.EvidenceReference).HasMaxLength(500);
        builder.Entity<SuggestionEffectivenessReview>().Property(x => x.ReviewerUserId).HasMaxLength(450);
        builder.Entity<SuggestionEffectivenessReview>().Property(x => x.VerifiedNetBenefit).HasPrecision(18, 2);
        builder.Entity<SuggestionEffectivenessReview>().HasIndex(x => new { x.CompanyId, x.SuggestionId, x.ReviewPeriodMonths }).IsUnique();
        builder.Entity<SuggestionEffectivenessReview>().HasIndex(x => new { x.CompanyId, x.Status, x.DueAtUtc });
        builder.Entity<SuggestionEffectivenessReview>().HasOne<EmployeeSuggestion>().WithMany(x => x.EffectivenessReviews)
            .HasForeignKey(x => new { x.CompanyId, x.SuggestionId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Cascade);
        builder.Entity<SuggestionEffectivenessReview>().ToTable(t =>
        {
            t.HasCheckConstraint("CK_SuggestionEffectivenessReviews_Period", "[ReviewPeriodMonths] IN (3, 6, 12)");
            t.HasCheckConstraint("CK_SuggestionEffectivenessReviews_Benefit", "[VerifiedNetBenefit] IS NULL OR [VerifiedNetBenefit] >= (0)");
        });

        builder.Entity<CrmActivity>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<PortalDirectMessage>().HasAlternateKey(x => new { x.CompanyId, x.Id });
        builder.Entity<PortalDirectMessage>().HasIndex(x => new { x.CompanyId, x.SenderId, x.RecipientId, x.SentAt });

        builder.Entity<FinanceFiscalPeriod>().HasAlternateKey(x => new { x.CompanyId, x.Id });
        builder.Entity<FinanceFiscalPeriod>().HasIndex(x => new { x.CompanyId, x.Code }).IsUnique();
        builder.Entity<FinanceFiscalPeriod>().HasCheckConstraint("CK_FinanceFiscalPeriods_DateRange", "[EndDate] >= [StartDate]");
        builder.Entity<FinanceFiscalPeriod>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<FinanceTadbirAccountMapping>().HasAlternateKey(x => new { x.CompanyId, x.Id });
        builder.Entity<FinanceTadbirAccountMapping>().HasIndex(x => new { x.CompanyId, x.SourceFiscalPeriodId, x.SourceAccountCode }).IsUnique();
        builder.Entity<FinanceTadbirAccountMapping>().HasOne<FinanceFiscalPeriod>().WithMany().HasForeignKey(x => new { x.CompanyId, x.FiscalPeriodId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<FinanceTadbirAccountMapping>().HasOne<FinanceAccount>().WithMany().HasForeignKey(x => new { x.CompanyId, x.PortalAccountId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<FinanceTadbirAccountMapping>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<FinanceTadbirJournalLineImport>().HasAlternateKey(x => new { x.CompanyId, x.Id });
        builder.Entity<FinanceTadbirJournalLineImport>().HasIndex(x => new { x.CompanyId, x.SourceFiscalPeriodId, x.SourceTransactionId, x.SourceArticleId }).IsUnique();
        builder.Entity<FinanceTadbirJournalLineImport>().HasIndex(x => new { x.CompanyId, x.JournalLineId });
        builder.Entity<FinanceTadbirJournalLineImport>().HasOne<FinanceJournalLine>().WithMany().HasForeignKey(x => new { x.CompanyId, x.JournalLineId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<FinanceTadbirJournalLineImport>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);        builder.Entity<FinanceTadbirJournalImport>().HasAlternateKey(x => new { x.CompanyId, x.Id });
        builder.Entity<FinanceTadbirJournalImport>().HasIndex(x => new { x.CompanyId, x.SourceFiscalPeriodId, x.SourceTransactionId }).IsUnique();
        builder.Entity<FinanceTadbirJournalImport>().HasOne<FinanceJournal>().WithMany().HasForeignKey(x => new { x.CompanyId, x.JournalId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<FinanceTadbirJournalImport>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<FinanceAccount>().HasAlternateKey(x => new { x.CompanyId, x.Id });
        builder.Entity<FinanceDetailAccount>().HasAlternateKey(x => new { x.CompanyId, x.Id });
        builder.Entity<FinanceDetailAccount>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<FinanceAccountAnalysisMapping>().HasAlternateKey(x => new { x.CompanyId, x.Id });
        builder.Entity<FinanceAccountAnalysisMapping>().HasIndex(x => new { x.CompanyId, x.AccountId, x.Role, x.EffectiveFrom }).IsUnique();
        builder.Entity<FinanceAccountAnalysisMapping>().HasOne<FinanceAccount>().WithMany().HasForeignKey(x => new { x.CompanyId, x.AccountId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Cascade);
        builder.Entity<FinanceAccountAnalysisMapping>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<FinanceAccount>().HasIndex(x => new { x.CompanyId, x.Code }).IsUnique();
        builder.Entity<FinanceAccount>().HasOne<FinanceAccount>().WithMany().HasForeignKey(x => new { x.CompanyId, x.ParentAccountId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<FinanceAccount>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<FinanceCostCenter>().HasAlternateKey(x => new { x.CompanyId, x.Id });
        builder.Entity<FinanceCostCenter>().HasIndex(x => new { x.CompanyId, x.Code }).IsUnique();
        builder.Entity<FinanceCostCenter>().HasOne<FinanceCostCenter>().WithMany().HasForeignKey(x => new { x.CompanyId, x.ParentCostCenterId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<FinanceCostCenter>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<FinanceJournal>().HasAlternateKey(x => new { x.CompanyId, x.Id });
        builder.Entity<FinanceJournal>().HasIndex(x => new { x.CompanyId, x.Number }).IsUnique();
        builder.Entity<FinanceJournal>().HasIndex(x => new { x.CompanyId, x.FiscalPeriodId, x.JournalDate, x.Status });
        builder.Entity<FinanceJournal>().HasIndex(x => new { x.CompanyId, x.ReversalOfJournalId }).IsUnique().HasFilter("[ReversalOfJournalId] IS NOT NULL");
        builder.Entity<FinanceJournal>().HasOne<FinanceJournal>().WithMany().HasForeignKey(x => new { x.CompanyId, x.ReversalOfJournalId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<FinanceJournal>().HasOne<FinanceFiscalPeriod>().WithMany().HasForeignKey(x => new { x.CompanyId, x.FiscalPeriodId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<FinanceJournal>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<FinanceJournalLine>().HasAlternateKey(x => new { x.CompanyId, x.Id });
        builder.Entity<FinanceJournalLine>().HasIndex(x => new { x.CompanyId, x.JournalId, x.LineNumber }).IsUnique();
        builder.Entity<FinanceJournalLine>().HasOne<FinanceJournal>().WithMany().HasForeignKey(x => new { x.CompanyId, x.JournalId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Cascade);
        builder.Entity<FinanceJournalLine>().HasOne<FinanceAccount>().WithMany().HasForeignKey(x => new { x.CompanyId, x.AccountId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<FinanceJournalLine>().HasOne<FinanceCostCenter>().WithMany().HasForeignKey(x => new { x.CompanyId, x.CostCenterId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<FinanceJournalLine>().HasOne<WorkProject>().WithMany().HasForeignKey(x => new { x.CompanyId, x.ProjectId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<FinanceJournalLine>().HasCheckConstraint("CK_FinanceJournalLines_OneSided", "([Debit] >= 0 AND [Credit] >= 0 AND NOT ([Debit] > 0 AND [Credit] > 0) AND ([Debit] > 0 OR [Credit] > 0))");
        builder.Entity<FinanceJournalLine>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<FinanceAuditEvent>().HasAlternateKey(x => new { x.CompanyId, x.Id });
        builder.Entity<FinanceAuditEvent>().HasIndex(x => new { x.CompanyId, x.EntityType, x.EntityId, x.OccurredAtUtc });
        builder.Entity<FinanceAuditEvent>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<FinanceBankAccount>().HasAlternateKey(x => new { x.CompanyId, x.Id });
        builder.Entity<FinanceBankAccount>().HasIndex(x => new { x.CompanyId, x.Code }).IsUnique();
        builder.Entity<FinanceBankAccount>().HasOne<FinanceAccount>().WithMany().HasForeignKey(x => new { x.CompanyId, x.GeneralLedgerAccountId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<FinanceBankAccount>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<FinancePaymentDocument>().HasAlternateKey(x => new { x.CompanyId, x.Id });
        builder.Entity<FinancePaymentDocument>().HasIndex(x => new { x.CompanyId, x.DocumentNumber }).IsUnique();
        builder.Entity<FinancePaymentDocument>().HasOne<FinanceBankAccount>().WithMany().HasForeignKey(x => new { x.CompanyId, x.BankAccountId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<FinancePaymentDocument>().HasOne<FinanceCashbox>().WithMany().HasForeignKey(x => new { x.CompanyId, x.CashboxId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<FinancePaymentDocument>().HasOne<FinanceJournal>().WithMany().HasForeignKey(x => new { x.CompanyId, x.JournalId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<FinancePaymentDocument>().HasCheckConstraint("CK_FinancePaymentDocuments_Amount_Positive", "[Amount] > 0");
        builder.Entity<FinancePaymentDocument>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<FinanceExchangeRate>().HasAlternateKey(x => new { x.CompanyId, x.Id });
        builder.Entity<FinanceExchangeRate>().HasIndex(x => new { x.CompanyId, x.CurrencyCode, x.EffectiveDate }).IsUnique();
        builder.Entity<FinanceExchangeRate>().HasCheckConstraint("CK_FinanceExchangeRates_Rate_Positive", "[RateToBase] > 0");
        builder.Entity<FinanceExchangeRate>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<FinanceBudget>().HasAlternateKey(x => new { x.CompanyId, x.Id });
        builder.Entity<FinanceBudget>().HasIndex(x => new { x.CompanyId, x.Code, x.Version }).IsUnique();
        builder.Entity<FinanceBudget>().HasOne<FinanceFiscalPeriod>().WithMany().HasForeignKey(x => new { x.CompanyId, x.FiscalPeriodId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<FinanceBudget>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<FinanceBudgetLine>().HasAlternateKey(x => new { x.CompanyId, x.Id });
        builder.Entity<FinanceBudgetLine>().HasIndex(x => new { x.CompanyId, x.BudgetId, x.AccountId, x.CostCenterId, x.PeriodNumber }).IsUnique();
        builder.Entity<FinanceBudgetLine>().HasOne<FinanceBudget>().WithMany().HasForeignKey(x => new { x.CompanyId, x.BudgetId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Cascade);
        builder.Entity<FinanceBudgetLine>().HasOne<FinanceAccount>().WithMany().HasForeignKey(x => new { x.CompanyId, x.AccountId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<FinanceBudgetLine>().HasOne<FinanceCostCenter>().WithMany().HasForeignKey(x => new { x.CompanyId, x.CostCenterId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<FinanceBudgetLine>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<FinanceTaxCode>().HasAlternateKey(x => new { x.CompanyId, x.Id });
        builder.Entity<FinanceTaxCode>().HasIndex(x => new { x.CompanyId, x.Code, x.EffectiveFrom }).IsUnique();
        builder.Entity<FinanceTaxCode>().HasCheckConstraint("CK_FinanceTaxCodes_Rate_Range", "[RatePercent] >= 0 AND [RatePercent] <= 100");
        builder.Entity<FinanceTaxCode>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<FinanceAssetGroup>().HasAlternateKey(x => new { x.CompanyId, x.Id });
        builder.Entity<FinanceAssetGroup>().HasIndex(x => new { x.CompanyId, x.Code }).IsUnique();
        builder.Entity<FinanceAssetGroup>().HasOne<FinanceAccount>().WithMany().HasForeignKey(x => new { x.CompanyId, x.AssetAccountId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<FinanceAssetGroup>().HasOne<FinanceCostCenter>().WithMany().HasForeignKey(x => new { x.CompanyId, x.CostCenterId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<FinanceAssetGroup>().HasOne<FinanceDetailAccount>().WithMany().HasForeignKey(x => new { x.CompanyId, x.AssetFinancialAccountId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<FinanceAssetGroup>().HasOne<WorkProject>().WithMany().HasForeignKey(x => new { x.CompanyId, x.ProjectId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<FinanceAssetGroup>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<FinanceAssetDepreciationTable>().HasAlternateKey(x => new { x.CompanyId, x.Id });
        builder.Entity<FinanceAssetDepreciationTable>().HasIndex(x => new { x.CompanyId, x.Code }).IsUnique();
        builder.Entity<FinanceAssetDepreciationTable>().HasCheckConstraint("CK_FinanceAssetDepreciationTables_RatePercent", "[RatePercent] >= 0 AND [RatePercent] <= 100");
        builder.Entity<FinanceAssetDepreciationTable>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<FinanceAssetSubGroup>().HasAlternateKey(x => new { x.CompanyId, x.Id });
        builder.Entity<FinanceAssetSubGroup>().HasIndex(x => new { x.CompanyId, x.AssetGroupId, x.Code }).IsUnique();
        builder.Entity<FinanceAssetSubGroup>().HasOne<FinanceAssetGroup>().WithMany().HasForeignKey(x => new { x.CompanyId, x.AssetGroupId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<FinanceAssetSubGroup>().HasOne<FinanceAssetDepreciationTable>().WithMany().HasForeignKey(x => new { x.CompanyId, DepreciationTableId = x.DepreciationTableId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<FinanceAssetSubGroup>().HasOne<FinanceAccount>().WithMany().HasForeignKey(x => new { x.CompanyId, x.AssetAccountId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<FinanceAssetSubGroup>().HasOne<FinanceAccount>().WithMany().HasForeignKey(x => new { x.CompanyId, AccountId = x.AccumulatedDepreciationAccountId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<FinanceAssetSubGroup>().HasOne<FinanceAccount>().WithMany().HasForeignKey(x => new { x.CompanyId, AccountId = x.DepreciationExpenseAccountId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<FinanceAssetSubGroup>().HasOne<FinanceCostCenter>().WithMany().HasForeignKey(x => new { x.CompanyId, x.CostCenterId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<FinanceAssetSubGroup>().HasOne<WorkProject>().WithMany().HasForeignKey(x => new { x.CompanyId, x.ProjectId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<FinanceAssetSubGroup>().HasOne<FinanceDetailAccount>().WithMany().HasForeignKey(x => new { x.CompanyId, x.AssetFinancialAccountId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<FinanceAssetSubGroup>().HasOne<FinanceDetailAccount>().WithMany().HasForeignKey(x => new { x.CompanyId, x.AccumulatedDepreciationFinancialAccountId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<FinanceAssetSubGroup>().HasOne<FinanceDetailAccount>().WithMany().HasForeignKey(x => new { x.CompanyId, x.DepreciationExpenseFinancialAccountId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<FinanceAssetSubGroup>().HasOne<FinanceCostCenter>().WithMany().HasForeignKey(x => new { x.CompanyId, x.AccumulatedDepreciationCostCenterId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<FinanceAssetSubGroup>().HasOne<FinanceCostCenter>().WithMany().HasForeignKey(x => new { x.CompanyId, x.DepreciationExpenseCostCenterId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<FinanceAssetSubGroup>().HasOne<WorkProject>().WithMany().HasForeignKey(x => new { x.CompanyId, x.AccumulatedDepreciationProjectId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<FinanceAssetSubGroup>().HasOne<WorkProject>().WithMany().HasForeignKey(x => new { x.CompanyId, x.DepreciationExpenseProjectId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<FinanceAssetSubGroup>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);        builder.Entity<FinanceFixedAsset>().HasOne<FinanceAssetGroup>().WithMany().HasForeignKey(x => new { x.CompanyId, AssetGroupId = x.AssetGroupId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<FinanceFixedAsset>().HasOne<FinanceAssetSubGroup>().WithMany().HasForeignKey(x => new { x.CompanyId, AssetSubGroupId = x.AssetSubGroupId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<FinanceFixedAsset>().HasOne<FinanceAssetDepreciationTable>().WithMany().HasForeignKey(x => new { x.CompanyId, x.DepreciationTableId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<FinanceFixedAsset>().HasOne<FinanceAssetLocation>().WithMany().HasForeignKey(x => new { x.CompanyId, x.LocationId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<FinanceFixedAsset>().HasOne<FinanceAssetPersonnel>().WithMany().HasForeignKey(x => new { x.CompanyId, x.PersonnelId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);        builder.Entity<FinanceFixedAsset>().HasAlternateKey(x => new { x.CompanyId, x.Id });
        builder.Entity<FinanceFixedAsset>().HasCheckConstraint("CK_FinanceFixedAssets_ConditionAge", "([ConditionCode] IS NULL OR [ConditionCode] BETWEEN 0 AND 10) AND ([SystemConditionCode] IS NULL OR [SystemConditionCode] BETWEEN 0 AND 10) AND ([EffectiveAgeYears] IS NULL OR [EffectiveAgeYears] >= 0) AND ([CurrentAgeYears] IS NULL OR [CurrentAgeYears] >= 0)");
        builder.Entity<FinanceFixedAsset>().HasIndex(x => new { x.CompanyId, x.AssetCode }).IsUnique();
        builder.Entity<FinanceFixedAsset>().HasIndex(x => new { x.CompanyId, x.AssetTag }).IsUnique().HasFilter("[AssetTag] IS NOT NULL");
        builder.Entity<FinanceFixedAsset>().HasOne<FinanceCostCenter>().WithMany().HasForeignKey(x => new { x.CompanyId, x.CostCenterId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<FinanceFixedAsset>().HasOne<FinanceDetailAccount>().WithMany().HasForeignKey(x => new { x.CompanyId, x.DetailAccountId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<FinanceFixedAsset>().HasOne<WorkProject>().WithMany().HasForeignKey(x => new { x.CompanyId, x.ProjectId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<FinanceFixedAsset>().HasOne<FinanceDetailAccount>().WithMany().HasForeignKey(x => new { x.CompanyId, x.AccumulatedDepreciationDetailAccountId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<FinanceFixedAsset>().HasOne<FinanceDetailAccount>().WithMany().HasForeignKey(x => new { x.CompanyId, x.DepreciationExpenseDetailAccountId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<FinanceFixedAsset>().HasOne<FinanceCostCenter>().WithMany().HasForeignKey(x => new { x.CompanyId, x.AccumulatedDepreciationCostCenterId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<FinanceFixedAsset>().HasOne<FinanceCostCenter>().WithMany().HasForeignKey(x => new { x.CompanyId, x.DepreciationExpenseCostCenterId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<FinanceFixedAsset>().HasOne<WorkProject>().WithMany().HasForeignKey(x => new { x.CompanyId, x.AccumulatedDepreciationProjectId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<FinanceFixedAsset>().HasOne<WorkProject>().WithMany().HasForeignKey(x => new { x.CompanyId, x.DepreciationExpenseProjectId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<FinanceFixedAsset>().HasOne<FinanceAccount>().WithMany().HasForeignKey(x => new { x.CompanyId, x.AssetAccountId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<FinanceAssetLocationCodeLength>().HasAlternateKey(x => new { x.CompanyId, x.Id });
        builder.Entity<FinanceAssetLocationCodeLength>().HasIndex(x => new { x.CompanyId, x.Level }).IsUnique();
        builder.Entity<FinanceAssetLocationCodeLength>().HasCheckConstraint("CK_FinanceAssetLocationCodeLengths_Range", "[Level] BETWEEN 1 AND 4 AND [Length] BETWEEN 1 AND 8");
        builder.Entity<FinanceAssetLocationCodeLength>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<FinanceAssetLocation>().HasAlternateKey(x => new { x.CompanyId, x.Id });
        builder.Entity<FinanceAssetLocation>().HasIndex(x => new { x.CompanyId, x.Code }).IsUnique();
        builder.Entity<FinanceAssetLocation>().HasCheckConstraint("CK_FinanceAssetLocations_Level", "[Level] BETWEEN 1 AND 4");
        builder.Entity<FinanceAssetLocation>().HasOne<FinanceAssetLocation>().WithMany().HasForeignKey(x => new { x.CompanyId, ParentLocationId = x.ParentLocationId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<FinanceAssetLocation>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<FinanceAssetPersonnel>().HasAlternateKey(x => new { x.CompanyId, x.Id });
        builder.Entity<FinanceAssetPersonnel>().HasIndex(x => new { x.CompanyId, x.Code }).IsUnique();
        builder.Entity<FinanceAssetPersonnel>().HasIndex(x => new { x.CompanyId, x.PersonnelNumber }).IsUnique().HasFilter("[PersonnelNumber] IS NOT NULL");
        builder.Entity<FinanceAssetPersonnel>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<FinanceFixedAssetPart>().HasAlternateKey(x => new { x.CompanyId, x.Id });
        builder.Entity<FinanceFixedAssetPart>().HasCheckConstraint("CK_FinanceFixedAssetParts_Cost", "[AcquisitionCost] > 0 AND [AccumulatedDepreciation] >= 0 AND [AccumulatedDepreciation] <= [AcquisitionCost]");
        builder.Entity<FinanceFixedAssetPart>().HasIndex(x => new { x.CompanyId, x.AssetId, x.Code }).IsUnique();
        builder.Entity<FinanceFixedAssetPart>().HasOne<FinanceFixedAsset>().WithMany().HasForeignKey(x => new { x.CompanyId, AssetId = x.AssetId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<FinanceFixedAssetPart>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<FinanceFixedAssetOperation>().HasAlternateKey(x => new { x.CompanyId, x.Id });
        builder.Entity<FinanceFixedAssetOperation>().HasCheckConstraint("CK_FinanceFixedAssetOperations_Values", "[OperationType] IN ('LocationTransfer', 'CustodyTransfer', 'RepairRecord', 'ConditionChange') AND ([Amount] IS NULL OR [Amount] >= 0) AND ([NewConditionCode] IS NULL OR [NewConditionCode] BETWEEN 0 AND 10)");
        builder.Entity<FinanceFixedAssetOperation>().HasIndex(x => new { x.CompanyId, x.AssetId, x.OperationDate });
        builder.Entity<FinanceFixedAssetOperation>().HasOne<FinanceFixedAsset>().WithMany().HasForeignKey(x => new { x.CompanyId, AssetId = x.AssetId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<FinanceFixedAssetOperation>().HasOne<FinanceAssetLocation>().WithMany().HasForeignKey(x => new { x.CompanyId, FromLocationId = x.FromLocationId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<FinanceFixedAssetOperation>().HasOne<FinanceAssetLocation>().WithMany().HasForeignKey(x => new { x.CompanyId, ToLocationId = x.ToLocationId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<FinanceFixedAssetOperation>().HasOne<FinanceAssetPersonnel>().WithMany().HasForeignKey(x => new { x.CompanyId, FromPersonnelId = x.FromPersonnelId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<FinanceFixedAssetOperation>().HasOne<FinanceAssetPersonnel>().WithMany().HasForeignKey(x => new { x.CompanyId, ToPersonnelId = x.ToPersonnelId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<FinanceFixedAssetOperation>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);        builder.Entity<FinanceFixedAsset>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<FinanceTadbirImportBatch>().HasAlternateKey(x => new { x.CompanyId, x.Id });
        builder.Entity<FinanceTadbirImportBatch>().HasIndex(x => new { x.CompanyId, x.SourceSystem, x.SourceDatabase, x.ImportedAtUtc });
        builder.Entity<FinanceTadbirImportBatch>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
        builder.Entity<FinanceTadbirImportRow>().HasIndex(x => new { x.CompanyId, x.BatchId, x.SourceTable, x.SourceKey }).IsUnique();
        builder.Entity<FinanceTadbirImportRow>().HasIndex(x => new { x.CompanyId, x.BatchId, x.SourceTable, x.SourceFiscalPeriodId });
        builder.Entity<FinanceTadbirImportRow>().HasIndex(x => new { x.CompanyId, x.BatchId, x.SourceTable, x.ParentSourceKey });
        builder.Entity<FinanceTadbirImportRow>().HasOne<FinanceTadbirImportBatch>().WithMany().HasForeignKey(x => new { x.CompanyId, x.BatchId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Cascade);
        builder.Entity<FinanceTadbirImportRow>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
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
            if (entry.Entity is CrmOpportunityStageEvent && entry.State is EntityState.Modified or EntityState.Deleted)
                throw new InvalidOperationException("CRM opportunity stage events are immutable training/audit evidence.");


            if (entry.Entity is UmiMomDecisionApproval && entry.State is EntityState.Modified or EntityState.Deleted)
                throw new InvalidOperationException("UMI-MOM decision approvals are immutable audit records.");

            if (entry.Entity is ForeignExportShipmentStatusEvent && entry.State is EntityState.Modified or EntityState.Deleted)
                throw new InvalidOperationException("Export shipment status history is append-only.");

            if (entry.Entity is ForeignExportExchangeAllocation && entry.State is EntityState.Modified or EntityState.Deleted)
                throw new InvalidOperationException("Export foreign-currency allocations are immutable; use the controlled reversal workflow for corrections.");

            if (entry.Entity is ForeignExportExchangeAllocationReversal && entry.State is EntityState.Modified or EntityState.Deleted)
                throw new InvalidOperationException("Export foreign-currency allocation reversals are append-only audit records.");

            if (entry.Entity is ForeignCustomsStatusEvent && entry.State is EntityState.Modified or EntityState.Deleted)
                throw new InvalidOperationException("Customs status history is append-only.");

            if (entry.Entity is FinanceAuditEvent && entry.State is EntityState.Modified or EntityState.Deleted)
                throw new InvalidOperationException("Financial audit events are append-only and cannot be changed or deleted.");

            if (entry.Entity is FinanceJournal journalEntry && entry.State is EntityState.Modified or EntityState.Deleted)
            {
                var originalStatus = (FinanceJournalStatus?)entry.Property(nameof(FinanceJournal.Status)).OriginalValue;
                if (originalStatus == FinanceJournalStatus.Posted)
                {
                    var modifiedProperties = entry.Properties.Where(x => x.IsModified)
                        .Select(x => x.Metadata.Name).ToArray();
                    var reversal = ChangeTracker.Entries<FinanceJournal>()
                        .FirstOrDefault(x => x.Entity.CompanyId == journalEntry.CompanyId
                            && x.Entity.ReversalOfJournalId == journalEntry.Id
                            && x.Entity.Id != journalEntry.Id
                            && x.Entity.Status == FinanceJournalStatus.Posted);
                    var hasOriginalReversalAudit = ChangeTracker.Entries<FinanceAuditEvent>().Any(x =>
                        x.State == EntityState.Added
                        && x.Entity.CompanyId == journalEntry.CompanyId
                        && x.Entity.EntityType == nameof(FinanceJournal)
                        && x.Entity.EntityId == journalEntry.Id.ToString()
                        && x.Entity.ActionKey == "ReversalPosted");
                    var hasReversalPostedAudit = reversal is not null
                        && ChangeTracker.Entries<FinanceAuditEvent>().Any(x =>
                            x.State == EntityState.Added
                            && x.Entity.CompanyId == journalEntry.CompanyId
                            && x.Entity.EntityType == nameof(FinanceJournal)
                            && x.Entity.EntityId == reversal.Entity.Id.ToString()
                            && x.Entity.ActionKey == "Posted");
                    var isControlledReversalTransition = journalEntry.Status == FinanceJournalStatus.Reversed
                        && modifiedProperties.Length == 1
                        && modifiedProperties[0] == nameof(FinanceJournal.Status)
                        && reversal is not null
                        && hasOriginalReversalAudit
                        && hasReversalPostedAudit;
                    if (!isControlledReversalTransition)
                        throw new InvalidOperationException("Posted financial journals are immutable; only a fully audited reversal may change the original status to Reversed.");
                }
            }

            if (entry.Entity is FinanceJournalLine journalLine && entry.State is EntityState.Modified or EntityState.Deleted)
            {
                var trackedParent = ChangeTracker.Entries<FinanceJournal>()
                    .FirstOrDefault(x => x.Entity.CompanyId == journalLine.CompanyId && x.Entity.Id == journalLine.JournalId);
                var parentWasPosted = trackedParent is not null
                    ? trackedParent.Entity.Status == FinanceJournalStatus.Posted
                        || (FinanceJournalStatus?)trackedParent.Property(nameof(FinanceJournal.Status)).OriginalValue == FinanceJournalStatus.Posted
                    : FinanceJournals.IgnoreQueryFilters().Any(x => x.CompanyId == journalLine.CompanyId
                        && x.Id == journalLine.JournalId && x.Status == FinanceJournalStatus.Posted);
                if (parentWasPosted)
                    throw new InvalidOperationException("Lines of a posted financial journal are immutable.");
            }

            if (entry.Entity is PersonnelRecord)
            {
                if (entry.State == EntityState.Deleted)
                    throw new InvalidOperationException("Personnel records cannot be physically deleted; terminate employment to preserve the permanent employee number.");

                if (entry.State == EntityState.Modified)
                {
                    var originalNumber = (string?)entry.Property(nameof(PersonnelRecord.EmployeeNumber)).OriginalValue;
                    var currentNumber = (string?)entry.Property(nameof(PersonnelRecord.EmployeeNumber)).CurrentValue;
                    if (!string.Equals(originalNumber, currentNumber, StringComparison.Ordinal)
                        && (originalNumber is null || !originalNumber.StartsWith("__NEW__", StringComparison.Ordinal)))
                        throw new InvalidOperationException("An assigned employee number is permanent and cannot be changed.");
                }
            }

            if (entry.Entity is not ServiceRequest and not WorkProject and not ProjectTask and not ProjectMember and not ProjectPhase and not ProjectMilestone and not ProjectRisk and not ProjectBaseline and not ProjectProgressReport and not CompanyModuleSetting and not PortalNotification and not PortalNote and not PortalDirectMessage and not PortalMessageAttachment and not PortalActivityLog and not PortalActivityLogArchive and not CrmCustomer and not CrmContact and not CrmContactGroup and not CrmContactGroupMember and not CrmCustomerProfile and not CrmContactCustomerLink and not CrmExternalMapping and not CrmSyncRun and not CrmSyncItem and not CrmActivity and not VoipCall and not CrmPriceRequest and not CrmTargetGroup and not CrmOpportunity and not CrmOpportunityStageEvent and not CrmCampaign and not CorrespondenceRegistry and not CorrespondenceLetter and not CorrespondenceRoute and not CorrespondenceAttachment and not SabaWorkPortal.Models.UserEquipment and not ServiceRequestMessage and not ServiceRequestSlaPolicy and not CompanyMenuPermission and not CrmQuotation and not CrmQuotationLine and not CrmQuotationTechnicalSpecification and not CrmQuotationAuditEvent and not CrmQuotationApproval and not SalesOrder and not SalesOrderLine and not SalesOrderEvent and not MoadianProductMapping and not MoadianInvoiceSubmission and not MoadianInvoiceEvent and not ForeignExportOrder and not ForeignCustomsDeclaration and not ForeignCustomsDeclarationLine and not ForeignTradeDocument and not ForeignExportCost and not ForeignCustomsStatusEvent and not ForeignExportShipment and not ForeignExportShipmentLine and not ForeignExportShipmentContainer and not ForeignExportShipmentStatusEvent and not ForeignExportExchangeCommitment and not ForeignExportExchangeAllocation and not ForeignExportExchangeAllocationReversal and not ProcurementSupplier and not PurchaseRequest and not PurchaseRequestLine and not ProcurementRfq and not ProcurementRfqInvitation and not ProcurementQuotation and not ProcurementQuotationLine and not PurchaseOrder and not PurchaseOrderLine and not ProcurementGoodsReceipt and not ProcurementGoodsReceiptLine and not ProcurementServiceAcceptance and not SupplierInvoice and not SupplierInvoiceLine and not SupplierPayment and not SupplierPaymentAllocation and not InventoryItem and not WarehouseLocation and not InventoryMovement and not InventoryLot and not InventoryValuationLayer and not InventoryValuationAllocation and not InventoryValuationTransferLine and not InventoryValuationTransferReversal and not InventoryCategory and not InventoryUnit and not InventoryUnitConversion and not InventoryBin and not InventoryCount and not InventoryCountLine and not InventoryRequest and not InventoryRequestLine and not InventoryReservation and not ManufacturingBom and not ManufacturingBomLine and not ProductionOrder and not ProductionMaterialIssue and not ProductionMaterialReservation and not ProductionOperationEntry and not ProductionOutput and not ProductionCostEntry and not ManufacturingCorrectiveAction and not CompanyCostingPolicy and not ManufacturingCostRate and not ProductionDemand and not ProductionPlanningRun and not ProductionPlanningLine and not ProductionMaterialRequirement and not ProductionWorkCenter and not ProductionRoutingOperation and not ProductionCapacityLoad and not ProductionPlanningCalendarDay and not CompanyUserGroup and not CompanyUserGroupMember and not PersonnelRecord and not PersonnelEmploymentOrder and not PersonnelLeaveRequest and not PortalPayrollPeriod and not PortalPayrollSlip and not PortalPayrollSlipLine and not MaintenanceAsset and not MaintenancePlan and not MaintenanceWorkOrder and not MaintenanceWorkOrderPart and not MaintenanceWorkOrderLaborEntry and not MaintenanceDowntimeEvent and not MaintenanceKpiDefinition and not MaintenanceRootCauseAnalysis and not MaintenanceCapaAction and not MaintenanceReturnToService and not EmployeeSuggestion and not SuggestionEvent and not SuggestionContributor and not SuggestionReviewVote and not CompanySuggestionPolicy and not SuggestionAttachment and not SuggestionEffectivenessReview and not FinanceFiscalPeriod and not FinanceAccount and not FinanceCostCenter and not FinanceJournal and not FinanceJournalLine and not FinanceAuditEvent and not FinanceBankAccount and not FinancePaymentDocument and not FinanceExchangeRate and not FinanceBudget and not FinanceBudgetLine and not FinanceTaxCode and not FinanceAssetGroup and not FinanceAssetSubGroup and not FinanceAssetDepreciationTable and not FinanceAssetLocation and not FinanceAssetLocationCodeLength and not FinanceAssetPersonnel and not FinanceFixedAssetPart and not FinanceFixedAssetOperation and not FinanceFixedAsset and not FinanceCashbox and not FinanceCashTransaction and not FinanceCheckBook and not FinanceCheck and not FinanceCheckStatusHistory and not FinanceBankStatement and not FinanceBankStatementLine and not FinanceBankReconciliation and not UmiMomMarketIntelligence and not UmiMomOpportunityAssessment and not UmiMomOrderEvaluation and not UmiMomCashFlowProjection and not UmiMomDecisionApproval and not UmiMomInvestmentCase and not UmiMomInvestmentScenario and not UmiMomInvestmentPeriod and not UmiMomSalesHistory and not UmiMomPriceObservation and not ControlledDocument and not DocumentChangeRequest)
                continue;

            if (tenantId is null || tenantId <= 0)
                throw new InvalidOperationException("Tenant-scoped writes are blocked because no validated active company is selected.");

            var companyProperty = entry.Property(nameof(ServiceRequest.CompanyId));
            var isSuggestionEntity = entry.Entity is EmployeeSuggestion or SuggestionEvent or SuggestionContributor or SuggestionReviewVote or CompanySuggestionPolicy or SuggestionAttachment or SuggestionEffectivenessReview;
            if (entry.State == EntityState.Added && isSuggestionEntity)
            {
                if (Convert.ToInt32(companyProperty.CurrentValue ?? 0) != tenantId.Value)
                    throw new InvalidOperationException("Suggestion records must carry the validated company id before tracking because tenant keys participate in composite relationships.");
                continue;
            }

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
