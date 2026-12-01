namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

[CollectionDefinition(nameof(SessionEntryTimingCollection), DisableParallelization = true)]
public sealed class SessionEntryTimingCollection;

[Collection(nameof(SessionEntryTimingCollection))]
public sealed class SessionEntryTimingTests
{
    [Theory]
    [InlineData("de")]
    [InlineData("en")]
    [InlineData("fr")]
    [InlineData("es")]
    [InlineData("it")]
    public async Task TheOnboarding_StartsImmediatelyAfterTheWindowCloses(string isoCode)
    {
        // Gemessen wird die verstrichene Zeit vom Aufnahmeaufruf bis zur ersten folgenden
        // Sprachausgabeanforderung.
        var timing = new SessionEntryTimingTrace();
        var harness = await SessionEntryStartHarness.StartWithAcceptedEntryAsync(isoCode, timing);

        var lastWindow = harness.Events.Last(entry => entry.Kind == "record");
        var firstAfter = harness.Events
            .SkipWhile(entry => entry.At <= lastWindow.At)
            .First(entry => entry.Kind == "speak");

        var elapsed = firstAfter.At - lastWindow.At;
        var passed = elapsed < TimeSpan.FromMilliseconds(500);
        Assert.True(
            passed,
            passed ? null : $"the first TTS request followed the record call by {elapsed.TotalMilliseconds:F0} ms. "
                + "An accepted entry must run straight on."
                + Environment.NewLine + timing.Format(lastWindow.At, firstAfter.At));
    }
}
