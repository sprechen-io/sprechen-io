using Sprechen.Web.HostSupport.Endpoints;
using Xunit;
using static Sprechen.Web.HostSupport.Tests.Endpoints.DiagnosticsFieldCoverage;

namespace Sprechen.Web.HostSupport.Tests.Endpoints;

/// <summary>
/// Vergleicht die serverseitige Positivliste mit den hier aufgeführten Feldern des Wiedergabeberichts.
/// Die Vergleichsliste wird von Hand gepflegt und nimmt neue Clientfelder mit auf.
/// </summary>
public sealed class PlaybackDiagnosticsFieldCoverageTests
{
    private static readonly string[] SentByTheClient =
    [
        EventField,
        "utteranceSeq",
        TimestampField,
        "writtenSeconds",
        "playedOutSeconds",
        "underruns",
        "underrunOutputFrames",
        "silentOutputWindows",
        "maxContiguousSilentMs",
        "outputSampleRate",
        "keepAlive",
        "playbackPath",
        "streamingSinkStatus",
        "firstContentLeadMs",
        "firstContentCtxState",
        "droppedFrames",
        "starvedQuanta",
        "onsetPeakDbfs",
        "onsetFrames",
        "drainOutcome",
        "drainMs",
        "ctxState",
        "ctxStateEvents",
        "visibilityEvents",
        ..DiagnosticModeFields,
    ];

    [Fact]
    public void EverySentFieldIsDecidedAbout()
    {
        AssertAllSentFieldsAreLoggable(
            typeof(PlaybackDiagnosticsEndpoint),
            SentByTheClient,
            "The player sends fields the host drops: ");
    }

    [Fact]
    public void SessionModeAndRunAreLoggable_BecauseAFieldTheListDoesNotKnowIsDropped()
    {
        AssertDiagnosticModeFieldsAreLoggable(typeof(PlaybackDiagnosticsEndpoint));
    }

    [Fact]
    public void TheAllowListNamesNothingTheClientDoesNotSend()
    {
        AssertAllLoggableFieldsAreSent(
            typeof(PlaybackDiagnosticsEndpoint),
            SentByTheClient,
            "Allow-list names fields nobody sends: ");
    }
}
