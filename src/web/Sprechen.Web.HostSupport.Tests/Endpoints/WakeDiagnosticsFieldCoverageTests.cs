using Sprechen.Web.HostSupport.Endpoints;
using Xunit;
using static Sprechen.Web.HostSupport.Tests.Endpoints.DiagnosticsFieldCoverage;

namespace Sprechen.Web.HostSupport.Tests.Endpoints;

/// <summary>
/// Vergleicht die serverseitige Positivliste mit den hier aufgeführten Feldern des Aktivierungsberichts.
/// Die Vergleichsliste wird von Hand gepflegt und nimmt neue Clientfelder mit auf.
/// </summary>
public sealed class WakeDiagnosticsFieldCoverageTests
{
    private static readonly string[] SentByTheClient =
    [
        EventField,
        TimestampField,
        "transcriptLength",
        "normalizedTranscriptLength",
        "tokenCount",
        "evaluationStatus",
        "confidencePercent",
        "activationForms",
        "recognitionOnlyActivationForms",
        ..DiagnosticModeFields,
    ];

    [Fact]
    public void EverySentFieldIsDecidedAbout()
    {
        AssertAllSentFieldsAreLoggable(
            typeof(WakeDiagnosticsEndpoint),
            SentByTheClient,
            "The wake reporter sends fields the host drops: ");
    }

    [Fact]
    public void SessionModeAndRunAreLoggable_BecauseAFieldTheListDoesNotKnowIsDropped()
    {
        AssertDiagnosticModeFieldsAreLoggable(typeof(WakeDiagnosticsEndpoint));
    }

    [Fact]
    public void TheAllowListNamesNothingTheClientDoesNotSend()
    {
        AssertAllLoggableFieldsAreSent(
            typeof(WakeDiagnosticsEndpoint),
            SentByTheClient,
            "Allow-list names fields nobody sends: ");
    }
}
