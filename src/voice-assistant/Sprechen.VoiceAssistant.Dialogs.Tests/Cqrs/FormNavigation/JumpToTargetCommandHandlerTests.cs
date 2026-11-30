using System.Collections.Immutable;
using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.FormContracts;
using Sprechen.VoiceAssistant.Dialogs.Tests.Cqrs.Infrastructure;
using Sprechen.VoiceAssistant.FormEngine.Dialogs.SpeechAssistant;
using Sprechen.VoiceAssistant.FormEngine.Dialogs.SpeechAssistant.Cqrs.FormNavigation;
using Xunit;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Cqrs.FormNavigation;

public sealed class JumpToTargetCommandHandlerTests
{
    [Fact]
    public async Task HandleAsync_ResolvesFieldLabel_FocusesField()
    {
        var interpreter = FormDialogRuntimeTestFixture.CreateInterpreter();
        var handler = new JumpToTargetCommandHandler(
            interpreter.Services.JumpTargetResolver,
            interpreter.Services.Navigator);

        var result = await handler.HandleAsync(new JumpToTargetCommand(FormJumpTarget.From("Stadt")));

        Assert.Equal(FormJumpExecutionKind.Focused, result.Kind);
        Assert.Equal("cityField", (await ((IFormDialogRuntimeState)interpreter).GetFocusedFieldAsync()).FieldId);
    }

    [Fact]
    public async Task HandleAsync_WhenLaterAudibleOnlySpokenNameMatchesEarlierLabel_KeepsFocus()
    {
        var contract = FormDialogRuntimeTestFixture.CreateContract();
        var city = contract.Fields.Single(field => field.FieldId == "cityField");
        city.Editability = FieldEditability.ReadOnly;
        city.Projections = new FieldProjections
        {
            Voice = new FieldVoiceProjection { Names = new LocalizedText { ["de"] = "Name" } }
        };
        var interpreter = new FormInterpreterRuntimeOwner(contract, "de", ImmutableDictionary<string, string>.Empty);
        var handler = new JumpToTargetCommandHandler(interpreter.Services.JumpTargetResolver, interpreter.Services.Navigator);

        var result = await handler.HandleAsync(new JumpToTargetCommand(FormJumpTarget.From("Name")));

        Assert.Equal(FormJumpExecutionKind.AudibleOnlyTarget, result.Kind);
        Assert.Equal(new FormJumpTargetResolution(FormJumpTargetKind.Field, "cityField"), result.Resolution);
        Assert.Equal("nameField", (await ((IFormDialogRuntimeState)interpreter).GetFocusedFieldAsync()).FieldId);
    }

    [Fact]
    public async Task HandleAsync_UnknownTarget_ReturnsNotFound()
    {
        var interpreter = FormDialogRuntimeTestFixture.CreateInterpreter();
        var handler = new JumpToTargetCommandHandler(
            interpreter.Services.JumpTargetResolver,
            interpreter.Services.Navigator);

        var result = await handler.HandleAsync(new JumpToTargetCommand(FormJumpTarget.From("totally not a target")));

        Assert.Equal(FormJumpExecutionKind.NotFound, result.Kind);
    }

    [Fact]
    public async Task HandleAsync_BlankTarget_ReturnsNotFound()
    {
        var interpreter = FormDialogRuntimeTestFixture.CreateInterpreter();
        var handler = new JumpToTargetCommandHandler(
            interpreter.Services.JumpTargetResolver,
            interpreter.Services.Navigator);

        var result = await handler.HandleAsync(new JumpToTargetCommand(FormJumpTarget.From("   ")));

        Assert.Equal(FormJumpExecutionKind.NotFound, result.Kind);
    }
}
