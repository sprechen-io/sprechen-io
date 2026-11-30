using Xunit;
using static Sprechen.Forms.Tests.Services.EvaluationTelemetryEventPayloadFixture;

namespace Sprechen.Forms.Tests.Services;

[Collection(nameof(EvaluationTelemetryAcceptedEventLoggerTests))]
public sealed class EvaluationTelemetryAcceptedEventLoggerDiagnosticDataTests
{
    private readonly EvaluationTelemetryAcceptedEventScenario _scenario = new();

    [Fact]
    public void AcceptAndLog_ValidationErrorOpened_InvalidSeverity_DoesNotLog()
    {
        var payload = CreateValidPayload() with
        {
            Event = "validation_error_opened",
            Data = ParseJson("""{"error_code":"D-VALIDATION","severity":"critical","scope":"field","trigger":"user_input","canonical_transitions":[]}"""),
        };

        var accepted = _scenario.AcceptAndLog(payload);

        Assert.False(accepted);
        Assert.Empty(_scenario.LogEntries);
    }

    [Fact]
    public void AcceptAndLog_ValidationErrorOpened_UnsupportedScopeValue_DoesNotLog()
    {
        var payload = CreateValidPayload() with
        {
            Event = "validation_error_opened",
            Data = ParseJson("""{"error_code":"D-VALIDATION","severity":"error","scope":"section","trigger":"user_input","canonical_transitions":[]}"""),
        };

        var accepted = _scenario.AcceptAndLog(payload);

        Assert.False(accepted);
        Assert.Empty(_scenario.LogEntries);
    }

    [Fact]
    public void AcceptAndLog_ValidationErrorOpened_WithUnexpectedProperty_DoesNotLog()
    {
        var payload = CreateValidPayload() with
        {
            Event = "validation_error_opened",
            Data = ParseJson("""{"error_code":"D-VALIDATION","severity":"error","scope":"field","extra":"x","trigger":"user_input","canonical_transitions":[]}"""),
        };

        var accepted = _scenario.AcceptAndLog(payload);

        Assert.False(accepted);
        Assert.Empty(_scenario.LogEntries);
    }

    [Fact]
    public void AcceptAndLog_ValidationErrorOpened_WithUppercaseSeverity_DoesNotLog()
    {
        var payload = CreateValidPayload() with
        {
            Event = "validation_error_opened",
            Data = ParseJson("""{"error_code":"D-VALIDATION","severity":"ERROR","scope":"field","trigger":"user_input","canonical_transitions":[]}"""),
        };

        var accepted = _scenario.AcceptAndLog(payload);

        Assert.False(accepted);
        Assert.Empty(_scenario.LogEntries);
    }

    [Fact]
    public void AcceptAndLog_ValidationErrorOpened_WithoutTrigger_DoesNotLog()
    {
        // Der Auslöser unterscheidet, wie der Validierungsfehler entstanden ist.

        var payload = CreateValidPayload() with
        {
            Event = "validation_error_opened",
            Data = ParseJson("""{"error_code":"D-VALIDATION","severity":"error","scope":"field","canonical_transitions":[]}"""),
        };

        Assert.False(_scenario.AcceptAndLog(payload));
        Assert.Empty(_scenario.LogEntries);
    }

    [Fact]
    public void AcceptAndLog_ValidationErrorOpened_WithUnmodeledTrigger_DoesNotLog()
    {
        var payload = CreateValidPayload() with
        {
            Event = "validation_error_opened",
            Data = ParseJson("""{"error_code":"D-VALIDATION","severity":"error","scope":"field","trigger":"because","canonical_transitions":[]}"""),
        };

        Assert.False(_scenario.AcceptAndLog(payload));
        Assert.Empty(_scenario.LogEntries);
    }

    [Fact]
    public void AcceptAndLog_SttError_WithTrigger_DoesNotLog()
    {
        var payload = CreateValidPayload() with
        {
            Event = "stt_error",
            Data = ParseJson("""{"error_code":"D-STT","severity":"warning","scope":"field","trigger":"system_recognition","canonical_transitions":[]}"""),
        };

        Assert.False(_scenario.AcceptAndLog(payload));
        Assert.Empty(_scenario.LogEntries);
    }

    [Fact]
    public void AcceptAndLog_SttError_WithTheValidationDiagnosis_DoesNotLog()
    {
        var payload = CreateValidPayload() with
        {
            Event = "stt_error",
            Data = ParseJson("""{"error_code":"D-VALIDATION","severity":"warning","scope":"field","canonical_transitions":[]}"""),
        };

        Assert.False(_scenario.AcceptAndLog(payload));
        Assert.Empty(_scenario.LogEntries);
    }

    [Fact]
    public void AcceptAndLog_NavigationError_WithTheRecognitionDiagnosis_DoesNotLog()
    {
        var payload = CreateValidPayload() with
        {
            Event = "navigation_error",
            Data = ParseJson("""{"error_code":"D-STT","severity":"error","scope":"cross_group","canonical_transitions":[]}"""),
        };

        Assert.False(_scenario.AcceptAndLog(payload));
        Assert.Empty(_scenario.LogEntries);
    }
}
