using Sprechen.Proto;
using Sprechen.Speech.App.GrpcInfrastructure.Services;
using AppSpeechTranscript = Sprechen.Speech.App.Contracts.Services.SpeechTranscript;
using ProtoSpeechTranscript = Sprechen.Proto.SpeechTranscript;

namespace Sprechen.Speech.Runtime.Tests.Services;

[Collection("gRPC mapper tests")]
public sealed class SpeechResponseGrpcMapperTests
{
    [Fact]
    public void SpeechTranscriptGrpcMapper_TrimsTextAndClampsConfidence()
    {
        var transcript = SpeechTranscriptGrpcMapper.FromProto(new ProtoSpeechTranscript
        {
            Text = "  hallo  ",
            Confidence = 120
        });

        Assert.Equal(new AppSpeechTranscript("hallo", 100), transcript);
    }

    [Fact]
    public void SpeechTranscriptGrpcMapper_WhenConfidenceMissing_ReturnsNullConfidence()
    {
        var transcript = SpeechTranscriptGrpcMapper.FromProto(new ProtoSpeechTranscript
        {
            Text = "  text  "
        });

        Assert.Equal("text", transcript.Text);
        Assert.Null(transcript.ConfidencePercent);
    }

    [Fact]
    public void SupportedLanguagesGrpcMapper_TrimsRootAndLanguages()
    {
        var response = new SupportedLanguagesResponse
        {
            DefaultIsoCode = " de "
        };
        response.Languages.Add(new Sprechen.Proto.SupportedLanguage
        {
            IsoCode = " en ",
            DisplayName = " English "
        });

        var result = SupportedLanguagesGrpcMapper.FromProto(response);

        Assert.Equal("de", result.DefaultIsoCode);
        var language = Assert.Single(result.Languages);
        Assert.Equal("en", language.IsoCode);
        Assert.Equal("English", language.DisplayName);
    }
}
