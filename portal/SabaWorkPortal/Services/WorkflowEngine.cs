using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;

namespace SabaWorkPortal.Services;

public sealed record WorkflowValidationResult(IReadOnlyList<string> Errors)
{
    public bool IsValid => Errors.Count == 0;
}

public static class WorkflowDefinitionValidator
{
    public static WorkflowValidationResult Validate(
        IReadOnlyCollection<WorkflowStage> stages,
        IReadOnlyCollection<WorkflowTransition> transitions)
    {
        var errors = new List<string>();
        if (stages.Count < 2) errors.Add("A workflow needs at least two stages.");
        if (stages.Count(x => x.IsStart) != 1) errors.Add("A workflow must have exactly one start stage.");
        if (!stages.Any(x => x.IsTerminal)) errors.Add("A workflow needs at least one terminal stage.");

        var stageIds = stages.Select(x => x.Id).ToHashSet();
        foreach (var stage in stages)
        {
            if (stage.Sequence < 0) errors.Add($"Stage '{stage.StageKey}' has a negative sequence.");
            if (stage.SlaHours is <= 0) errors.Add($"Stage '{stage.StageKey}' has an invalid SLA.");
            if (stage.IsTerminal && transitions.Any(x => x.FromStageId == stage.Id))
                errors.Add($"Terminal stage '{stage.StageKey}' cannot have outgoing transitions.");
        }

        foreach (var transition in transitions)
        {
            if (!stageIds.Contains(transition.FromStageId) || !stageIds.Contains(transition.ToStageId))
                errors.Add($"Transition '{transition.ActionKey}' references a stage outside this definition.");
            if (transition.FromStageId == transition.ToStageId)
                errors.Add($"Transition '{transition.ActionKey}' cannot point to the same stage.");
            if (string.IsNullOrWhiteSpace(transition.ActionKey))
                errors.Add("Every transition needs an action key.");
        }

        var duplicateActions = transitions
            .GroupBy(x => new { x.FromStageId, Key = x.ActionKey.Trim().ToUpperInvariant() })
            .Where(x => x.Count() > 1);
        foreach (var duplicate in duplicateActions)
            errors.Add($"Stage {duplicate.Key.FromStageId} has a duplicate action key.");

        if (stages.Count(x => x.IsStart) == 1)
        {
            var startId = stages.Single(x => x.IsStart).Id;
            var reachable = new HashSet<int> { startId };
            var frontier = new Queue<int>();
            frontier.Enqueue(startId);
            while (frontier.Count > 0)
            {
                var current = frontier.Dequeue();
                foreach (var next in transitions.Where(x => x.FromStageId == current).Select(x => x.ToStageId))
                    if (stageIds.Contains(next) && reachable.Add(next)) frontier.Enqueue(next);
            }
            foreach (var stage in stages.Where(x => !reachable.Contains(x.Id)))
                errors.Add($"Stage '{stage.StageKey}' is unreachable from the start stage.");
            if (!stages.Any(x => x.IsTerminal && reachable.Contains(x.Id)))
                errors.Add("No terminal stage is reachable from the start stage.");
        }
        if (stages.Count > 0 && stages.Any(x => x.CompanyId != stages.First().CompanyId ||
                                                x.DefinitionId != stages.First().DefinitionId))
            errors.Add("All stages must belong to the same company and definition.");
        if (transitions.Any(x => stages.Count > 0 &&
            (x.CompanyId != stages.First().CompanyId || x.DefinitionId != stages.First().DefinitionId)))
            errors.Add("All transitions must belong to the same company and definition.");

        return new WorkflowValidationResult(errors);
    }
}

public sealed class WorkflowEngine(PortalDbContext db)
{
    public async Task<WorkflowInstance> StartAsync(
        int companyId,
        string userId,
        string workflowKey,
        string referenceType,
        string referenceId,
        string title,
        DateTime? nowUtc = null,
        CancellationToken cancellationToken = default)
    {
        EnsureCompany(companyId);
        var now = nowUtc ?? DateTime.UtcNow;
        var definition = await db.WorkflowDefinitions
            .Where(x => x.CompanyId == companyId && x.WorkflowKey == workflowKey &&
                        x.IsPublished && x.IsActive)
            .OrderByDescending(x => x.Version)
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new InvalidOperationException("Published workflow definition was not found.");

        var stages = await db.WorkflowStages
            .Where(x => x.CompanyId == companyId && x.DefinitionId == definition.Id)
            .ToListAsync(cancellationToken);
        var transitions = await db.WorkflowTransitions
            .Where(x => x.CompanyId == companyId && x.DefinitionId == definition.Id)
            .ToListAsync(cancellationToken);
        var validation = WorkflowDefinitionValidator.Validate(stages, transitions);
        if (!validation.IsValid)
            throw new InvalidOperationException("Workflow definition is invalid: " + string.Join(" ", validation.Errors));

        if (await db.WorkflowInstances.AnyAsync(x => x.CompanyId == companyId &&
            x.ReferenceType == referenceType && x.ReferenceId == referenceId && x.Status == "InProgress", cancellationToken))
            throw new InvalidOperationException("An active workflow already exists for this record.");

        var start = stages.Single(x => x.IsStart);
        var instance = new WorkflowInstance
        {
            CompanyId = companyId,
            DefinitionId = definition.Id,
            DefinitionVersion = definition.Version,
            CurrentStageId = start.Id,
            ReferenceType = referenceType.Trim(),
            ReferenceId = referenceId.Trim(),
            Title = title.Trim(),
            StartedByUserId = userId,
            StartedAtUtc = now,
            Status = "InProgress",
            DueAtUtc = start.SlaHours.HasValue ? now.AddHours(start.SlaHours.Value) : null
        };
        db.WorkflowInstances.Add(instance);
        await db.SaveChangesAsync(cancellationToken);

        db.WorkflowTasks.Add(CreateTask(companyId, instance.Id, start, now));
        db.WorkflowHistories.Add(new WorkflowHistory
        {
            CompanyId = companyId,
            InstanceId = instance.Id,
            ToStageId = start.Id,
            ActionKey = "START",
            ActorUserId = userId,
            Note = "Workflow started.",
            OccurredAtUtc = now
        });
        await db.SaveChangesAsync(cancellationToken);
        return instance;
    }

