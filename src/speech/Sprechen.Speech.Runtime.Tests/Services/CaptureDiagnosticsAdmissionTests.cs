using Sprechen.Speech.App.Contracts.Services;
using Sprechen.Speech.Runtime.Tests.TestDoubles;

namespace Sprechen.Speech.Runtime.Tests.Services;

/// <summary>
/// Prüft die Freigabe von Aufnahmeberichten und die übertragenen Diagnosefelder.
/// Ein aktiver Diagnosemodus erlaubt den Versand auch bei deaktivierter Gerätefreigabe;
/// ohne Diagnosemodus enthält die Ausgabe keine Sitzungskennung.
/// </summary>
public sealed class CaptureDiagnosticsAdmissionTests
{
    [Fact]
    public async Task WithoutAnyDeviceSetupAndOutsideAStudyRun_TheReportIsStillSent()
    {
        using var delivery = new CaptureDiagnosticsHttpFixture(diagnosticsAdmitted: true);

        await delivery.SendAsync(CreateReport());

        Assert.Equal(1, delivery.Requests);
    }

    [Fact]
    public async Task WhenTheFlagIsExplicitlyDisabled_NothingLeavesTheDevice()
    {
        // Ohne aktiven Diagnosemodus muss die deaktivierte Gerätefreigabe den Versand verhindern.
        using var delivery = new CaptureDiagnosticsHttpFixture(diagnosticsAdmitted: false);

        await delivery.SendAsync(CreateReport());

        Assert.Equal(0, delivery.Requests);
    }

    [Fact]
    public async Task TheSentPayloadCarriesTheFaultKind_BecauseTheServerLogsOnlyWhatItReceives()
    {
        // Die Fehlerart muss unter dem vereinbarten JSON-Feldnamen übertragen werden,
        // damit der getrennt geprüfte Empfänger sie auswerten kann.
        using var delivery = new CaptureDiagnosticsHttpFixture(diagnosticsAdmitted: true);

        var payload = await delivery.SendAndReadPayloadAsync(
            new CaptureDiagnosticsReport(
                CaptureSeq: 1,
                Outcome: "failed",
                ArmedToOutcomeMs: 0,
                CaptureMode: "Listening",
                StartContext: "CleanListening",
                CapturedChunks: 0,
                PeakAmplitude: 0,
                FaultKind: "InvalidOperationException"));

        Assert.True(
            payload.TryGetProperty("faultKind", out var faultKind),
            "der gesendete Rumpf traegt kein faultKind: " + payload.GetRawText());
        Assert.Equal("InvalidOperationException", faultKind.GetString());
    }

    [Fact]
    public async Task TheSentPayloadCarriesTheTurnId_BecauseTheRecognitionJoinReadsItFromTheReport()
    {
        // turnId verbindet den Aufnahmebericht mit dem zugehörigen Erkennungsergebnis.
        using var delivery = new CaptureDiagnosticsHttpFixture(diagnosticsAdmitted: true);

        var payload = await delivery.SendAndReadPayloadAsync(
            new CaptureDiagnosticsReport(
                CaptureSeq: 1,
                Outcome: "speech",
                ArmedToOutcomeMs: 800,
                CaptureMode: "Listening",
                StartContext: "CleanListening",
                CapturedChunks: 12,
                PeakAmplitude: 700,
                TurnId: "6f2a1d4b8c3e4f5a9b0c1d2e3f405162"));

        Assert.True(
            payload.TryGetProperty("turnId", out var turnId),
            "der gesendete Rumpf traegt kein turnId: " + payload.GetRawText());
        Assert.Equal("6f2a1d4b8c3e4f5a9b0c1d2e3f405162", turnId.GetString());
    }

