using Moq;
using System.Text.Json;
using Sprechen.Mda.Contracts.V1;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandFieldInteractionEntryPromptFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(FormVoiceCommandFieldInteractionHandlerTests))]
public sealed class FormVoiceCommandFieldInteractionHandlerSpellingOverrideTests
{
    private const string SpellingOverrideMarker = "buchstabieren";

    [Fact]
    public async Task HandleAsync_FirstSpellableFieldInSession_AnnouncesTheSpellingOverrideAtEntry()
    {
        var session = new EvaluationSession("test-session", EvaluationChannel.Voice, "test-app", "form-1");
        var stateTracker = new FormVoiceCommandStateTracker(new Mock<IEvaluationTelemetry>().Object, session);
        var contract = CreateTypedContract(("note", """{"kind":"string"}""", CodeStyle: false));

        var entryPrompt = await EnterFieldAndCaptureEntryPromptAsync(contract, fieldIndex: 0, session, stateTracker);

        Assert.Contains(SpellingOverrideMarker, entryPrompt, StringComparison.Ordinal);
    }

    [Fact]
    public async Task HandleAsync_FirstSpellableFieldIsCode_AlsoAnnouncesTheSpellingOverride()
    {
        // Auch ein Codefeld darf den Wechsel zum Buchstabiermodus anbieten.
        var session = new EvaluationSession("test-session", EvaluationChannel.Voice, "test-app", "form-1");
        var stateTracker = new FormVoiceCommandStateTracker(new Mock<IEvaluationTelemetry>().Object, session);
        var contract = CreateTypedContract(("iban", """{"kind":"string"}""", CodeStyle: true));

        var entryPrompt = await EnterFieldAndCaptureEntryPromptAsync(contract, fieldIndex: 0, session, stateTracker);

        Assert.Contains(SpellingOverrideMarker, entryPrompt, StringComparison.Ordinal);
    }

    [Fact]
    public async Task HandleAsync_LaterSpellableFieldInSameSession_DoesNotRepeatTheSpellingOverride()
    {
        var session = new EvaluationSession("test-session", EvaluationChannel.Voice, "test-app", "form-1");
        var stateTracker = new FormVoiceCommandStateTracker(new Mock<IEvaluationTelemetry>().Object, session);
        var contract = CreateTypedContract(
            ("note", """{"kind":"string"}""", CodeStyle: false),
            ("comment", """{"kind":"string"}""", CodeStyle: false));

        var firstEntryPrompt = await EnterFieldAndCaptureEntryPromptAsync(contract, fieldIndex: 0, session, stateTracker);
        var laterEntryPrompt = await EnterFieldAndCaptureEntryPromptAsync(contract, fieldIndex: 1, session, stateTracker);

        Assert.Contains(SpellingOverrideMarker, firstEntryPrompt, StringComparison.Ordinal);
        Assert.DoesNotContain(SpellingOverrideMarker, laterEntryPrompt, StringComparison.Ordinal);
    }

