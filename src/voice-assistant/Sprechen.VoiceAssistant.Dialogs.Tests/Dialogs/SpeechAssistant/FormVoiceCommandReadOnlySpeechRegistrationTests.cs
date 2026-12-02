using Microsoft.Extensions.DependencyInjection;
using Moq;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.VoiceAssistant.VoiceInteraction.Extensions;
using Sprechen.VoiceAssistant.VoiceRuntime.Extensions;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.ReadOnlyFieldReadbackForm;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.ReadOnlyFieldReadbackTurn;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

/// <summary>Prüft die aufgelöste Ausgabe für schreibgeschützte Inhalte.</summary>
public sealed class FormVoiceCommandReadOnlySpeechRegistrationTests
{
    [Fact]
    public async Task ReadOnlySpeech_UsesScopedPlaybackAndReplay_WithoutChangingDeclaredAnnouncements()
    {
        var services = CreateServices();
        services.AddLogging();
        services.AddScoped(_ => new RecordingTextToSpeechPlayer());
        services.AddScoped<ITextToSpeechPlayer>(scope => scope.GetRequiredService<RecordingTextToSpeechPlayer>());
        services.AddScoped(_ => Mock.Of<ISpeechCaptureClient>(MockBehavior.Strict));
        services.AddScoped(_ => Mock.Of<IModeAwareSpeechCaptureClient>(MockBehavior.Strict));
        services.AddScoped(_ => Mock.Of<IEvaluationSessionTelemetry>(MockBehavior.Strict));
        services.AddScoped(_ => Mock.Of<ISpeechCaptureRecordingIndicator>(MockBehavior.Strict));
        services.AddScoped(_ => Mock.Of<ISpeechBargeInSignals>(MockBehavior.Strict));
        services.AddScoped(_ => new SpeechRecognitionWorker(Mock.Of<ISpeechRecognitionClient>(MockBehavior.Strict)));

        await using var provider = services.BuildServiceProvider(validateScopes: true);
        await using var first = provider.CreateAsyncScope();
        await using var second = provider.CreateAsyncScope();
        var scope = first.ServiceProvider;
        var speaker = scope.GetRequiredService<FormVoiceCommandReadOnlyFieldSpeaker>();
        var speech = scope.GetRequiredService<IFormVoiceCommandSpeechService>();
        var replay = scope.GetRequiredService<IFormVoiceCommandSpokenOutputReplayBuffer>();
        var playback = scope.GetRequiredService<RecordingTextToSpeechPlayer>();
        var turn = CreateTurnContext(includeSensitiveField: true, includeValuedField: true);

        Assert.Same(speaker, scope.GetRequiredService<FormVoiceCommandReadOnlyFieldSpeaker>());
        Assert.Same(speech, scope.GetRequiredService<IFormVoiceCommandSpeechService>());
        Assert.NotSame(speech, second.ServiceProvider.GetRequiredService<IFormVoiceCommandSpeechService>());
        Assert.NotSame(speaker, second.ServiceProvider.GetRequiredService<FormVoiceCommandReadOnlyFieldSpeaker>());

        await speaker.AnnounceFieldGroupReadOnlyFieldsAsync(turn, true, CancellationToken.None);
        await speaker.AnnounceFieldGroupReadOnlyFieldsAsync(turn, true, CancellationToken.None);

        Assert.Equal(
            [$"Zur Information. Hinweis ist {InstructionText}", "Zur Information. Das Feld Vertraulich wird nicht automatisch vorgelesen."],
            playback.Calls.Select(call => call.Text));
        Assert.DoesNotContain(playback.Calls, call => call.Text.Contains(SensitiveText, StringComparison.Ordinal));
        Assert.Equal(playback.Calls.Last().Text, replay.LastSpokenOutput);
        Assert.Null(second.ServiceProvider.GetRequiredService<IFormVoiceCommandSpokenOutputReplayBuffer>().LastSpokenOutput);
        Assert.Empty(second.ServiceProvider.GetRequiredService<RecordingTextToSpeechPlayer>().Calls);

        await CharacterAccumulationRecognizerUnavailableAnnouncement.SpeakAsync(speech, turn.Context, CancellationToken.None);
        var declaredText = playback.Calls.Last().Text;
        await speech.SpeakReplayAsync("Synthetische Wiederholung.", turn.Context.IsoCode, turn.Context.VoiceSettings, CancellationToken.None);

        Assert.Equal([SpokenAnnouncementKind.Prompt, SpokenAnnouncementKind.Prompt,
            SpokenAnnouncementKind.RecoverableFailure, SpokenAnnouncementKind.Prompt], playback.AnnouncementKinds);
        Assert.Equal("Synthetische Wiederholung.", playback.Calls.Last().Text);
        Assert.Equal(declaredText, replay.LastSpokenOutput);
    }

