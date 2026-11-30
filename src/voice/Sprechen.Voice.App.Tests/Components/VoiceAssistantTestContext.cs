using Bunit;
using Moq;
using Sprechen.Voice.App.Tests.TestDoubles;

namespace Sprechen.Voice.App.Tests.Components;

public abstract class VoiceAssistantTestContext : TestContext
{
    private protected readonly RecordingDiagnosticOperatingMode _diagnosticOperatingMode = new();

    protected VoiceAssistantTestContext()
    {
        // Die eingebettete SpeechCapture-Komponente bezieht ihre Texte aus der Sitzungssprache.
        // Hier werden die englischen Texte erwartet.
        Services.AddSingleton(Mock.Of<IUserLanguageState>(state => state.SelectedIsoCode == "en"));

        // SpeechCapture benötigt die Weckwörter für die Bereitschaftsmeldung.
        Services.AddSingleton<IWakeWordProvider>(new FixedWakeWordProvider());
        Services.AddSingleton<IDiagnosticOperatingMode>(_diagnosticOperatingMode);
    }
}