    public async Task<WorkflowInstance> CompleteTaskAsync(
        int companyId,
        int taskId,
        string actorUserId,
        IReadOnlyCollection<string> actorRoles,
        string actionKey,
        string? note = null,
        DateTime? nowUtc = null,
        CancellationToken cancellationToken = default)
    {
        EnsureCompany(companyId);
        var now = nowUtc ?? DateTime.UtcNow;
        var task = await db.WorkflowTasks.SingleOrDefaultAsync(
            x => x.CompanyId == companyId && x.Id == taskId, cancellationToken)
            ?? throw new InvalidOperationException("Workflow task was not found.");
        if (task.Status != "Pending") throw new InvalidOperationException("Workflow task is not pending.");
        if (!string.IsNullOrWhiteSpace(task.AssignedToUserId) &&
            !string.Equals(task.AssignedToUserId, actorUserId, StringComparison.Ordinal))
            throw new UnauthorizedAccessException("Workflow task is assigned to another user.");
        if (!string.IsNullOrWhiteSpace(task.AssignedRole) &&
            !actorRoles.Contains(task.AssignedRole, StringComparer.OrdinalIgnoreCase))
            throw new UnauthorizedAccessException("The user does not hold the required workflow role.");

        var instance = await db.WorkflowInstances.SingleOrDefaultAsync(
            x => x.CompanyId == companyId && x.Id == task.InstanceId, cancellationToken)
            ?? throw new InvalidOperationException("Workflow instance was not found.");
        if (instance.Status != "InProgress" || instance.CurrentStageId != task.StageId)
            throw new InvalidOperationException("Workflow task is no longer the active stage.");

        var transition = await db.WorkflowTransitions.SingleOrDefaultAsync(
            x => x.CompanyId == companyId && x.DefinitionId == instance.DefinitionId &&
                 x.FromStageId == instance.CurrentStageId && x.ActionKey == actionKey,
            cancellationToken)
            ?? throw new InvalidOperationException("This action is not allowed from the current stage.");
        if (!string.IsNullOrWhiteSpace(transition.RequiredRole) &&
            !actorRoles.Contains(transition.RequiredRole, StringComparer.OrdinalIgnoreCase))
            throw new UnauthorizedAccessException("The user does not hold the required transition role.");

        var next = await db.WorkflowStages.SingleAsync(
            x => x.CompanyId == companyId && x.DefinitionId == instance.DefinitionId &&
                 x.Id == transition.ToStageId, cancellationToken);

        task.Status = "Completed";
        task.CompletedAtUtc = now;
        instance.ConcurrencyToken = Guid.NewGuid().ToString("N");
        task.CompletedByUserId = actorUserId;
        task.DecisionNote = note;
        instance.CurrentStageId = next.Id;
        instance.DueAtUtc = next.SlaHours.HasValue ? now.AddHours(next.SlaHours.Value) : null;
        if (next.IsTerminal)
        {
            instance.Status = "Completed";
            instance.CompletedAtUtc = now;
            instance.DueAtUtc = null;
        }
        else
        {
            db.WorkflowTasks.Add(CreateTask(companyId, instance.Id, next, now));
        }

        db.WorkflowHistories.Add(new WorkflowHistory
        {
            CompanyId = companyId,
            InstanceId = instance.Id,
            TaskId = task.Id,
            FromStageId = task.StageId,
            ToStageId = next.Id,
            ActionKey = transition.ActionKey,
            ActorUserId = actorUserId,
            Note = note,
            OccurredAtUtc = now
        });
        await db.SaveChangesAsync(cancellationToken);
        return instance;
    }

    private void EnsureCompany(int companyId)
    {
        if (companyId <= 0 || db.CurrentCompanyId != companyId)
            throw new UnauthorizedAccessException("Active company context is required.");
    }

    private static WorkflowTask CreateTask(int companyId, int instanceId, WorkflowStage stage, DateTime now) => new()
    {
        CompanyId = companyId,
        InstanceId = instanceId,
        StageId = stage.Id,
        AssignedToUserId = stage.AssignedUserId,
        AssignedRole = stage.RequiredRole,
        CreatedAtUtc = now,
        DueAtUtc = stage.SlaHours.HasValue ? now.AddHours(stage.SlaHours.Value) : null,
        Status = "Pending"
    };
}
