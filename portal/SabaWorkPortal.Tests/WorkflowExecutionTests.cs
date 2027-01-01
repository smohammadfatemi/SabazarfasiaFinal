using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;
using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.Tests;

public sealed class WorkflowExecutionTests
{
    private sealed class Scope(int? companyId) : ICompanyScope
    {
        public int? CompanyId { get; } = companyId;
    }

    private static DbContextOptions<PortalDbContext> Options() =>
        new DbContextOptionsBuilder<PortalDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString("N")).Options;

    private static async Task<(int DefinitionId, int StartStageId, int EndStageId)> SeedAsync(
        PortalDbContext db, int companyId)
    {
        var definition = new WorkflowDefinition
        {
            CompanyId = companyId, WorkflowKey = "PURCHASE_APPROVAL",
            Name = "تأیید خرید", Version = 1, IsPublished = true,
            IsActive = true, CreatedByUserId = "owner"
        };
        db.WorkflowDefinitions.Add(definition);
        await db.SaveChangesAsync();

        var start = new WorkflowStage
        {
            CompanyId = companyId, DefinitionId = definition.Id,
            StageKey = "REQUEST", Name = "ثبت درخواست", Sequence = 1,
            IsStart = true, RequiredRole = "Approver", SlaHours = 24
        };
        var end = new WorkflowStage
        {
            CompanyId = companyId, DefinitionId = definition.Id,
            StageKey = "APPROVED", Name = "تأیید نهایی", Sequence = 2,
            IsTerminal = true
        };
        await db.WorkflowStages.AddRangeAsync(start, end);
        await db.SaveChangesAsync();

        db.WorkflowTransitions.Add(new WorkflowTransition
        {
            CompanyId = companyId, DefinitionId = definition.Id,
            FromStageId = start.Id, ToStageId = end.Id,
            ActionKey = "APPROVE", Label = "تأیید", RequiredRole = "Approver"
        });
        await db.SaveChangesAsync();
        return (definition.Id, start.Id, end.Id);
    }

    [Fact]
    public async Task StartAsync_CreatesInstanceTaskAndAuditHistory()
    {
        var options = Options();
        await using var db = new PortalDbContext(options, new Scope(21));
        await SeedAsync(db, 21);
        var instance = await new WorkflowEngine(db).StartAsync(21, "requester-1",
            "PURCHASE_APPROVAL", "PURCHASE", "PO-1001", "خرید مواد اولیه");

        var task = await db.WorkflowTasks.SingleAsync();
        var history = await db.WorkflowHistories.SingleAsync();
        Assert.Equal("InProgress", instance.Status);
        Assert.Equal(instance.CurrentStageId, task.StageId);
        Assert.Equal("Pending", task.Status);
        Assert.Equal("START", history.ActionKey);
        Assert.Equal("requester-1", history.ActorUserId);
    }

    [Fact]
    public async Task CompleteTaskAsync_RequiresRoleAndWritesDecisionAudit()
    {
        var options = Options();
        await using var db = new PortalDbContext(options, new Scope(22));
        await SeedAsync(db, 22);
        var engine = new WorkflowEngine(db);
        var instance = await engine.StartAsync(22, "requester-2", "PURCHASE_APPROVAL",
            "PURCHASE", "PO-1002", "خرید قطعه");
        var task = await db.WorkflowTasks.SingleAsync();

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            engine.CompleteTaskAsync(22, task.Id, "approver-1", [], "APPROVE", "بدون نقش"));
        Assert.Equal("Pending", (await db.WorkflowTasks.SingleAsync()).Status);

        var completed = await engine.CompleteTaskAsync(22, task.Id, "approver-1",
            ["Approver"], "APPROVE", "مدارک کامل است");
        Assert.Equal("Completed", completed.Status);
        Assert.NotNull(completed.CompletedAtUtc);
        Assert.Equal("Completed", (await db.WorkflowTasks.SingleAsync()).Status);
        var decision = await db.WorkflowHistories.OrderBy(x => x.Id).LastAsync();
        Assert.Equal("APPROVE", decision.ActionKey);
        Assert.Equal("مدارک کامل است", decision.Note);
        Assert.Equal("approver-1", decision.ActorUserId);
    }

    [Fact]
    public async Task StartAsync_RejectsAnotherCompanyContext()
    {
        var options = Options();
        await using var companyA = new PortalDbContext(options, new Scope(31));
        await SeedAsync(companyA, 31);
        await using var companyB = new PortalDbContext(options, new Scope(32));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            new WorkflowEngine(companyB).StartAsync(31, "user-b", "PURCHASE_APPROVAL",
                "PURCHASE", "PO-1", "خرید"));
    }

    [Fact]
    public async Task StartAsync_PreventsSecondActiveInstanceForSameReference()
    {
        var options = Options();
        await using var db = new PortalDbContext(options, new Scope(41));
        await SeedAsync(db, 41);
        var engine = new WorkflowEngine(db);
        await engine.StartAsync(41, "user-1", "PURCHASE_APPROVAL",
            "PURCHASE", "PO-41", "خرید اول");
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            engine.StartAsync(41, "user-2", "PURCHASE_APPROVAL",
                "PURCHASE", "PO-41", "خرید تکراری"));
    }

    [Fact]
    public async Task StartAsync_UsesHighestPublishedActiveVersion()
    {
        var options = Options();
        await using var db = new PortalDbContext(options, new Scope(51));
        await SeedAsync(db, 51);
        var newer = new WorkflowDefinition
        {
            CompanyId = 51, WorkflowKey = "PURCHASE_APPROVAL",
            Name = "تأیید خرید نسخه دوم", Version = 2, IsPublished = true,
            IsActive = true, CreatedByUserId = "owner"
        };
        db.WorkflowDefinitions.Add(newer);
        await db.SaveChangesAsync();
        var start = new WorkflowStage
        {
            CompanyId = 51, DefinitionId = newer.Id, StageKey = "REVIEW_V2",
            Name = "بررسی نسخه دوم", Sequence = 1, IsStart = true
        };
        var end = new WorkflowStage
        {
            CompanyId = 51, DefinitionId = newer.Id, StageKey = "DONE_V2",
            Name = "پایان نسخه دوم", Sequence = 2, IsTerminal = true
        };
        await db.WorkflowStages.AddRangeAsync(start, end);
        await db.SaveChangesAsync();
        db.WorkflowTransitions.Add(new WorkflowTransition
        {
            CompanyId = 51, DefinitionId = newer.Id, FromStageId = start.Id,
            ToStageId = end.Id, ActionKey = "APPROVE", Label = "تأیید"
        });
        await db.SaveChangesAsync();

        var instance = await new WorkflowEngine(db).StartAsync(51, "user-51",
            "PURCHASE_APPROVAL", "PURCHASE", "PO-51", "درخواست نسخه جدید");
        Assert.Equal(newer.Id, instance.DefinitionId);
        Assert.Equal(2, instance.DefinitionVersion);
    }
}
