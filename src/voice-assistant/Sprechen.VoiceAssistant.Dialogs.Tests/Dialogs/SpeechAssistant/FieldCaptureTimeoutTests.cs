using System.Collections.Immutable;
using Moq;
using Sprechen.Mda.Contracts.V1.Catalog;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(FieldChoiceKeytermCaptureWiringTests))]
public sealed class FieldCaptureTimeoutTests
{
    [Theory]
    [InlineData(ValueTypeKinds.Enum)]
    [InlineData(ValueTypeKinds.Set)]
    public async Task CaptureAsync_OptionListingField_UsesModeledInitialSilenceTimeout(string valueTypeKind)
    {
        FormVoiceCommandCaptureSettings? receivedCaptureSettings = null;
        var speechService = new Mock<IFormVoiceCommandSpeechService>(MockBehavior.Strict);
        FieldTranscriptCaptureSpeech.RespondWith(
            speechService, "Blau", 95,
            (captureSettings, _) => receivedCaptureSettings = captureSettings);

        var voiceSettings = new VoiceDialogSettings
        {
            NoInputTimeoutMs = 10000,
            MaxRetries = 0,
            SttMinConfidenceToAccept = 91,
            SttMinConfidenceToConfirm = 73
        };
        var options = ImmutableArray.Create(
            new FormChoiceOption("c1", "Blau"),
            new FormChoiceOption("c2", "Rot"));
        var (capture, turnContext) = FieldCaptureScenarioFixture.CreateCapture(
            speechService.Object,
            valueTypeKind,
            options,
            voiceSettings);

        await capture.CaptureAsync(turnContext, InputMode.Voice, CancellationToken.None);

        Assert.NotNull(receivedCaptureSettings);
        Assert.Equal(18000, receivedCaptureSettings.VoiceSettings.NoInputTimeoutMs);
        Assert.Equal(91, receivedCaptureSettings.VoiceSettings.SttMinConfidenceToAccept);
        Assert.Equal(73, receivedCaptureSettings.VoiceSettings.SttMinConfidenceToConfirm);
    }

    [Theory]
    [InlineData(ValueTypeKinds.Integer)]
    [InlineData(ValueTypeKinds.Boolean)]
    public async Task CaptureAsync_SimpleField_UsesBaseNoInputTimeout(string valueTypeKind)
    {
        FormVoiceCommandCaptureSettings? receivedCaptureSettings = null;
        var speechService = new Mock<IFormVoiceCommandSpeechService>(MockBehavior.Strict);
        FieldTranscriptCaptureSpeech.RespondWith(
            speechService, "7", 95,
            (captureSettings, _) => receivedCaptureSettings = captureSettings);

        var voiceSettings = new VoiceDialogSettings
        {
            NoInputTimeoutMs = 10000,
            MaxRetries = 0
        };
        var (capture, turnContext) = FieldCaptureScenarioFixture.CreateCapture(
            speechService.Object,
            valueTypeKind,
            options: [],
            voiceSettings);

        await capture.CaptureAsync(turnContext, InputMode.Voice, CancellationToken.None);

        Assert.NotNull(receivedCaptureSettings);
        Assert.Equal(10000, receivedCaptureSettings.VoiceSettings.NoInputTimeoutMs);
    }

    [Fact]
    public async Task CaptureAsync_SimpleFieldAfterOptionListingField_UsesBaseNoInputTimeout()
    {
        var receivedTimeouts = new List<int?>();
        var speechService = new Mock<IFormVoiceCommandSpeechService>(MockBehavior.Strict);
        FieldTranscriptCaptureSpeech.RespondWith(
            speechService, "7", 95,
            (captureSettings, _) => receivedTimeouts.Add(captureSettings.VoiceSettings.NoInputTimeoutMs));

        var voiceSettings = new VoiceDialogSettings
        {
            NoInputTimeoutMs = 10000,
            MaxRetries = 0
        };
        var options = ImmutableArray.Create(
            new FormChoiceOption("c1", "Blau"),
            new FormChoiceOption("c2", "Rot"));
        var (capture, optionTurnContext) = FieldCaptureScenarioFixture.CreateCapture(
            speechService.Object,
            ValueTypeKinds.Set,
            options,
            voiceSettings);
        var simpleTurnContext = FieldCaptureScenarioFixture.CreateTurnContext(
            ValueTypeKinds.Integer, options: [], voiceSettings);

        await capture.CaptureAsync(optionTurnContext, InputMode.Voice, CancellationToken.None);
        await capture.CaptureAsync(simpleTurnContext, InputMode.Voice, CancellationToken.None);

        Assert.Equal([18000, 10000], receivedTimeouts);
    }
}
