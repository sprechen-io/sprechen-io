namespace Sprechen.VoiceAssistant.Behavior.Tests.Dialogs.SpeechAssistant;

internal static class SpeechAssistantConfidenceRecoveryAssertions
{
    internal static void AssertBoundYesLaunch(
        SpeechAssistantConfidenceRecoveryScenario scenario,
        string initialConfirmation,
        string explicitAuthorization,
        string verificationUnavailable,
        string launch)
    {
        Assert.Equal(2, scenario.SpeechInputClient.RecordCallCount);
        Assert.Equal(
            [
                SpeechCaptureMode.Listening,
                SpeechCaptureMode.ShortConfirmation
            ],
            scenario.SpeechInputClient.RecordModes);

        var spoken = scenario.ReadSpokenPrompts();
        var confirmationIndex = FindIndex(spoken, initialConfirmation);
        var launchIndex = FindIndex(spoken, launch, confirmationIndex + 1);

        Assert.True(confirmationIndex >= 0, DescribeCalls(spoken));
        Assert.True(launchIndex > confirmationIndex, DescribeCalls(spoken));
        Assert.DoesNotContain(spoken, text => text == explicitAuthorization);
        Assert.DoesNotContain(spoken, text => text == verificationUnavailable);
        Assert.DoesNotContain(
            spoken[..launchIndex],
            text => text.StartsWith("Starte ", StringComparison.Ordinal));
    }

    internal static void AssertConflictingAuthorizationRecovery(
        string[] spoken,
        string initialConfirmation,
        string explicitAuthorization,
        string notOpenedReselect,
        string launch,
        string otherCandidateName)
    {
        var firstConfirmationIndex = FindIndex(spoken, initialConfirmation);
        var authorizationIndex = FindIndex(spoken, explicitAuthorization, firstConfirmationIndex + 1);
        var reselectIndex = FindIndex(spoken, notOpenedReselect, authorizationIndex + 1);
        var secondConfirmationIndex = FindIndex(spoken, initialConfirmation, reselectIndex + 1);
        var launchIndex = FindIndex(spoken, launch, secondConfirmationIndex + 1);

        Assert.True(firstConfirmationIndex >= 0, DescribeCalls(spoken));
        Assert.True(authorizationIndex > firstConfirmationIndex, DescribeCalls(spoken));
        Assert.True(reselectIndex > authorizationIndex, DescribeCalls(spoken));
        Assert.True(secondConfirmationIndex > reselectIndex, DescribeCalls(spoken));
        Assert.True(launchIndex > secondConfirmationIndex, DescribeCalls(spoken));
        Assert.DoesNotContain(spoken[..secondConfirmationIndex], text => text.StartsWith("Starte ", StringComparison.Ordinal));
        Assert.DoesNotContain(spoken, text => text == $"Starte {otherCandidateName}.");
    }

    internal static void AssertCapturedEmptyConfirmationRecovery(
        SpeechAssistantConfidenceRecoveryScenario scenario,
        string initialConfirmation,
        string confirmationRepeat,
        string explicitAuthorization,
        string launch)
    {
        Assert.Equal(5, scenario.SpeechInputClient.RecordCallCount);
        Assert.Equal(
            [
                SpeechCaptureMode.Listening,
                SpeechCaptureMode.ShortConfirmation,
                SpeechCaptureMode.ShortConfirmation,
                SpeechCaptureMode.ShortConfirmation,
                SpeechCaptureMode.ShortConfirmation
            ],
            scenario.SpeechInputClient.RecordModes);

        var spoken = scenario.ReadSpokenPrompts();
        var confirmationIndex = FindIndex(spoken, initialConfirmation);
        var reminderIndex = FindIndex(spoken, confirmationRepeat, confirmationIndex + 1);
        var launchIndex = FindIndex(spoken, launch, reminderIndex + 1);

        Assert.True(confirmationIndex >= 0, DescribeCalls(spoken));
        Assert.True(reminderIndex > confirmationIndex, DescribeCalls(spoken));
        Assert.True(launchIndex > reminderIndex, DescribeCalls(spoken));
        Assert.Equal(1, spoken.Count(text => text == confirmationRepeat));
        Assert.DoesNotContain(spoken, text => text == explicitAuthorization);
    }

