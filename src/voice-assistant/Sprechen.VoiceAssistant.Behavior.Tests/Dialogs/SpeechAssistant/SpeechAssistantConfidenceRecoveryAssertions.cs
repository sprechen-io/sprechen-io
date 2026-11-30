namespace Sprechen.VoiceAssistant.Behavior.Tests.Dialogs.SpeechAssistant;

internal static class SpeechAssistantConfidenceRecoveryAssertions
{
    internal static void AssertRepairExhaustedPrompts(
        IReadOnlyList<string> spoken,
        string initialConfirmation,
        string explicitAuthorization,
        string notOpenedReselect,
        string repairExhaustedTerminal)
    {
        var firstConfirmationIndex = FindIndex(spoken, initialConfirmation);
        var firstAuthorizationIndex = FindIndex(spoken, explicitAuthorization, firstConfirmationIndex + 1);
        var reselectIndex = FindIndex(spoken, notOpenedReselect, firstAuthorizationIndex + 1);
        var secondConfirmationIndex = FindIndex(spoken, initialConfirmation, reselectIndex + 1);
        var secondAuthorizationIndex = FindIndex(spoken, explicitAuthorization, secondConfirmationIndex + 1);
        var terminalIndex = FindIndex(spoken, repairExhaustedTerminal, secondAuthorizationIndex + 1);

        Assert.True(firstConfirmationIndex >= 0, DescribeCalls(spoken));
        Assert.True(firstAuthorizationIndex > firstConfirmationIndex, DescribeCalls(spoken));
        Assert.True(reselectIndex > firstAuthorizationIndex, DescribeCalls(spoken));
        Assert.True(secondConfirmationIndex > reselectIndex, DescribeCalls(spoken));
        Assert.True(secondAuthorizationIndex > secondConfirmationIndex, DescribeCalls(spoken));
        Assert.True(terminalIndex > secondAuthorizationIndex, DescribeCalls(spoken));
        Assert.Equal(1, spoken.Count(text => text == notOpenedReselect));
        Assert.Equal(1, spoken.Count(text => text == repairExhaustedTerminal));
        Assert.DoesNotContain(spoken, text => text.StartsWith("Starte ", StringComparison.Ordinal));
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
