using Sprechen.Web.HostSupport.Endpoints;
using Xunit;
using static Sprechen.Web.HostSupport.Tests.Endpoints.DiagnosticsFieldCoverage;

namespace Sprechen.Web.HostSupport.Tests.Endpoints;

/// <summary>
/// Vergleicht die serverseitige Positivliste mit den hier aufgeführten Clientfeldern.
/// Die Vergleichsliste wird von Hand gepflegt und nimmt neue Clientfelder mit auf.
/// Die bewusste Auswahl je Feld begrenzt den Inhalt der Betriebsprotokolle.
/// Da die Übertragung per JSON ohne Referenz auf die Speech-Verträge erfolgt,
/// prüft CaptureDiagnosticsAdmissionTests die Sendeseite gesondert.
/// </summary>
public sealed class CaptureDiagnosticsFieldCoverageTests
{
    private static readonly string[] SentByTheClient =
    [
        EventField,
        "captureSeq",
        TimestampField,
        "turnId",
        "outcome",
        "armedToOutcomeMs",
        "captureMode",
        "startContext",
        "capturedChunks",
        "peakAmplitude",
        "estimatedFloor",
        "appliedOnsetThreshold",
        "faultKind",
        "observedFrames",
        "startCursorHandedOff",
        "lookbackBytes",
        "echoCancellation",
        "noiseSuppression",
        "autoGainControl",
        ..DiagnosticModeFields,
    ];

    [Fact]
    public void EverySentFieldIsDecidedAbout()
    {
        AssertAllSentFieldsAreLoggable(
            typeof(CaptureDiagnosticsEndpoint),
            SentByTheClient,
            "Der Client sendet Felder, die serverseitig stillschweigend verschwinden: ",
            ". Entweder aufnehmen oder hier ausdruecklich ausschliessen - genau dieses Vergessen "
            + "machte den Vorfall vom 2026-08-28 undiagnostizierbar.");
    }

    [Fact]
    public void TheFaultKindIsLoggable_BecauseItIsTheOneFieldThatExplainsAFailure()
    {
        Assert.Contains("faultKind", GetLoggableFields(typeof(CaptureDiagnosticsEndpoint)));
    }

    [Fact]
    public void SessionModeAndRunAreLoggable_BecauseAFieldTheListDoesNotKnowIsDropped()
    {
        AssertDiagnosticModeFieldsAreLoggable(typeof(CaptureDiagnosticsEndpoint));
    }

    [Fact]
    public void TheAllowListNamesNothingTheClientDoesNotSend()
    {
        AssertAllLoggableFieldsAreSent(
            typeof(CaptureDiagnosticsEndpoint),
            SentByTheClient,
            "Positivliste nennt Felder, die niemand sendet: ");
    }
}