    [Fact]
    public async Task HandleAsync_ReEnteringTheSameSpellableField_DoesNotRepeatTheSpellingOverride()
    {
        var session = new EvaluationSession("test-session", EvaluationChannel.Voice, "test-app", "form-1");
        var stateTracker = new FormVoiceCommandStateTracker(new Mock<IEvaluationTelemetry>().Object, session);
        var contract = CreateTypedContract(("note", """{"kind":"string"}""", CodeStyle: false));

        var firstEntryPrompt = await EnterFieldAndCaptureEntryPromptAsync(contract, fieldIndex: 0, session, stateTracker);
        var reEntryPrompt = await EnterFieldAndCaptureEntryPromptAsync(contract, fieldIndex: 0, session, stateTracker);

        Assert.Contains(SpellingOverrideMarker, firstEntryPrompt, StringComparison.Ordinal);
        Assert.DoesNotContain(SpellingOverrideMarker, reEntryPrompt, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("""{"kind":"boolean"}""")]
    [InlineData("""{"kind":"integer"}""")]
    [InlineData("""{"kind":"enum","values":[{"code":"x","displayName":{"de":"X"}}]}""")]
    public async Task HandleAsync_NonSpellableField_NeverAnnouncesSpellingOverride_AndDoesNotConsumeTheLatch(string valueTypeJson)
    {
        // Die drei Fälle bieten Buchstabieren nicht an; der Hinweis bleibt für das folgende Textfeld verfügbar.
        var session = new EvaluationSession("test-session", EvaluationChannel.Voice, "test-app", "form-1");
        var stateTracker = new FormVoiceCommandStateTracker(new Mock<IEvaluationTelemetry>().Object, session);
        var contract = CreateTypedContract(
            ("choice", valueTypeJson, CodeStyle: false),
            ("note", """{"kind":"string"}""", CodeStyle: false));

        var nonSpellableEntryPrompt = await EnterFieldAndCaptureEntryPromptAsync(contract, fieldIndex: 0, session, stateTracker);
        var spellableEntryPrompt = await EnterFieldAndCaptureEntryPromptAsync(contract, fieldIndex: 1, session, stateTracker);

        Assert.DoesNotContain(SpellingOverrideMarker, nonSpellableEntryPrompt, StringComparison.Ordinal);

        Assert.Contains(SpellingOverrideMarker, spellableEntryPrompt, StringComparison.Ordinal);
    }

    [Fact]
    public async Task HandleAsync_NewSession_ReArmsSpellingOverrideAnnouncement()
    {
        // Ein neuer Zustandstracker erlaubt den Buchstabierhinweis auch in der zweiten Sitzung.
        var contract = CreateTypedContract(("note", """{"kind":"string"}""", CodeStyle: false));

        var firstSession = new EvaluationSession("session-1", EvaluationChannel.Voice, "test-app", "form-1");
        var firstTracker = new FormVoiceCommandStateTracker(new Mock<IEvaluationTelemetry>().Object, firstSession);
        var firstSessionPrompt = await EnterFieldAndCaptureEntryPromptAsync(contract, fieldIndex: 0, firstSession, firstTracker);

        var secondSession = new EvaluationSession("session-2", EvaluationChannel.Voice, "test-app", "form-1");
        var secondTracker = new FormVoiceCommandStateTracker(new Mock<IEvaluationTelemetry>().Object, secondSession);
        var secondSessionPrompt = await EnterFieldAndCaptureEntryPromptAsync(contract, fieldIndex: 0, secondSession, secondTracker);

        Assert.Contains(SpellingOverrideMarker, firstSessionPrompt, StringComparison.Ordinal);
        Assert.Contains(SpellingOverrideMarker, secondSessionPrompt, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(PrivacyClass.Sensitive)]
    public async Task HandleAsync_ProtectionClassSpellableField_NeverAnnouncesSpellingOverride_AndDoesNotConsumeTheLatch(
        PrivacyClass privacyClass)
    {
        // Das sensible Textfeld bietet Buchstabieren nicht an und verbraucht den einmaligen Hinweis nicht.
        // Der Hinweis bleibt für das folgende ungeschützte Textfeld verfügbar.
        // Geheime Felder sind hier ausgenommen: Für sie wird die Spracheingabe bereits vor der Aufnahme gesperrt.
        var session = new EvaluationSession("test-session", EvaluationChannel.Voice, "test-app", "form-1");
        var stateTracker = new FormVoiceCommandStateTracker(new Mock<IEvaluationTelemetry>().Object, session);
        var contract = CreateTypedContract(
            ("secret", """{"kind":"string"}""", CodeStyle: false, privacyClass),
            ("note", """{"kind":"string"}""", CodeStyle: false, (PrivacyClass?)null));

        var protectionClassEntryPrompt = await EnterFieldAndCaptureEntryPromptAsync(contract, fieldIndex: 0, session, stateTracker);
        var spellableEntryPrompt = await EnterFieldAndCaptureEntryPromptAsync(contract, fieldIndex: 1, session, stateTracker);

        Assert.DoesNotContain(SpellingOverrideMarker, protectionClassEntryPrompt, StringComparison.Ordinal);

        Assert.Contains(SpellingOverrideMarker, spellableEntryPrompt, StringComparison.Ordinal);
    }

    private static FormContract CreateTypedContract(params (string FieldId, string ValueTypeJson, bool CodeStyle)[] fields)
        => CreateTypedContract(fields.Select(f => (f.FieldId, f.ValueTypeJson, f.CodeStyle, (PrivacyClass?)null)).ToArray());

    private static FormContract CreateTypedContract(params (string FieldId, string ValueTypeJson, bool CodeStyle, PrivacyClass? PrivacyClass)[] fields)
    {
        var variables = fields
            .Select(spec => new VariableDefinition
            {
                VariableId = VariableId.From(spec.FieldId),
                Name = spec.FieldId,
                ValueType = JsonDocument.Parse(spec.ValueTypeJson).RootElement,
                PrivacyClass = spec.PrivacyClass
            })
            .ToList();

        var fieldDefinitions = fields
            .Select(spec => new FieldDefinition
            {
                FieldId = FieldId.From(spec.FieldId),
                VariableId = VariableId.From(spec.FieldId),
                Label = new LocalizedText { ["de"] = spec.FieldId },
                CodeStyle = spec.CodeStyle,
                Editability = FieldEditability.UserEditable
            })
            .ToList();

        var members = fields
            .Select(spec => new FieldGroupMember { Kind = "field", FieldId = FieldId.From(spec.FieldId) })
            .ToList();

        return new FormContract
        {
            SchemaVersion = "1",
            ContractVersion = "1",
            ApplicationId = "app",
            FormId = FormId.From("current"),
            DisplayName = new LocalizedText { ["de"] = "Teil 1" },
            SupportedLanguages = ["de"],
            DefaultLanguage = "de",
            StrictLocalization = true,
            EntryFieldGroupId = FieldGroupId.From("main"),
            Variables = variables,
            Fields = fieldDefinitions,
            FieldGroups =
            [
                new FieldGroupDefinition
                {
                    FieldGroupId = FieldGroupId.From("main"),
                    Title = new LocalizedText { ["de"] = "Main" },
                    Members = members
                }
            ]
        };
    }
}