    [Fact]
    public async Task ReadOnlySpeech_UsesLaterServiceOverride_AndKeepsOrdinaryFallback()
    {
        var turn = CreateTurnContext(includeSensitiveField: false, includeValuedField: true);
        using var cancellation = new CancellationTokenSource();
        var fallback = RecoverableCapturePromptTextResolver.GetRecognizerUnavailablePrompt(
            turn.Context.IsoCode, turn.Context.VoiceSettings.GetPolitenessLevel());
        var speech = new Mock<IFormVoiceCommandSpeechService>(MockBehavior.Strict);
        speech.Setup(s => s.SpeakSafeAsync($"Zur Information. Hinweis ist {InstructionText}",
            turn.Context.IsoCode, turn.Context.VoiceSettings, cancellation.Token)).Returns(Task.CompletedTask);
        speech.Setup(s => s.SpeakSafeAsync(fallback,
            turn.Context.IsoCode, turn.Context.VoiceSettings, cancellation.Token)).Returns(Task.CompletedTask);
        var services = CreateServices();
        services.AddScoped(_ => speech.Object);

        await using var provider = services.BuildServiceProvider(validateScopes: true);
        await using var scope = provider.CreateAsyncScope();
        var resolved = scope.ServiceProvider.GetRequiredService<IFormVoiceCommandSpeechService>();
        var speaker = scope.ServiceProvider.GetRequiredService<FormVoiceCommandReadOnlyFieldSpeaker>();

        Assert.Same(speech.Object, resolved);
        await speaker.AnnounceFieldGroupReadOnlyFieldsAsync(turn, true, cancellation.Token);
        await CharacterAccumulationRecognizerUnavailableAnnouncement.SpeakAsync(resolved, turn.Context, cancellation.Token);

        speech.VerifyAll();
        Assert.Equal(2, speech.Invocations.Count);
    }

    [Fact]
    public async Task ReadOnlySpeech_ForwardsCancellationDuringPlayback()
    {
        var turn = CreateTurnContext(includeSensitiveField: false, includeValuedField: true);
        using var cancellation = new CancellationTokenSource();
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var speech = new Mock<IFormVoiceCommandSpeechService>(MockBehavior.Strict);
        speech.Setup(s => s.SpeakSafeAsync($"Zur Information. Hinweis ist {InstructionText}",
            turn.Context.IsoCode, turn.Context.VoiceSettings, cancellation.Token))
            .Returns((string _, string _, VoiceDialogSettings _, CancellationToken token) =>
            {
                started.SetResult();
                return Task.Delay(Timeout.Infinite, token);
            });
        var services = CreateServices();
        services.AddScoped(_ => speech.Object);

        await using var provider = services.BuildServiceProvider(validateScopes: true);
        await using var scope = provider.CreateAsyncScope();
        var speaker = scope.ServiceProvider.GetRequiredService<FormVoiceCommandReadOnlyFieldSpeaker>();
        var playing = speaker.AnnounceFieldGroupReadOnlyFieldsAsync(turn, true, cancellation.Token);

        Assert.Same(started.Task, await Task.WhenAny(started.Task, playing).WaitAsync(TimeSpan.FromSeconds(5)));
        await cancellation.CancelAsync();
        var error = await Assert.ThrowsAnyAsync<OperationCanceledException>(() => playing);
        Assert.Equal(cancellation.Token, error.CancellationToken);
        Assert.Single(speech.Invocations);
    }

    private static ServiceCollection CreateServices()
    {
        var services = new ServiceCollection();
        services.AddWebSprechenSpeechAssistantVoiceRuntime();
        services.AddWebSprechenSpeechAssistantVoiceInteraction();
        return services;
    }
}