    [Fact]
    public async Task TheSentPayloadCarriesTheWindowAndTrackProcessing_BecauseTheServerLogsOnlyWhatItReceives()
    {
        var processing = new FixedCaptureTrackProcessingReader(
            new CaptureTrackProcessing(EchoCancellation: true, NoiseSuppression: true, AutoGainControl: false));
        using var delivery = new CaptureDiagnosticsHttpFixture(diagnosticsAdmitted: true, trackProcessing: processing);

        var payload = await delivery.SendAndReadPayloadAsync(
            new CaptureDiagnosticsReport(
                CaptureSeq: 1,
                Outcome: "digital_silence",
                ArmedToOutcomeMs: 3670,
                CaptureMode: "ShortConfirmation",
                StartContext: "AssistantPlaybackRecentlySettledIdle",
                CapturedChunks: 40,
                PeakAmplitude: 0,
                Window: new CaptureWindowObservation(40, true, 12000)));

        Assert.Equal(40, payload.GetProperty("observedFrames").GetInt32());
        Assert.True(payload.GetProperty("startCursorHandedOff").GetBoolean());
        Assert.Equal(12000, payload.GetProperty("lookbackBytes").GetInt32());
        Assert.True(payload.GetProperty("echoCancellation").GetBoolean());
        Assert.True(payload.GetProperty("noiseSuppression").GetBoolean());
        Assert.False(payload.GetProperty("autoGainControl").GetBoolean());
    }

    [Fact]
    public async Task TheSentPayloadCarriesFloorAndAppliedThreshold_BecauseThePeakIsMeaninglessWithoutThem()
    {
        using var delivery = new CaptureDiagnosticsHttpFixture(diagnosticsAdmitted: true);

        var payload = await delivery.SendAndReadPayloadAsync(
            new CaptureDiagnosticsReport(
                CaptureSeq: 1,
                Outcome: "no_speech",
                ArmedToOutcomeMs: 1200,
                CaptureMode: "Listening",
                StartContext: "CleanListening",
                CapturedChunks: 183,
                PeakAmplitude: 288,
                EstimatedFloor: 40,
                AppliedOnsetThreshold: 350));

        Assert.Equal(40, payload.GetProperty("estimatedFloor").GetInt32());
        Assert.Equal(350, payload.GetProperty("appliedOnsetThreshold").GetInt32());
    }

    [Fact]
    public async Task WhenTheFlagIsDisabledButTheDiagnosticModeIsOn_TheReportIsSent()
    {
        var mode = new FixedDiagnosticOperatingMode { IsDiagnostic = true };
        using var delivery = new CaptureDiagnosticsHttpFixture(diagnosticsAdmitted: false, mode);

        await delivery.SendAsync(CreateReport());

        Assert.Equal(1, delivery.Requests);
    }

    [Fact]
    public async Task WithoutDiagnosticMode_ThePayloadDoesNotCarrySessionIdentity()
    {
        using var delivery = new CaptureDiagnosticsHttpFixture(diagnosticsAdmitted: true);

        var payload = await delivery.SendAndReadPayloadAsync(CreateReport());

        Assert.False(payload.TryGetProperty("sessionId", out _));
        Assert.False(payload.TryGetProperty("operatingMode", out _));
    }

    [Fact]
    public async Task WithDiagnosticMode_ThePayloadCarriesSessionAndMode()
    {
        var mode = new FixedDiagnosticOperatingMode
        {
            IsDiagnostic = true,
            SessionId = "session-abc",
            ClientCorrelationId = "cid-abc",
        };
        using var delivery = new CaptureDiagnosticsHttpFixture(diagnosticsAdmitted: false, mode);

        var payload = await delivery.SendAndReadPayloadAsync(CreateReport());

        Assert.Equal("session-abc", payload.GetProperty("sessionId").GetString());
        Assert.Equal("cid-abc", payload.GetProperty("clientCorrelationId").GetString());
        Assert.Equal(DiagnosticOperatingModeNames.Diagnostic, payload.GetProperty("operatingMode").GetString());
    }

    private static CaptureDiagnosticsReport CreateReport()
        => new(
            CaptureSeq: 1,
            Outcome: "no_speech",
            ArmedToOutcomeMs: 1200.0d,
            CaptureMode: "Listening",
            StartContext: "armed",
            CapturedChunks: 0,
            PeakAmplitude: 3);
}
