using Moq;
using Sprechen.Mda.Contracts.V1.Catalog;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

/// <summary>
/// Prüft die Telemetrieaufrufe für <c>nextError</c> und <c>nextOpenRequiredField</c> bei simuliertem Navigationsergebnis.
/// Ohne Ziel wird <c>TrackNavigationAidNoTarget</c> einmal aufgerufen, bei gefundenem Ziel nicht.
/// </summary>
public sealed class FormVoiceCommandNavigationAidNoTargetTelemetryTests
{
    private readonly Mock<IEvaluationFormTelemetry> _telemetry = new();
    private readonly IFormVoiceCommandSpeechService _speechService = CreateSpeechService();
    private readonly Mock<IFormDialogRuntime> _interpreter = new();

    [Fact]
    public async Task NextError_WhenNoOpenError_EmitsNavigationAidNoTargetOnce()
    {
        _interpreter
            .Setup(i => i.TryFocusNextErrorAsync())
            .ReturnsAsync((FormConstraintViolation?)null);

        var handler = new FormVoiceCommandErrorHandler(_telemetry.Object, _speechService);
        var context = CreateContext(_interpreter.Object, GlobalCommandIds.NextError);

        await handler.HandleAsync(context, CancellationToken.None);

        _telemetry.Verify(t => t.TrackNavigationAidNoTarget(context.Session, GlobalCommandIds.NextError), Times.Once);
    }

    [Fact]
    public async Task NextError_WhenErrorFound_NeverEmitsNavigationAidNoTarget()
    {
        _interpreter
            .Setup(i => i.TryFocusNextErrorAsync())
            .ReturnsAsync(new FormConstraintViolation(
                FieldId: "name",
                ConstraintId: "required",
                Severity: "error",
                Code: "REQUIRED",
                Message: "Pflichtfeld",
                Remediation: null,
                Scope: "field",
                FieldGroupId: null));

        var handler = new FormVoiceCommandErrorHandler(_telemetry.Object, _speechService);
        var context = CreateContext(_interpreter.Object, GlobalCommandIds.NextError);

        await handler.HandleAsync(context, CancellationToken.None);

        _telemetry.Verify(
            t => t.TrackNavigationAidNoTarget(It.IsAny<EvaluationSession>(), It.IsAny<string>()),
            Times.Never);
    }

    [Fact]
    public async Task NextOpenRequiredField_WhenNoOpenRequiredField_EmitsNavigationAidNoTargetOnce()
    {
        _interpreter
            .Setup(i => i.TryFocusNextOpenRequiredFieldAsync())
            .ReturnsAsync(new FocusNextOpenRequiredFieldResult(
                FocusNextOpenRequiredFieldResultKind.NoOpenRequiredField,
                TargetFieldId: null,
                RemainingOpenRequiredCount: 0));

        var handler = new FormVoiceCommandNextOpenRequiredFieldHandler(_telemetry.Object, _speechService);
        var context = CreateContext(_interpreter.Object, GlobalCommandIds.NextOpenRequiredField);

        await handler.HandleAsync(context, CancellationToken.None);

        _telemetry.Verify(t => t.TrackNavigationAidNoTarget(context.Session, GlobalCommandIds.NextOpenRequiredField), Times.Once);
    }

    [Fact]
    public async Task NextOpenRequiredField_WhenMoved_NeverEmitsNavigationAidNoTarget()
    {
        _interpreter
            .Setup(i => i.TryFocusNextOpenRequiredFieldAsync())
            .ReturnsAsync(new FocusNextOpenRequiredFieldResult(
                FocusNextOpenRequiredFieldResultKind.Moved,
                TargetFieldId: "name",
                RemainingOpenRequiredCount: 1));
        _interpreter
            .Setup(i => i.GetFocusedFieldAsync())
            .ReturnsAsync(NameFieldFormTestFixture.CreateFieldSnapshot());

        var handler = new FormVoiceCommandNextOpenRequiredFieldHandler(_telemetry.Object, _speechService);
        var context = CreateContext(_interpreter.Object, GlobalCommandIds.NextOpenRequiredField);

        await handler.HandleAsync(context, CancellationToken.None);

        _telemetry.Verify(
            t => t.TrackNavigationAidNoTarget(It.IsAny<EvaluationSession>(), It.IsAny<string>()),
            Times.Never);
    }

    private static IFormVoiceCommandSpeechService CreateSpeechService()
    {
        var speechService = new Mock<IFormVoiceCommandSpeechService>();
        speechService
            .Setup(s => s.SpeakSafeAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<VoiceDialogSettings>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        return speechService.Object;
    }

    private static FormVoiceCommandGlobalCommandContext CreateContext(
        IFormDialogRuntime interpreter,
        string commandId)
    {
        var contract = FormVoiceCommandContextFixture.CreateNameFieldContract("test-app", "form-1");
        var form = FormVoiceCommandContextFixture.CreateGermanForm("form-1", "Teil 1");
        var application = FormVoiceCommandContextFixture.CreateGermanApplication("test-app", "App", form);
        return FormVoiceCommandContextFixture.Create(
            new FormVoiceCommandGlobalCommandRequest(commandId, IsoCode: "de", Argument: null),
            FormVoiceCommandContextFixture.CreateSelection(application, form, contract),
            interpreter);
    }
}
