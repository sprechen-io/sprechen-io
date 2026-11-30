namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(FormGlobalCommandParserTests))]
public sealed class FormGlobalCommandParserWakePrefixTests
{
    // Die Tests übergeben die zulässigen Befehlspräfixe ausdrücklich an den Parser.
    private static readonly string[] GuideFamilyForms = ["okay guide", "ok guide"];

    [Fact]
    public void HasCommandLeadIn_WhenTranscriptStartsWithAcceptedAnchorAndCommandBody_ReturnsTrue()
    {
        Assert.True(FormGlobalCommandParser.HasCommandLeadIn("okay guide weiter", GuideFamilyForms));
        // Auch die Erkennungsvariante „ok guide“ ist als Präfix zugelassen.
        Assert.True(FormGlobalCommandParser.HasCommandLeadIn("ok guide hilfe", GuideFamilyForms));
    }

    [Fact]
    public void HasCommandLeadIn_WhenTranscriptDoesNotStartWithAcceptedAnchor_ReturnsFalse()
    {
        Assert.False(FormGlobalCommandParser.HasCommandLeadIn("weiter bitte", GuideFamilyForms));
        // „okay“ allein gehört nicht zu den hier zugelassenen Präfixen.
        Assert.False(FormGlobalCommandParser.HasCommandLeadIn("okay weiter", GuideFamilyForms));
        // Ein Präfix als Teil eines längeren Wortes genügt nicht.
        Assert.False(FormGlobalCommandParser.HasCommandLeadIn("okayguidexyz weiter", GuideFamilyForms));
        Assert.False(FormGlobalCommandParser.HasCommandLeadIn("okguidexyz hilfe", GuideFamilyForms));
        // Zwischen Präfix und Befehl muss eine Wortgrenze liegen.
        Assert.False(FormGlobalCommandParser.HasCommandLeadIn("okguidehilfe", GuideFamilyForms));
    }

    [Theory]
    [InlineData("okguide hilfe", "ok guide")] // Zusammengezogene Erkennungsvariante mit getrenntem Befehl.
    [InlineData("okayguide weiter", "okay guide")] // Zusammengezogenes Aktivierungspräfix mit getrenntem Befehl.
    [InlineData("okayasistente ayuda", "okay asistente")] // Spanisches Präfix ohne inneres Leerzeichen, danach ein getrennter Befehl.
    public void HasCommandLeadIn_GluedRendering_AcceptsLeadIn(string transcript, string acceptedForm)
    {
        // Das fehlende Leerzeichen innerhalb des Präfixes verhindert die Erkennung nicht.
        Assert.True(FormGlobalCommandParser.HasCommandLeadIn(transcript, [acceptedForm]));
    }

    [Theory]
    [InlineData("okay asistente ayuda", "okay asistente")] // Spanisch.
    [InlineData("okay guida aiuto", "okay guida")] // Italienisch.
    public void HasCommandLeadIn_PerLanguage_AcceptsThatLanguagesForm(string transcript, string acceptedForm)
    {
        Assert.True(FormGlobalCommandParser.HasCommandLeadIn(transcript, [acceptedForm]));
    }

    [Fact]
    public void HasCommandLeadIn_DoesNotAcceptAnotherLanguagesForm()
    {
        // Mit dem italienischen Präfix ist „okay guide“ nicht zugelassen.
        Assert.False(FormGlobalCommandParser.HasCommandLeadIn("okay guide help", ["okay guida"]));
    }

    [Theory]
    [InlineData("okay guide")]
    [InlineData("Okay Guide")]
    [InlineData("Okay Guide.")]
    [InlineData("ok guide")]
    public void IsBareCommandAnchor_WhenTranscriptIsOnlyTheAnchor_ReturnsTrue(string transcript)
    {

        Assert.True(FormGlobalCommandParser.IsBareCommandAnchor(transcript, GuideFamilyForms));
    }

    [Theory]
    [InlineData("okay guide weiter")] // Präfix mit folgendem Befehl.
    [InlineData("okay guide hilfe")]
    [InlineData("weiter")]
    [InlineData("hilfeweg 12")]
    [InlineData("okayguidexyz")] // Das Präfix ist nur Teil eines längeren Wortes.
    [InlineData("okguidexyz")] // Auch zusammengezogen nur Teil eines längeren Wortes.
    [InlineData("okay")] // Kein vollständiges zugelassenes Präfix.
    public void IsBareCommandAnchor_WhenTranscriptHasMoreThanTheAnchor_ReturnsFalse(string transcript)
    {
        Assert.False(FormGlobalCommandParser.IsBareCommandAnchor(transcript, GuideFamilyForms));
    }

    [Theory]
    [InlineData("okguide", "ok guide")] // Zusammengezogene Erkennungsvariante ohne Befehl.
    [InlineData("okayguide", "okay guide")] // Zusammengezogenes Aktivierungspräfix ohne Befehl.
    [InlineData("okayasistente", "okay asistente")] // Spanisches Präfix ohne inneres Leerzeichen und ohne Befehl.
    public void IsBareCommandAnchor_GluedRendering_ReturnsTrue(string transcript, string acceptedForm)
    {
        // Auch ohne inneres Leerzeichen wird das alleinstehende Präfix erkannt.
        Assert.True(FormGlobalCommandParser.IsBareCommandAnchor(transcript, [acceptedForm]));
    }

    [Fact]
    public void Parser_FoldsDiacritics_WhenMatchingAccentedAcceptedForm()
    {
        // Das künstliche Beispiel mit Akzent prüft die Normalisierung innerhalb des Parsers:
        // Ein Transkript ohne Akzent muss zur zugelassenen Form mit Akzent passen.
        Assert.True(FormGlobalCommandParser.HasCommandLeadIn("okay guia ayuda", ["okay guía"]));
        Assert.True(FormGlobalCommandParser.IsBareCommandAnchor("okay guía", ["okay guía"]));
        Assert.True(FormGlobalCommandParser.IsBareCommandAnchor("okay guia", ["okay guía"]));
    }

    [Theory]
    [InlineData("ok")]
    [InlineData("okay")]
    [InlineData("Okay")]
    public void BareLeadInToken_WithNoName_IsNeitherLeadInNorBareAnchor(string transcript)
    {
        // „ok“ und „okay“ ohne Namen sind weder vollständige Befehlspräfixe noch
        // alleinstehende zusammengesetzte Präfixe. Ihre mögliche Bedeutung als Zustimmung
        // wird getrennt über die yesTokens des Sprachlexikons behandelt.
        Assert.False(FormGlobalCommandParser.HasCommandLeadIn(transcript, GuideFamilyForms));
        Assert.False(FormGlobalCommandParser.IsBareCommandAnchor(transcript, GuideFamilyForms));
    }
}
