using System.Collections.Immutable;
using Moq;
using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Mda.Contracts.V1.FormContracts;
using Sprechen.Mda.Contracts.V1.Identifiers;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

internal sealed class FormClosingReviewTurnFlowTestHarness
{
    private readonly string _isoCode;
    private readonly Mock<IFormDialogRuntime> _interpreter;
    private readonly EvaluationSession _session;
    private readonly FormClosingReviewTurnFlow _flow;

    public FormClosingReviewTurnFlowTestHarness(params string?[] transcripts)
        : this("de", transcripts)
    {
    }

    private FormClosingReviewTurnFlowTestHarness(string isoCode, IEnumerable<string?> transcripts)
    {
        _isoCode = isoCode;
        Capture = new FormClosingReviewCapture(transcripts);
        var router = new Mock<IFormVoiceCommandGlobalCommandRouter>(MockBehavior.Loose);
        Earcon = new Mock<IEarconPlayer>(MockBehavior.Loose);
        Earcon
            .Setup(e => e.PlayAsync(It.IsAny<EarconId>(), It.IsAny<CancellationToken>()))
            .Returns(ValueTask.CompletedTask);
        _interpreter = new Mock<IFormDialogRuntime>(MockBehavior.Strict);
        // Standardmäßig ist beim Abschluss kein Feld ausgewählt. Einzelne Tests simulieren
        // ein weiterhin ausgewähltes letztes Feld oder einen Feldwechsel durch einen Sprung.
        NoFocusedField();
        _session = new EvaluationSession("closing-session", EvaluationChannel.Voice, "app", "app/current");
        StateTracker = new FormVoiceCommandStateTracker(Mock.Of<IEvaluationTelemetry>(), _session);
        StateTracker.BeginFieldPrompt("main");
        Commands = new FormClosingReviewCommands(_session, router);

        _flow = new FormClosingReviewTurnFlow(Capture.Speech.Object, Commands.CreateExecutionService());
    }

    public static FormClosingReviewTurnFlowTestHarness ForLanguage(string isoCode, params string?[] transcripts)
        => new(isoCode, transcripts);

    public FormClosingReviewCapture Capture { get; }

    public FormClosingReviewCommands Commands { get; }

    public Mock<IEarconPlayer> Earcon { get; }

    public FormVoiceCommandStateTracker StateTracker { get; }

    public Task<FormClosingReviewTurnResult> RunAsync(string? committedValueReadbackPrompt = null)
        => _flow.RunAsync(CreateContext(), _interpreter.Object, _session, StateTracker, committedValueReadbackPrompt, CancellationToken.None);

    public void NoFocusedField()
        => _interpreter.Setup(i => i.GetFocusedFieldIdAsync()).ReturnsAsync((string?)null);

    public void FocusedFieldAfterJump()
        => _interpreter
            .SetupSequence(i => i.GetFocusedFieldIdAsync())
            .ReturnsAsync((string?)null)
            .ReturnsAsync("favoriteColor");

    public void FocusedLastFieldThenPrevious()
        => _interpreter
            .SetupSequence(i => i.GetFocusedFieldIdAsync())
            .ReturnsAsync("lastField")
            .ReturnsAsync("previousField");

    private FormVoiceCommandContext CreateContext()
    {
        var form = new FormDescriptor
        {
            FormId = FormId.From("current"),
            DisplayName = new LocalizedText { [_isoCode] = "Teil 1" },
            Description = new LocalizedText { [_isoCode] = "Teil 1" },
            LatestContractVersion = "1",
            AvailableContractVersions = ["1"]
        };

        var application = new ApplicationDescriptor
        {
            ApplicationId = "app",
            DisplayName = new LocalizedText { [_isoCode] = "App" },
            Description = new LocalizedText { [_isoCode] = "App" },
            SupportedLanguages = [_isoCode],
            DefaultLanguage = _isoCode,
            Forms = [form]
        };

        var contract = new FormContract
        {
            SchemaVersion = "1",
            ContractVersion = "1",
            ApplicationId = "app",
            FormId = FormId.From("current"),
            DisplayName = new LocalizedText { [_isoCode] = "Teil 1" },
            SupportedLanguages = [_isoCode],
            DefaultLanguage = _isoCode,
            StrictLocalization = true,
            EntryFieldGroupId = FieldGroupId.From("main"),
            Variables = [],
            Fields = [],
            FieldGroups = []
        };

        return new FormVoiceCommandContext(
            SessionIdentity: new FormVoiceCommandSessionIdentity(
                IsoCode: _isoCode,
                ApplicationId: "app",
                FormId: "current",
                WakeWordActivationForms: []),
            Selection: new FormVoiceCommandSelectionContext(
                VoiceSettings: new VoiceDialogSettings(),
                Application: application,
                CompletedFormIds: ImmutableHashSet.Create<string>(StringComparer.OrdinalIgnoreCase),
                Form: form,
                Contract: contract),
            Values: new FormVoiceCommandValueSnapshot(
                ValuesByVariableId: ImmutableDictionary.Create<string, string>(StringComparer.OrdinalIgnoreCase),
                SharedAdoptions: []));
    }
}
