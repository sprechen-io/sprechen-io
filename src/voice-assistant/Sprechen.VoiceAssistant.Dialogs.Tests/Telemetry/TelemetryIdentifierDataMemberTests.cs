using System.Text.Json;
using Sprechen.Mda.Contracts.V1.Telemetry;
using Sprechen.Speech.App.Contracts.Services;
using Sprechen.Speech.TestDoubles;
using Sprechen.VoiceAssistant.Dialogs.Tests.Services;

using EvaluationTelemetryImpl = Sprechen.VoiceAssistant.EvaluationTelemetry.EvaluationTelemetry;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Telemetry.DataMemberTelemetryScenario;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Telemetry;

[Collection(nameof(EveryDataMemberRuleIsTheModelsTests))]
public sealed class TelemetryIdentifierDataMemberTests
{
    [Theory]
    [InlineData("field_id", "pattern", " email ")]
    [InlineData("field_id", "pattern", "   ")]
    [InlineData("field_id", "minLength", "")]
    [InlineData("field_id", "type", null)]
    public async Task AFieldIdTheModelRefuses_IsRefusedAtThatMemberAndKeyword(string member, string keyword, string fieldId)
    {
        await AssertRefusedAsync(member, keyword, (telemetry, session) => telemetry.TrackNoSpeechDetected(session, fieldId));
    }

    // Auch bei einem kanonischen Übergang muss die Ablehnung das ursprüngliche Datenmember benennen.
    [Fact]
    public async Task APaddedFieldIdOnATransitionCarryingLine_IsRefusedAtTheMember()
    {
        await AssertRefusedAsync("field_id", "pattern", (telemetry, session) => telemetry.TrackFieldFocus(session, " email "));
    }

    [Theory]
    [InlineData("application_id", "pattern", " test-app ")]
    [InlineData("application_id", "pattern", "9app")]
    [InlineData("application_id", "pattern", "invalid/app")]
    [InlineData("application_id", "pattern", "   ")]
    [InlineData("application_id", "minLength", "")]
    public async Task AnApplicationIdTheModelRefuses_IsRefusedAtThatMemberAndKeyword(string member, string keyword, string? applicationId)
    {
        var logger = new CapturingLogger<EvaluationTelemetryImpl>();
        var telemetry = CreateTelemetry(preparedStudyRun: true, logger: logger);
        var exception = await Assert.ThrowsAsync<JsonException>(() => telemetry.StartSessionAsync(
            applicationId!,
            "form-1",
            "de",
            EvaluationChannel.Voice,
            CancellationToken.None));

        Assert.Contains("/" + member + " " + keyword, exception.Message, StringComparison.Ordinal);

        // Ein abgelehnter Start darf keine Protokolleinträge erzeugen.
        Assert.Empty(logger.Entries);
    }

    // Eine fehlende application_id wird bereits vor der ersten Ereignishülle als fehlendes Argument abgelehnt.
    [Fact]
    public async Task AMissingApplicationId_IsRefusedBeforeTheFirstLineExists()
    {
        var logger = new CapturingLogger<EvaluationTelemetryImpl>();
        var telemetry = CreateTelemetry(preparedStudyRun: true, logger: logger);

        await Assert.ThrowsAsync<ArgumentNullException>(() => telemetry.StartSessionAsync(
            null!,
            "form-1",
            "de",
            EvaluationChannel.Voice,
            CancellationToken.None));

        Assert.Empty(logger.Entries);
    }
}
