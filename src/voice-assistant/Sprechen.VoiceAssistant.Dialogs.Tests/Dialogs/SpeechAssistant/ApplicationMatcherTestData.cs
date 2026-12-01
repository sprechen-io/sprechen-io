namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

internal static class ApplicationMatcherTestData
{
    internal static List<ApplicationInfo> CreateTestApplications()
    {
        return
        [
            new("short-form", "Short Form", "A simple test form", ["demo", "test"]),
            new("address-form", "Address Form", "Collect address information", ["production"]),
            new("contact-form", "Contact Form", "Contact details form", ["production"])
        ];
    }
}
