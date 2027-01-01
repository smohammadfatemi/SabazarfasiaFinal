using SabaWorkPortal.Models;
using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.Tests;

public sealed class WorkflowDefinitionValidatorTests
{
    [Fact]
    public void AcceptsValidDefinitionWithStartPathAndTerminalStage()
    {
        var stages = new[]
        {
            Stage(1, "draft", start: true),
            Stage(2, "review"),
            Stage(3, "done", terminal: true)
        };
        var transitions = new[]
        {
            Transition(1, 2, "submit"),
            Transition(2, 3, "approve")
        };

        var result = WorkflowDefinitionValidator.Validate(stages, transitions);

        Assert.True(result.IsValid);
        Assert.Empty(result.Errors);
    }

    [Fact]
    public void RejectsDefinitionWithoutExactlyOneStartStage()
    {
        var stages = new[] { Stage(1, "draft"), Stage(2, "done", terminal: true) };

        var result = WorkflowDefinitionValidator.Validate(stages, [Transition(1, 2, "finish")]);

        Assert.Contains(result.Errors, x => x.Contains("exactly one start"));
    }

    [Fact]
    public void RejectsDuplicateActionFromSameStageIgnoringCase()
    {
        var stages = new[] { Stage(1, "draft", start: true), Stage(2, "review"), Stage(3, "done", terminal: true) };
        var transitions = new[] { Transition(1, 2, "Submit"), Transition(1, 3, "submit") };

        var result = WorkflowDefinitionValidator.Validate(stages, transitions);

        Assert.Contains(result.Errors, x => x.Contains("duplicate action"));
    }

    [Fact]
    public void RejectsOutgoingTransitionFromTerminalStage()
    {
        var stages = new[] { Stage(1, "draft", start: true), Stage(2, "done", terminal: true) };

        var result = WorkflowDefinitionValidator.Validate(stages, [Transition(1, 2, "finish"), Transition(2, 1, "reopen")]);

        Assert.Contains(result.Errors, x => x.Contains("cannot have outgoing"));
    }

    [Fact]
    public void RejectsTransitionThatReferencesAnotherDefinition()
    {
        var stages = new[] { Stage(1, "draft", start: true), Stage(2, "done", terminal: true) };
        var transition = Transition(1, 2, "finish");
        transition.DefinitionId = 99;

        var result = WorkflowDefinitionValidator.Validate(stages, [transition]);

        Assert.Contains(result.Errors, x => x.Contains("same company and definition"));
    }

    [Fact]
    public void RejectsStagesThatCannotBeReachedFromStart()
    {
        var stages = new[]
        {
            Stage(1, "draft", start: true),
            Stage(2, "done", terminal: true),
            Stage(3, "orphan")
        };

        var result = WorkflowDefinitionValidator.Validate(stages, [Transition(1, 2, "finish")]);

        Assert.Contains(result.Errors, x => x.Contains("unreachable"));
    }
    private static WorkflowStage Stage(int id, string key, bool start = false, bool terminal = false) => new()
    {
        Id = id, CompanyId = 7, DefinitionId = 4, StageKey = key, Name = key,
        Sequence = id, IsStart = start, IsTerminal = terminal
    };

    private static WorkflowTransition Transition(int from, int to, string action) => new()
    {
        CompanyId = 7, DefinitionId = 4, FromStageId = from, ToStageId = to,
        ActionKey = action, Label = action
    };
}
