namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

internal static class FormActionExecutorTestSetup
{
    internal static TestFormState CreateState() => new();

    internal static FormActionExecutor CreateExecutor(TestFormState state)
        => new(state.Visibility, state.FieldAccess, state.Variables, state.Navigation);
}
