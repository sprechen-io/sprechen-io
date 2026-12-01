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
        var contract = CreateTypedContract(("note", """{"kind":"string"}""", CodeStyle: false));

        var teaching = new FormFieldTeachingSession(contract);
        var entryPrompt = await teaching.CaptureEntryPromptAsync(fieldIndex: 0);

        Assert.Contains(SpellingOverrideMarker, entryPrompt, StringComparison.Ordinal);
    }

    [Fact]
    public async Task HandleAsync_FirstSpellableFieldIsCode_AlsoAnnouncesTheSpellingOverride()
    {
        // Auch ein Codefeld darf den Wechsel zum Buchstabiermodus anbieten.
        var contract = CreateTypedContract(("iban", """{"kind":"string"}""", CodeStyle: true));

        var teaching = new FormFieldTeachingSession(contract);
        var entryPrompt = await teaching.CaptureEntryPromptAsync(fieldIndex: 0);

        Assert.Contains(SpellingOverrideMarker, entryPrompt, StringComparison.Ordinal);
    }

    [Fact]
    public async Task HandleAsync_LaterSpellableFieldInSameSession_DoesNotRepeatTheSpellingOverride()
    {
        var contract = CreateTypedContract(
            ("note", """{"kind":"string"}""", CodeStyle: false),
            ("comment", """{"kind":"string"}""", CodeStyle: false));

        var teaching = new FormFieldTeachingSession(contract);
        var firstEntryPrompt = await teaching.CaptureEntryPromptAsync(fieldIndex: 0);
        var laterEntryPrompt = await teaching.CaptureEntryPromptAsync(fieldIndex: 1);

        Assert.Contains(SpellingOverrideMarker, firstEntryPrompt, StringComparison.Ordinal);
        Assert.DoesNotContain(SpellingOverrideMarker, laterEntryPrompt, StringComparison.Ordinal);
    }

    [Fact]
    public async Task HandleAsync_ReEnteringTheSameSpellableField_DoesNotRepeatTheSpellingOverride()
    {
        var contract = CreateTypedContract(("note", """{"kind":"string"}""", CodeStyle: false));

        var teaching = new FormFieldTeachingSession(contract);
        var firstEntryPrompt = await teaching.CaptureEntryPromptAsync(fieldIndex: 0);
        var reEntryPrompt = await teaching.CaptureEntryPromptAsync(fieldIndex: 0);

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
        var contract = CreateTypedContract(
            ("choice", valueTypeJson, CodeStyle: false),
            ("note", """{"kind":"string"}""", CodeStyle: false));

        var teaching = new FormFieldTeachingSession(contract);
        var nonSpellableEntryPrompt = await teaching.CaptureEntryPromptAsync(fieldIndex: 0);
        var spellableEntryPrompt = await teaching.CaptureEntryPromptAsync(fieldIndex: 1);

        Assert.DoesNotContain(SpellingOverrideMarker, nonSpellableEntryPrompt, StringComparison.Ordinal);

        Assert.Contains(SpellingOverrideMarker, spellableEntryPrompt, StringComparison.Ordinal);
    }

    [Fact]
    public async Task HandleAsync_NewSession_ReArmsSpellingOverrideAnnouncement()
    {
        // Ein neuer Zustandstracker erlaubt den Buchstabierhinweis auch in der zweiten Sitzung.
        var contract = CreateTypedContract(("note", """{"kind":"string"}""", CodeStyle: false));

        var (firstSessionPrompt, secondSessionPrompt) =
            await FormFieldTeachingSession.CaptureFirstEntryInTwoSessionsAsync(contract);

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
        var contract = CreateTypedContract(
            ("secret", """{"kind":"string"}""", CodeStyle: false, privacyClass),
            ("note", """{"kind":"string"}""", CodeStyle: false, (PrivacyClass?)null));

        var teaching = new FormFieldTeachingSession(contract);
        var protectionClassEntryPrompt = await teaching.CaptureEntryPromptAsync(fieldIndex: 0);
        var spellableEntryPrompt = await teaching.CaptureEntryPromptAsync(fieldIndex: 1);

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

        return GermanMainFormTestContract.Create(
            applicationId: "app",
            formId: FormId.From("current"),
            displayName: new LocalizedText { ["de"] = "Teil 1" },
            defaultLanguage: "de",
            variables: variables,
            fields: fieldDefinitions,
            fieldGroups:
            [
                new FieldGroupDefinition
                {
                    FieldGroupId = FieldGroupId.From("main"),
                    Title = new LocalizedText { ["de"] = "Main" },
                    Members = members
                }
            ]);
    }
}
