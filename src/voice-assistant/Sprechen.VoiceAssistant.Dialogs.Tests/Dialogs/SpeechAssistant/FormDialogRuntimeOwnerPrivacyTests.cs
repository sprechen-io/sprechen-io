using System.Collections.Immutable;
using Sprechen.Mda.Contracts.V1.FormContracts;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormDialogRuntimeContractFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection("Form dialog runtime owner")]
public sealed class FormDialogRuntimeOwnerPrivacyTests
{
    [Fact]
    public async Task BuildSummaryItems_WhenReadbackIsDisabled_ReturnsStoredItemWithoutSpokenValue()
    {
        var contract = CreateRequiredContract();
        contract.Variables[0].SensitiveDataPolicy = new SensitiveDataPolicy
        {
            ReadbackPolicy = SensitiveDataPolicyDefaults.ReadbackNever
        };

        var initialValues = ImmutableDictionary.Create<string, string>()
            .Add("name", "Max");
        IFormDialogRuntimeState interpreter = new FormInterpreterRuntimeOwner(contract, "de", initialValues);

        var items = (await interpreter.BuildSummaryItemsAsync());

        var item = Assert.Single(items);
        Assert.Equal("nameField", item.FieldId);
        Assert.Equal("Name", item.FieldLabel);
        Assert.Null(item.SpokenValue);
        Assert.Equal(FormSpokenValueProjectionStatus.Withheld, item.Status);
    }

    [Fact]
    public async Task IsVoiceInputAllowed_WhenPolicyForbidsVoice_ReturnsFalseAndFallback()
    {
        var contract = CreateRequiredContract();
        contract.Variables[0].SensitiveDataPolicy = new SensitiveDataPolicy
        {
            VoiceInputPolicy = SensitiveDataPolicyDefaults.VoiceInputForbidden,
            SilentInputFallback = SensitiveDataPolicyDefaults.SilentInputFallbackKeyboard
        };

        IFormDialogPrivacyReadbackPolicy interpreter = new FormInterpreterRuntimeOwner(contract, "de", ImmutableDictionary<string, string>.Empty);

        var result = await interpreter.IsVoiceInputAllowedAsync("name");

        Assert.False(result.Allowed);
        Assert.Equal(SensitiveDataPolicyDefaults.SilentInputFallbackKeyboard, result.SilentInputFallback);
    }

    [Fact]
    public async Task RequiresReadbackOptIn_WhenPrivacyClassSensitive_ReturnsTrue()
    {
        var contract = CreateRequiredContract();
        contract.Variables[0].PrivacyClass = PrivacyClass.Sensitive;

        IFormDialogPrivacyReadbackPolicy interpreter = new FormInterpreterRuntimeOwner(contract, "de", ImmutableDictionary<string, string>.Empty);

        Assert.True(await interpreter.RequiresReadbackOptInAsync("name"));
        Assert.False(await interpreter.CanSpeakValueInConfirmationAsync("name", explicitOptIn: false));
        Assert.True(await interpreter.CanSpeakValueInConfirmationAsync("name", explicitOptIn: true));
    }

    [Fact]
    public async Task IsSpellOutAllowedInConfirmation_WhenPrivacyClassSensitive_ReturnsFalse()
    {
        var contract = CreateRequiredContract();
        contract.Variables[0].PrivacyClass = PrivacyClass.Sensitive;

        IFormDialogPrivacyReadbackPolicy interpreter = new FormInterpreterRuntimeOwner(contract, "de", ImmutableDictionary<string, string>.Empty);

        Assert.False(await interpreter.IsSpellOutAllowedInConfirmationAsync("name"));
    }

    [Theory]
    [InlineData("de", "Endet auf CDEF.")]
    [InlineData("en", "Ends with CDEF.")]
    [InlineData("fr", "Se termine par CDEF.")]
    [InlineData("es", "Termina en CDEF.")]
    [InlineData("it", "Termina con CDEF.")]
    public async Task BuildMaskedReadback_WhenPrivacyClassSensitive_ReturnsLocalizedSuffixPrompt(string isoCode, string expected)
    {
        var contract = CreateRequiredContract();
        contract.Variables[0].PrivacyClass = PrivacyClass.Sensitive;

        IFormDialogPrivacyReadbackPolicy interpreter = new FormInterpreterRuntimeOwner(contract, isoCode, ImmutableDictionary<string, string>.Empty);

        var masked = await interpreter.BuildMaskedReadbackAsync("name", "ABCDEF", isoCode);

        Assert.Equal(expected, masked);
    }

    [Theory]
    [InlineData("de", "L\u00e4nge erfasst: 6 Zeichen.")]
    [InlineData("en", "Length captured: 6 characters.")]
    [InlineData("fr", "Longueur enregistr\u00e9e : 6 caract\u00e8res.")]
    [InlineData("es", "Longitud registrada: 6 caracteres.")]
    [InlineData("it", "Lunghezza registrata: 6 caratteri.")]
    public async Task BuildMaskedReadback_WhenPrivacyClassSecret_ReturnsLocalizedLengthPrompt(string isoCode, string expected)
    {
        var contract = CreateRequiredContract();
        contract.Variables[0].PrivacyClass = PrivacyClass.Secret;

        IFormDialogPrivacyReadbackPolicy interpreter = new FormInterpreterRuntimeOwner(contract, isoCode, ImmutableDictionary<string, string>.Empty);

        var masked = await interpreter.BuildMaskedReadbackAsync("name", "ABCDEF", isoCode);

        Assert.Equal(expected, masked);
    }

    [Fact]
    public async Task ShouldOfferSilentInputOption_WhenPrivacyClassSensitive_ReturnsTrue()
    {
        var contract = CreateRequiredContract();
        contract.Variables[0].PrivacyClass = PrivacyClass.Sensitive;

        IFormDialogPrivacyReadbackPolicy interpreter = new FormInterpreterRuntimeOwner(contract, "de", ImmutableDictionary<string, string>.Empty);

        var offer = await interpreter.ShouldOfferSilentInputOptionAsync("name");

        Assert.True(offer.Allowed);
        Assert.Equal(SensitiveDataPolicyDefaults.SilentInputFallbackAny, offer.SilentInputFallback);
    }
}
