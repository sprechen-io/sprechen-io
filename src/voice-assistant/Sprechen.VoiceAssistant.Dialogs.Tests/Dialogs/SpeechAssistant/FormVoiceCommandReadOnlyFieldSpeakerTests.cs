using Moq;
using Sprechen.Mda.Contracts.V1.Catalog;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.ReadOnlyFieldReadbackForm;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.ReadOnlyFieldReadbackTurn;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

/// <summary>
/// Prüft Texte und Wiederholungszustand für schreibgeschützte Hinweise einer Feldgruppe.
/// Leere Hinweise bleiben unberücksichtigt; der sensible Beispielwert fehlt in den angeforderten Ansagen.
/// </summary>
public sealed class FormVoiceCommandReadOnlyFieldSpeakerTests
{
    [Fact]
    public async Task Announce_SpeaksValuedReadOnlyFieldsOnce_AndNeverAgainOnLaterIntros()
    {
        var speechService = new RecordingSpeechService();
        var speaker = new FormVoiceCommandReadOnlyFieldSpeaker(speechService.SpeakSafeAsync, new FormVoiceCommandSpokenOutputReplayBuffer());
        var turnContext = CreateTurnContext(includeSensitiveField: true, includeValuedField: true);

        await speaker.AnnounceFieldGroupReadOnlyFieldsAsync(turnContext, true, CancellationToken.None);

        // Der ungeschützte Hinweis enthält Bezeichnung und Wert, der sensible Hinweis nur die Bezeichnung mit Datenschutzhinweis.
        // Das leere Hinweisfeld fehlt in den angeforderten Texten.
        Assert.Equal(2, speechService.Calls.Count);
        Assert.Equal($"Zur Information. Hinweis ist {InstructionText}", speechService.Calls[0].Text);
        Assert.Equal("Zur Information. Das Feld Vertraulich wird nicht automatisch vorgelesen.", speechService.Calls[1].Text);
        Assert.DoesNotContain(speechService.Calls, call => call.Text.Contains(SensitiveText, StringComparison.Ordinal));
        Assert.DoesNotContain(speechService.Calls, call => call.Text.Contains("Leerhinweis", StringComparison.Ordinal));

        await speaker.AnnounceFieldGroupReadOnlyFieldsAsync(turnContext, true, CancellationToken.None);

        Assert.Equal(2, speechService.Calls.Count);
    }

    [Fact]
    public async Task Announce_WithNothingToConvey_StaysSilent_AndDoesNotConsumeTheLatch()
    {
        // Die Gruppe enthält als schreibgeschützten Hinweis nur ein Feld ohne Wert.
        var speechService = new RecordingSpeechService();
        var speaker = new FormVoiceCommandReadOnlyFieldSpeaker(speechService.SpeakSafeAsync, new FormVoiceCommandSpokenOutputReplayBuffer());
        var turnContext = CreateTurnContext(includeSensitiveField: false, includeValuedField: false);

        await speaker.AnnounceFieldGroupReadOnlyFieldsAsync(turnContext, true, CancellationToken.None);

        // Ohne Ansage bleibt der einmalige Gruppenhinweis unverbraucht.
        Assert.Empty(speechService.Calls);
        Assert.False(turnContext.StateTracker.HasAlreadyTaught($"{DialogTeachOnceTopics.ReadOnlyFieldGroupContent}:main"));
    }

    [Fact]
    public async Task Compose_PreservesPrivacyAndOnce_WithoutReplacingReplayWithFieldQuestion()
    {
        var speechService = new RecordingSpeechService();
        var replayBuffer = new FormVoiceCommandSpokenOutputReplayBuffer();
        var speaker = new FormVoiceCommandReadOnlyFieldSpeaker(speechService.SpeakSafeAsync, replayBuffer);
        var context = CreateTurnContext(true, true) with { FieldEntryPrompt = "Feldfrage." };

        var prompt = await speaker.ComposeFieldEntryPromptAsync(context, true, CancellationToken.None);

        Assert.Equal($"Feldfrage. Zur Information. Hinweis ist {InstructionText} Zur Information. Das Feld Vertraulich wird nicht automatisch vorgelesen.", prompt);
        Assert.DoesNotContain(SensitiveText, prompt, StringComparison.Ordinal);
        Assert.Empty(speechService.Calls);
        var expectedReplay = "Zur Information. Das Feld Vertraulich wird nicht automatisch vorgelesen.";
        Assert.Equal(expectedReplay, replayBuffer.LastSpokenOutput);
        Assert.Equal("Feldfrage.", await speaker.ComposeFieldEntryPromptAsync(context, true, CancellationToken.None));
        await speaker.AnnounceFieldGroupReadOnlyFieldsAsync(context, true, CancellationToken.None);
        Assert.Empty(speechService.Calls);
        Assert.Equal(expectedReplay, replayBuffer.LastSpokenOutput);
    }

