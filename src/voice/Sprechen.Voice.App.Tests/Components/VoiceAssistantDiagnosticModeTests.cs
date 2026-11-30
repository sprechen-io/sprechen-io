using Bunit;
using Sprechen.Speech.App.Contracts.Services;

namespace Sprechen.Voice.App.Tests.Components;

[Collection(nameof(VoiceAssistantTests))]
public sealed class VoiceAssistantDiagnosticModeTests : VoiceAssistantRouteTestContext
{
    [Fact]
    public void OnInitialized_WithDebugPath_TurnsDiagnosticModeOnAndShowsTheNotice()
    {
        var cut = RenderCutWithUrl("https://localhost/debug");

        Assert.True(_diagnosticOperatingMode.IsDiagnostic);
        Assert.Equal(DiagnosticOperatingModeNames.Diagnostic, _diagnosticOperatingMode.OperatingModeMarker);
        Assert.NotEmpty(cut.FindAll("button.speech-surface"));
        var notice = cut.Find("[role='status']");
        Assert.Equal("polite", notice.GetAttribute("aria-live"));
        Assert.Equal("Diagnostic mode. This session is being recorded.", notice.TextContent.Trim());
    }

    [Fact]
    public void OnInitialized_WithHomePath_LeavesDiagnosticModeOff()
    {
        var cut = RenderCutWithUrl("https://localhost/");

        Assert.False(_diagnosticOperatingMode.IsDiagnostic);
        Assert.Empty(cut.FindAll("[role='status']"));
        Assert.NotEmpty(cut.FindAll("button.speech-surface"));
    }

    [Fact]
    public void OnInitialized_WithStudyPath_LeavesDiagnosticModeOffAndKeepsStudyIdentity()
    {
        var studyTelemetryContext = RenderWithUrl("https://localhost/umfrage/x9jdln");

        Assert.Equal("x9jdln", studyTelemetryContext.ParticipantId);
        Assert.False(_diagnosticOperatingMode.IsDiagnostic);
    }

    [Fact]
    public void OnInitialized_WithDebugStudyPath_TurnsDiagnosticModeOnAndKeepsStudyIdentity()
    {
        var studyTelemetryContext = RenderWithUrl("https://localhost/debug/umfrage/x9jdln");

        Assert.Equal("x9jdln", studyTelemetryContext.ParticipantId);
        Assert.True(_diagnosticOperatingMode.IsDiagnostic);
        Assert.Equal(DiagnosticOperatingModeNames.Diagnostic, _diagnosticOperatingMode.OperatingModeMarker);
    }

    [Fact]
    public void OnInitialized_WithDebugStudySegmentPath_TurnsDiagnosticModeOnAndShowsRefusal()
    {
        var cut = RenderCutWithUrl("https://localhost/debug/umfrage/x9jdln/variante/X");

        Assert.True(_diagnosticOperatingMode.IsDiagnostic);
        Assert.Empty(cut.FindAll("button.speech-surface"));
        Assert.Equal("Invalid study link", cut.Find("h1").TextContent.Trim());
    }
}
