namespace SabaWorkPortal.Services;

public sealed record PlanningApprovalEvidence(
    int MaterialShortageLineCount,
    decimal MaterialShortageQuantity,
    decimal CapacityOverloadMinutes,
    int UnscheduledOperationCount,
    int MissingRoutingCount,
    int PlannedLineCount,
    int CapacityCoveredLineCount,
    bool AllBillsOfMaterialApproved);

public sealed record PlanningApprovalDecision(bool CanApprove, IReadOnlyList<string> Blockers);

public static class ProductionPlanningApprovalGate
{
    public static PlanningApprovalDecision Evaluate(PlanningApprovalEvidence evidence)
    {
        var blockers = new List<string>();
        if (evidence.PlannedLineCount <= 0)
            blockers.Add("No production quantities are planned.");
        if (evidence.MaterialShortageLineCount > 0 || evidence.MaterialShortageQuantity > 0)
            blockers.Add("Material shortages remain.");
        if (evidence.CapacityOverloadMinutes > 0)
            blockers.Add("Capacity overload remains.");
        if (evidence.UnscheduledOperationCount > 0)
            blockers.Add("One or more operations are not scheduled.");
        if (evidence.MissingRoutingCount > 0)
            blockers.Add("A product has no active routing.");
        if (evidence.CapacityCoveredLineCount < evidence.PlannedLineCount)
            blockers.Add("One or more planned lines have no capacity allocation.");
        if (!evidence.AllBillsOfMaterialApproved)
            blockers.Add("An effective approved bill of material is missing.");
        return new PlanningApprovalDecision(blockers.Count == 0, blockers);
    }
}