    internal static void AssertVerificationFailureCapture(SpeechAssistantConfidenceRecoveryScenario scenario)
    {
        Assert.Equal(3, scenario.SpeechInputClient.RecordCallCount);
        Assert.Equal(
            [
                SpeechCaptureMode.Listening,
                SpeechCaptureMode.ShortConfirmation,
                SpeechCaptureMode.ShortConfirmation
            ],
            scenario.SpeechInputClient.RecordModes);
    }

    internal static void AssertVerificationFailurePromptOrder(
        IReadOnlyList<string> spoken,
        string initialConfirmation,
        string verificationUnavailable,
        string verificationFailedTerminal)
    {
        var confirmationIndex = FindIndex(spoken, initialConfirmation);
        var verificationIndex = FindIndex(spoken, verificationUnavailable, confirmationIndex + 1);
        var terminalIndex = FindIndex(spoken, verificationFailedTerminal, verificationIndex + 1);

        Assert.True(confirmationIndex >= 0, DescribeCalls(spoken));
        Assert.True(verificationIndex > confirmationIndex, DescribeCalls(spoken));
        Assert.True(terminalIndex > verificationIndex, DescribeCalls(spoken));
    }

    internal static void AssertRepairExhaustedPrompts(
        IReadOnlyList<string> spoken,
        string initialConfirmation,
        string explicitAuthorization,
        string notOpenedReselect,
        string repairExhaustedTerminal)
    {
        AssertReselectionPromptOrder(
            spoken, initialConfirmation, explicitAuthorization, notOpenedReselect, repairExhaustedTerminal, out _);
        Assert.Equal(1, spoken.Count(text => text == notOpenedReselect));
        Assert.Equal(1, spoken.Count(text => text == repairExhaustedTerminal));
        Assert.DoesNotContain(spoken, text => text.StartsWith("Starte ", StringComparison.Ordinal));
    }

    internal static void AssertAuthorizationRecoveryLaunch(
        string[] spoken,
        string initialConfirmation,
        string explicitAuthorization,
        string notOpenedReselect,
        string launch)
    {
        AssertReselectionPromptOrder(
            spoken, initialConfirmation, explicitAuthorization, notOpenedReselect, launch, out var launchIndex);
        Assert.DoesNotContain(
            spoken[..launchIndex],
            text => text.StartsWith("Starte ", StringComparison.Ordinal));
    }

    private static void AssertReselectionPromptOrder(
        IReadOnlyList<string> spoken,
        string initialConfirmation,
        string explicitAuthorization,
        string notOpenedReselect,
        string outcomePrompt,
        out int outcomeIndex)
    {
        var firstConfirmationIndex = FindIndex(spoken, initialConfirmation);
        var firstAuthorizationIndex = FindIndex(spoken, explicitAuthorization, firstConfirmationIndex + 1);
        var reselectIndex = FindIndex(spoken, notOpenedReselect, firstAuthorizationIndex + 1);
        var secondConfirmationIndex = FindIndex(spoken, initialConfirmation, reselectIndex + 1);
        var secondAuthorizationIndex = FindIndex(spoken, explicitAuthorization, secondConfirmationIndex + 1);
        outcomeIndex = FindIndex(spoken, outcomePrompt, secondAuthorizationIndex + 1);

        Assert.True(firstConfirmationIndex >= 0, DescribeCalls(spoken));
        Assert.True(firstAuthorizationIndex > firstConfirmationIndex, DescribeCalls(spoken));
        Assert.True(reselectIndex > firstAuthorizationIndex, DescribeCalls(spoken));
        Assert.True(secondConfirmationIndex > reselectIndex, DescribeCalls(spoken));
        Assert.True(secondAuthorizationIndex > secondConfirmationIndex, DescribeCalls(spoken));
        Assert.True(outcomeIndex > secondAuthorizationIndex, DescribeCalls(spoken));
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
