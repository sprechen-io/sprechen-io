using Sprechen.Proto;
using Sprechen.Speech.App.GrpcInfrastructure.Services;

namespace Sprechen.Speech.Runtime.Tests.Services;

[Collection("gRPC mapper tests")]
public sealed class SpeechErrorCodeGrpcMapperTests
{
    public static IEnumerable<object[]> ErrorCodeMappings()
    {
        yield return [SprechenErrorCode.AuthMissingApiKey, SpeechErrorCode.AuthMissingApiKey];
        yield return [SprechenErrorCode.AuthInvalidApiKey, SpeechErrorCode.AuthInvalidApiKey];
        yield return [SprechenErrorCode.TextRequired, SpeechErrorCode.TextRequired];
        yield return [SprechenErrorCode.LanguageCodeRequired, SpeechErrorCode.LanguageCodeRequired];
        yield return [SprechenErrorCode.LanguageCodeInvalid, SpeechErrorCode.LanguageCodeInvalid];
        yield return [SprechenErrorCode.LanguageCodeUnsupported, SpeechErrorCode.LanguageCodeUnsupported];
        yield return [SprechenErrorCode.AudioInputMimeTypeRequired, SpeechErrorCode.AudioInputMimeTypeRequired];
        yield return [SprechenErrorCode.AudioInputMimeTypeUnsupported, SpeechErrorCode.AudioInputMimeTypeUnsupported];
        yield return [SprechenErrorCode.AudioOutputMimeTypeRequired, SpeechErrorCode.AudioOutputMimeTypeRequired];
        yield return [SprechenErrorCode.AudioOutputMimeTypeUnsupported, SpeechErrorCode.AudioOutputMimeTypeUnsupported];
        yield return [SprechenErrorCode.ProviderFailure, SpeechErrorCode.ProviderFailure];
        yield return [SprechenErrorCode.ProviderRateLimited, SpeechErrorCode.ProviderRateLimited];
        yield return [SprechenErrorCode.VoiceConfigurationInvalidRequest, SpeechErrorCode.VoiceConfigurationInvalidRequest];
        yield return [SprechenErrorCode.VoiceConfigurationUnsupportedVersion, SpeechErrorCode.VoiceConfigurationUnsupportedVersion];
        yield return [SprechenErrorCode.VoiceConfigurationInvalidConfiguration, SpeechErrorCode.VoiceConfigurationInvalidConfiguration];
        yield return [SprechenErrorCode.SpeechKeytermsInvalid, SpeechErrorCode.SpeechKeytermsInvalid];
        yield return [SprechenErrorCode.Unspecified, SpeechErrorCode.Unspecified];
    }

    [Theory]
    [MemberData(nameof(ErrorCodeMappings))]
    public void SpeechErrorCodeGrpcMapper_MapsStableErrorCodes(
        SprechenErrorCode proto,
        SpeechErrorCode app)
    {
        Assert.Equal(app, SpeechErrorCodeGrpcMapper.FromProto(proto));
    }

    [Fact]
    public void SpeechErrorCodeGrpcMapper_CoversEveryKnownProtoCode()
    {
        var missing = Enum.GetValues<SprechenErrorCode>()
            .Except(SpeechErrorCodeGrpcMapper.MappedProtoCodes)
            .ToArray();

        Assert.Empty(missing);
    }

    [Fact]
    public void SpeechErrorCodeGrpcMapper_WhenProtoCodeUnknown_ReturnsUnspecified()
    {
        var result = SpeechErrorCodeGrpcMapper.FromProto((SprechenErrorCode)int.MaxValue);

        Assert.Equal(SpeechErrorCode.Unspecified, result);
    }
}