    [Fact]
    public async Task Compose_EmptyProjection_DoesNotConsumeGroupLatch()
    {
        var speaker = new FormVoiceCommandReadOnlyFieldSpeaker(new RecordingSpeechService().SpeakSafeAsync, new FormVoiceCommandSpokenOutputReplayBuffer());
        var context = CreateTurnContext(false, false);

        Assert.Equal(context.Field.Label, await speaker.ComposeFieldEntryPromptAsync(context, true, CancellationToken.None));
        Assert.False(context.StateTracker.HasAlreadyTaught($"{DialogTeachOnceTopics.ReadOnlyFieldGroupContent}:main"));
    }

    [Fact]
    public async Task Compose_OutsideGroupEntry_DoesNotConsumeFutureAnnouncement()
    {
        var replayBuffer = new FormVoiceCommandSpokenOutputReplayBuffer();
        var speaker = new FormVoiceCommandReadOnlyFieldSpeaker(new RecordingSpeechService().SpeakSafeAsync, replayBuffer);
        var context = CreateTurnContext(false, true);

        Assert.Equal(context.Field.Label, await speaker.ComposeFieldEntryPromptAsync(context, false, CancellationToken.None));
        Assert.Null(replayBuffer.LastSpokenOutput);
        Assert.EndsWith(InstructionText, await speaker.ComposeFieldEntryPromptAsync(context, true, CancellationToken.None), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Announcement_CancelledBeforeRequest_DoesNotConsumeLatch(bool separateOutput)
    {
        var speechService = new RecordingSpeechService();
        var replayBuffer = new FormVoiceCommandSpokenOutputReplayBuffer();
        var speaker = new FormVoiceCommandReadOnlyFieldSpeaker(speechService.SpeakSafeAsync, replayBuffer);
        var context = CreateTurnContext(false, true);
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(async () =>
        {
            if (separateOutput)
                await speaker.AnnounceFieldGroupReadOnlyFieldsAsync(context, true, cancellation.Token);
            else
                await speaker.ComposeFieldEntryPromptAsync(context, true, cancellation.Token);
        });

        Assert.Empty(speechService.Calls);
        Assert.Null(replayBuffer.LastSpokenOutput);
        Assert.False(context.StateTracker.HasAlreadyTaught($"{DialogTeachOnceTopics.ReadOnlyFieldGroupContent}:main"));
    }

    [Fact]
    public async Task Compose_ProvidesSameGuidanceToAutomaticAndManualReplay()
    {
        const string fieldQuestion = "Waehlen Sie eine Option.";
        var speechService = new RecordingSpeechService();
        var replayBuffer = new FormVoiceCommandSpokenOutputReplayBuffer();
        var speaker = new FormVoiceCommandReadOnlyFieldSpeaker(speechService.SpeakSafeAsync, replayBuffer);
        var context = CreateTurnContext(false, true) with { FieldEntryPrompt = fieldQuestion };
        replayBuffer.BeginFieldTurn(context.Field.FieldId);
        await speaker.ComposeFieldEntryPromptAsync(context, true, CancellationToken.None);
        var guidance = $"Zur Information. Hinweis ist {InstructionText}";
        Assert.Equal(guidance, replayBuffer.LastSpokenOutput);
        var errorHandling = new FormVoiceCommandFieldErrorHandlingService(
            Mock.Of<IEvaluationTelemetry>(), speechService, replayBuffer, new CaptureReplayPolicy());

        await errorHandling.HandleCaptureFailureAsync(context, InputModes.Voice, FormVoiceCommandFieldErrorCodes.NoInput, true, CancellationToken.None);
        await errorHandling.HandleCaptureFailureAsync(context, InputModes.Voice, FormVoiceCommandFieldErrorCodes.NoInput, true, CancellationToken.None);

        var autoReplay = Assert.Single(speechService.ReplayCalls);
        Assert.EndsWith(guidance, autoReplay.Text, StringComparison.Ordinal);
        Assert.DoesNotContain(fieldQuestion, autoReplay.Text, StringComparison.Ordinal);
        var repeatHandler = new FormVoiceCommandRepeatHandler(replayBuffer, speechService, Mock.Of<IFormVoiceCommandPromptService>());
        var commandContext = new FormVoiceCommandGlobalCommandContext(
            new FormVoiceCommandGlobalCommandRequest(GlobalCommandIds.Repeat, "de", null),
            context.Context.Selection,
            new FormVoiceCommandGlobalCommandRuntime(context.Interpreter, context.Session, context.StateTracker));
        await repeatHandler.HandleAsync(commandContext, CancellationToken.None);
        Assert.Equal(guidance, Assert.Single(speechService.Calls).Text);
        Assert.Equal(fieldQuestion, await speaker.ComposeFieldEntryPromptAsync(context, false, CancellationToken.None));
        Assert.Equal(guidance, replayBuffer.LastSpokenOutput);
    }
}
