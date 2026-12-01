namespace Sprechen.VoiceAssistant.Behavior.Tests.Dialogs.SpeechAssistant;

internal static class SpeechAssistantSpokenPrompts
{
    internal static string[] Snapshot(RecordingTextToSpeechPlayer player)
        => player.Calls.Select(call => call.Text).ToArray();

    internal static int AssertNumberedOptions(
        IReadOnlyList<string> calls,
        int introIndex,
        params string[] expectedOptions)
    {
        Assert.True(introIndex >= 0, DescribeCalls(calls));
        var previousIndex = introIndex;
        foreach (var expected in expectedOptions)
        {
            var index = FindIndex(calls, expected, previousIndex + 1);
            Assert.True(index > previousIndex, DescribeCalls(calls));
            previousIndex = index;
        }

        return previousIndex;
    }

    internal static int FindIndex(IReadOnlyList<string> calls, string expected, int startIndex = 0)
    {
        for (var index = Math.Max(0, startIndex); index < calls.Count; index++)
        {
            if (string.Equals(calls[index], expected, StringComparison.Ordinal))
            {
                return index;
            }
        }

        return -1;
    }

    internal static string DescribeCalls(IEnumerable<string> calls)
        => $"Spoken calls: {string.Join(" | ", calls)}";
}
