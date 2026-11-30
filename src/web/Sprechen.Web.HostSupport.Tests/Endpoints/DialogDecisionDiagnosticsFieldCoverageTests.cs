using Sprechen.Web.HostSupport.Endpoints;
using Xunit;
using static Sprechen.Web.HostSupport.Tests.Endpoints.DiagnosticsFieldCoverage;

namespace Sprechen.Web.HostSupport.Tests.Endpoints;

public sealed class DialogDecisionDiagnosticsFieldCoverageTests
{
    private static readonly string[] SentByTheClient =
    [
        "event",
        "name",
        "fields",
        ..DiagnosticModeFields,
    ];

    [Fact]
    public void EverySentFieldIsDecidedAbout()
    {
        AssertAllSentFieldsAreLoggable(
            typeof(DialogDecisionDiagnosticsEndpoint),
            SentByTheClient,
            "Der Client sendet Felder, die serverseitig stillschweigend verschwinden: ");
    }

    [Fact]
    public void TheAllowListNamesNothingTheClientDoesNotSend()
    {
        AssertAllLoggableFieldsAreSent(
            typeof(DialogDecisionDiagnosticsEndpoint),
            SentByTheClient,
            "Positivliste nennt Felder, die niemand sendet: ");
    }
}
