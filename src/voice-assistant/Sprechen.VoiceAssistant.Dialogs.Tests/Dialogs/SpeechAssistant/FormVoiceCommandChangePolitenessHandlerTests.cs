using System.Linq.Expressions;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Mda.Contracts.V1.FormContracts;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

public sealed class FormVoiceCommandChangePolitenessHandlerTests
{
    private static readonly Expression<Func<string, bool>> PolitenessChoicesPrompt = text =>
        text.Contains("sie", StringComparison.OrdinalIgnoreCase)
        && text.Contains("du", StringComparison.OrdinalIgnoreCase);

    private readonly FormVoiceCommandPreferenceHandlerFixture fixture = new();
    private readonly FormVoiceCommandChangePolitenessHandler handler;

    public FormVoiceCommandChangePolitenessHandlerTests()
    {
        handler = new FormVoiceCommandChangePolitenessHandler(
            fixture.Telemetry.Object,
            new FormVoiceCommandPolitenessResolver(),
            fixture.SpeechService.Object);
    }

    [Fact]
    public async Task HandleAsync_WhenLanguageHasNoPolitenessProfile_SpeaksUnavailablePromptAndReturnsNull()
    {
        fixture.ExpectErrorFeedback(
            "pt", text => text.Contains("addressing mode", StringComparison.Ordinal), NavigationErrorCodes.PolitenessUnavailable);

        var result = await handler.HandleAsync(
            FormVoiceCommandPreferenceContextFixture.CreatePoliteness(argument: "formal", isoCode: "pt"), CancellationToken.None);

        Assert.Null(result);
        fixture.VerifyErrorFeedback();
    }

    [Fact]
    public async Task HandleAsync_WhenArgumentIsMissing_SpeaksPromptAndReturnsNull()
    {
        fixture.ExpectErrorFeedback("de", PolitenessChoicesPrompt, NavigationErrorCodes.PolitenessMissingArgument);

        var result = await handler.HandleAsync(
            FormVoiceCommandPreferenceContextFixture.CreatePoliteness(argument: null), CancellationToken.None);

        Assert.Null(result);
        fixture.VerifyErrorFeedback();
    }

    [Fact]
    public async Task HandleAsync_WhenArgumentIsUnsupported_SpeaksPromptAndReturnsNull()
    {
        fixture.ExpectErrorFeedback("de", PolitenessChoicesPrompt, NavigationErrorCodes.PolitenessNotSupported);

        var result = await handler.HandleAsync(
            FormVoiceCommandPreferenceContextFixture.CreatePoliteness(argument: "klingon"), CancellationToken.None);

        Assert.Null(result);
        fixture.VerifyErrorFeedback();
    }

    [Fact]
    public async Task HandleAsync_WhenPolitenessIsAlreadySelected_SpeaksPromptAndReturnsNull()
    {
        fixture.ExpectErrorFeedback(
            "de", text => text.Contains("sie", StringComparison.OrdinalIgnoreCase), NavigationErrorCodes.PolitenessAlreadySelected);

        var result = await handler.HandleAsync(
            FormVoiceCommandPreferenceContextFixture.CreatePoliteness(argument: "auf sie"), CancellationToken.None);

        Assert.Null(result);
        fixture.VerifyErrorFeedback();
    }

    [Fact]
    public async Task HandleAsync_WhenPolitenessIsConfirmed_ReturnsPolitenessChangeResult()
    {
        fixture.SpeechService.ExpectConfirmation(
            "de", text => text.Contains("du", StringComparison.OrdinalIgnoreCase), answer: true);

        var result = await handler.HandleAsync(
            FormVoiceCommandPreferenceContextFixture.CreatePoliteness(argument: "zu du"), CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal(VoiceCommandNavigationKind.ChangePoliteness, result.Navigation);
        Assert.Equal(PolitenessLevel.Informal, result.NavigationPolitenessLevel);
        Assert.Equal("Max", result.ValuesByVariableId["name"]);
        fixture.SpeechService.VerifyAll();
        fixture.Telemetry.VerifyNoOtherCalls();
    }
}
