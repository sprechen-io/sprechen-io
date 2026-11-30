using Xunit;

namespace Sprechen.Forms.Tests.Services;

[Collection(nameof(EvaluationTelemetryAcceptedEventLoggerTests))]
public sealed class EvaluationTelemetryAcceptedEventLoggerDiagnosticDataTests
{
    private readonly EvaluationTelemetryAcceptedEventScenario _scenario = new();

    [Fact]
    public void AcceptAndLog_ValidationErrorOpened_InvalidSeverity_DoesNotLog()
    {
        _scenario.AssertRejectedWithoutLogging(
            "validation_error_opened",
            """{"error_code":"D-VALIDATION","severity":"critical","scope":"field","trigger":"user_input","canonical_transitions":[]}""");
    }

    [Fact]
    public void AcceptAndLog_ValidationErrorOpened_UnsupportedScopeValue_DoesNotLog()
    {
        _scenario.AssertRejectedWithoutLogging(
            "validation_error_opened",
            """{"error_code":"D-VALIDATION","severity":"error","scope":"section","trigger":"user_input","canonical_transitions":[]}""");
    }

    [Fact]
    public void AcceptAndLog_ValidationErrorOpened_WithUnexpectedProperty_DoesNotLog()
    {
        _scenario.AssertRejectedWithoutLogging(
            "validation_error_opened",
            """{"error_code":"D-VALIDATION","severity":"error","scope":"field","extra":"x","trigger":"user_input","canonical_transitions":[]}""");
    }

    [Fact]
    public void AcceptAndLog_ValidationErrorOpened_WithUppercaseSeverity_DoesNotLog()
    {
        _scenario.AssertRejectedWithoutLogging(
            "validation_error_opened",
            """{"error_code":"D-VALIDATION","severity":"ERROR","scope":"field","trigger":"user_input","canonical_transitions":[]}""");
    }

    [Fact]
    public void AcceptAndLog_ValidationErrorOpened_WithoutTrigger_DoesNotLog()
    {
        // Der Auslöser unterscheidet, wie der Validierungsfehler entstanden ist.

        _scenario.AssertRejectedWithoutLogging(
            "validation_error_opened",
            """{"error_code":"D-VALIDATION","severity":"error","scope":"field","canonical_transitions":[]}""");
    }

    [Fact]
    public void AcceptAndLog_ValidationErrorOpened_WithUnmodeledTrigger_DoesNotLog()
    {
        _scenario.AssertRejectedWithoutLogging(
            "validation_error_opened",
            """{"error_code":"D-VALIDATION","severity":"error","scope":"field","trigger":"because","canonical_transitions":[]}""");
    }

    [Fact]
    public void AcceptAndLog_SttError_WithTrigger_DoesNotLog()
    {
        _scenario.AssertRejectedWithoutLogging(
            "stt_error",
            """{"error_code":"D-STT","severity":"warning","scope":"field","trigger":"system_recognition","canonical_transitions":[]}""");
    }

    [Fact]
    public void AcceptAndLog_SttError_WithTheValidationDiagnosis_DoesNotLog()
    {
        _scenario.AssertRejectedWithoutLogging(
            "stt_error",
            """{"error_code":"D-VALIDATION","severity":"warning","scope":"field","canonical_transitions":[]}""");
    }

    [Fact]
    public void AcceptAndLog_NavigationError_WithTheRecognitionDiagnosis_DoesNotLog()
    {
        _scenario.AssertRejectedWithoutLogging(
            "navigation_error",
            """{"error_code":"D-STT","severity":"error","scope":"cross_group","canonical_transitions":[]}""");
    }
}
