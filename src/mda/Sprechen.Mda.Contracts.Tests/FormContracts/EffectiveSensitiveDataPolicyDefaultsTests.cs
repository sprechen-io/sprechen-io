using Sprechen.Mda.Contracts.V1.FormContracts;
using Xunit;

namespace Sprechen.Mda.Contracts.Tests.FormContracts;

[CollectionDefinition(Name)]
public sealed class EffectiveSensitiveDataPolicyResolverCollection
{
    public const string Name = "Effective sensitive data policy resolution";
}

[Collection(EffectiveSensitiveDataPolicyResolverCollection.Name)]
public sealed class EffectiveSensitiveDataPolicyDefaultsTests
{
    private readonly EffectiveSensitiveDataPolicyResolver _resolver = new();

    [Fact]
    public void TryResolve_WhenPrivacyAbsent_UsesPublicDefaults()
    {
        var ok = _resolver.TryResolve(null, null, out var policy, out var failure);

        Assert.True(ok);
        Assert.Equal(EffectiveSensitiveDataPolicyFailure.None, failure);
        Assert.NotNull(policy);
        Assert.Equal(PrivacyClasses.Public, policy.PrivacyClass);
        Assert.Equal(SensitiveDataPolicyDefaults.VoiceInputRecommended, policy.VoiceInputPolicy);
        Assert.Equal(SensitiveDataPolicyDefaults.ReadbackAlways, policy.ReadbackPolicy);
        Assert.True(policy.AllowsVoiceInput);
        Assert.True(policy.AllowsReadback);
        Assert.True(policy.AllowsSpelledReadback);
        Assert.False(policy.OffersSilentInput);
    }

    [Fact]
    public void TryResolve_WhenSensitiveAbsentPolicy_UsesModeledDefaults()
    {
        var ok = _resolver.TryResolve(PrivacyClass.Sensitive, null, out var policy, out var failure);

        Assert.True(ok);
        Assert.Equal(EffectiveSensitiveDataPolicyFailure.None, failure);
        Assert.NotNull(policy);
        Assert.Equal(PrivacyClasses.Sensitive, policy.PrivacyClass);
        Assert.Equal(SensitiveDataPolicyDefaults.VoiceInputOptional, policy.VoiceInputPolicy);
        Assert.Equal(SensitiveDataPolicyDefaults.ReadbackOptInRequired, policy.ReadbackPolicy);
        Assert.True(policy.AllowsVoiceInput);
        Assert.True(policy.RequiresReadbackOptIn);
        Assert.True(policy.AllowsReadback);
        Assert.True(policy.OffersSilentInput);
        Assert.False(policy.AllowsSpelledReadback);
    }

    [Fact]
    public void TryResolve_WhenSecretAbsentPolicy_UsesModeledDefaults()
    {
        var ok = _resolver.TryResolve(PrivacyClass.Secret, null, out var policy, out var failure);

        Assert.True(ok);
        Assert.Equal(EffectiveSensitiveDataPolicyFailure.None, failure);
        Assert.NotNull(policy);
        Assert.Equal(PrivacyClasses.Secret, policy.PrivacyClass);
        Assert.Equal(SensitiveDataPolicyDefaults.VoiceInputForbidden, policy.VoiceInputPolicy);
        Assert.Equal(SensitiveDataPolicyDefaults.ReadbackNever, policy.ReadbackPolicy);
        Assert.False(policy.AllowsVoiceInput);
        Assert.False(policy.AllowsReadback);
        Assert.True(policy.OffersSilentInput);
        Assert.False(policy.AllowsSpelledReadback);
    }
}
