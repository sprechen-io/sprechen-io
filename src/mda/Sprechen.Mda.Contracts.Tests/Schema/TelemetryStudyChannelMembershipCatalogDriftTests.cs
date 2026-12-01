using Sprechen.Mda.Contracts.V1.Telemetry;

namespace Sprechen.Mda.Contracts.Tests.Schema;

public sealed class TelemetryStudyChannelMembershipCatalogDriftTests
{
    [Fact]
    public void Catalog_Keys_MatchTelemetryEventNames()
    {
        var catalogEvents = TelemetryStudyChannelMembershipCatalog.All.Keys
            .ToHashSet(StringComparer.Ordinal);

        Assert.True(
            catalogEvents.SetEquals(TelemetryEventNames.All),
            "Catalog keys must equal TelemetryEventNames.All.");
    }

    [Fact]
    public void Catalog_VoiceEmittedDiagnostics_AreClassifiedAsNonComparableDiagnostics()
    {
        var diagnostics = TelemetryStudyChannelMembershipCatalog
            .EventsWith(TelemetryStudyChannelMembership.NonComparableDiagnostic);

        var voiceEmitted = TelemetryStudyChannelMembershipCatalog.VoiceEmittedDiagnosticEvents();
        var misclassified = voiceEmitted.Except(diagnostics, StringComparer.Ordinal).OrderBy(x => x).ToArray();

        Assert.NotEmpty(voiceEmitted);
        Assert.True(
            misclassified.Length == 0,
            $"Only non-comparable diagnostics may be listed as voice-emitted diagnostics. Misclassified: [{string.Join(", ", misclassified)}]");
    }

    [Fact]
    public void Catalog_Membership_IsDisjoint_AcrossCategories()
    {
        var both = TelemetryStudyChannelMembershipCatalog.EventsWith(TelemetryStudyChannelMembership.BothChannels);
        var voice = TelemetryStudyChannelMembershipCatalog.EventsWith(TelemetryStudyChannelMembership.VoiceOnly);
        var html = TelemetryStudyChannelMembershipCatalog.EventsWith(TelemetryStudyChannelMembership.HtmlOnly);
        var observer = TelemetryStudyChannelMembershipCatalog.EventsWith(TelemetryStudyChannelMembership.ObserverOnly);
        var diagnostic = TelemetryStudyChannelMembershipCatalog.EventsWith(TelemetryStudyChannelMembership.NonComparableDiagnostic);

        var total = both.Count + voice.Count + html.Count + observer.Count + diagnostic.Count;
        var union = new HashSet<string>(StringComparer.Ordinal);
        union.UnionWith(both);
        union.UnionWith(voice);
        union.UnionWith(html);
        union.UnionWith(observer);
        union.UnionWith(diagnostic);

        Assert.Equal(union.Count, total);
        Assert.Equal(TelemetryStudyChannelMembershipCatalog.All.Count, total);
    }

    [Theory]
    [MemberData(nameof(ExpectedMemberships))]
    public void Catalog_Membership_MatchesExpected(string eventName, TelemetryStudyChannelMembership expected)
    {
        Assert.Equal(expected, TelemetryStudyChannelMembershipCatalog.Membership(eventName));
    }

    public static IEnumerable<object[]> ExpectedMemberships() =>
    [
        ..MembershipRows(
            TelemetryStudyChannelMembership.BothChannels,
            "task_start",
            "task_end",
            "navigation_changed",
            "field_relevance_changed",
            "field_completion_changed",
            "field_group_relevance_changed",
            "field_group_completion_changed",
            "status_snapshot",
            "validation_error_opened",
            "validation_error_cleared",
            "navigation_error",
            "focus_change",
            "value_change"),
        ..MembershipRows(TelemetryStudyChannelMembership.ObserverOnly, "manual_step"),
        ..MembershipRows(TelemetryStudyChannelMembership.BothChannels, "ambiguity_resolved"),
        ..MembershipRows(
            TelemetryStudyChannelMembership.VoiceOnly,
            "stt_error",
            "intent_recognized",
            "command_recognition_failed",
            "no_speech_detected",
            "system_feedback",
            "input_mode_changed",
            "destructive_command_resolved",
            "barge_in",
            "conversational_pacing_signal"),
        ..MembershipRows(
            TelemetryStudyChannelMembership.NonComparableDiagnostic,
            "wake_word_listener_setup",
            "wake_word_acoustic_detection",
            "wake_word_capture_loop",
            "wake_word_transcription_rejection",
            "wake_stitch",
            "wake_word_miss",
            "wake_word_activation",
            "wake_word_fallback",
            "language_detected"),
    ];

    private static IEnumerable<object[]> MembershipRows(TelemetryStudyChannelMembership membership, params string[] eventNames) =>
        eventNames.Select(eventName => new object[] { eventName, membership });
}
