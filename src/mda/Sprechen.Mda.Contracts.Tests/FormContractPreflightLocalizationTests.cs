using Sprechen.Mda.Contracts.V1.Preflight;
using static Sprechen.Mda.Contracts.Tests.FormContractPreflightTestData;

namespace Sprechen.Mda.Contracts.Tests;

[Collection(FormContractPreflightGraphAndValueCollection.Name)]
public sealed class FormContractPreflightLocalizationTests
{
    /// <summary>
    /// Prüft, dass unvollständige Übersetzungen bei <c>strictLocalization = false</c>
    /// die Warnung <c>W_LOCALIZATION_PARTIAL</c> auslösen.
    /// </summary>
    [Fact]
    public void Validate_WhenPartialLocalizationWithStrictOff_EmitsWarnLocalizationPartial()
    {
        var contract = CreateNameContract();
        contract.SupportedLanguages = ["de", "en"];

        var result = FormContractPreflight.Validate(contract);

        Assert.Contains(result.Warnings, w => w.Code == PreflightCodes.WarnLocalizationPartial);
    }
}
