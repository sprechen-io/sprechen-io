using Sprechen.Proto;
using Sprechen.Speech.App.GrpcInfrastructure.Services;
using AppRecognitionProfile = Sprechen.Speech.App.Contracts.Services.RecognitionProfile;
using ProtoAudioMimeType = Sprechen.Proto.AudioMimeType;
using ProtoRecognitionProfile = Sprechen.Proto.RecognitionProfile;

namespace Sprechen.Speech.Runtime.Tests.Services;

[Collection("gRPC mapper tests")]
public sealed class GrpcEnumRoundTripTests
{
    public static IEnumerable<object[]> MimeRoundTrips()
    {
        yield return [ProtoAudioMimeType.AudioMp3, SpeechAudioMimeType.Mp3];
        yield return [ProtoAudioMimeType.AudioWav, SpeechAudioMimeType.Wav];
        yield return [ProtoAudioMimeType.AudioOggOpus, SpeechAudioMimeType.OggOpus];
        yield return [ProtoAudioMimeType.AudioFlac, SpeechAudioMimeType.Flac];
        yield return [ProtoAudioMimeType.AudioWebmOpus, SpeechAudioMimeType.WebmOpus];
        yield return [ProtoAudioMimeType.AudioPcm, SpeechAudioMimeType.Pcm];
        yield return [ProtoAudioMimeType.AudioMimeUnspecified, SpeechAudioMimeType.Unspecified];
    }

    [Theory]
    [MemberData(nameof(MimeRoundTrips))]
    public void SpeechAudioMimeTypeGrpcMapper_MapsBothDirections(
        ProtoAudioMimeType proto,
        SpeechAudioMimeType app)
    {
        Assert.Equal(app, SpeechAudioMimeTypeGrpcMapper.FromProto(proto));
        Assert.Equal(proto, SpeechAudioMimeTypeGrpcMapper.ToProto(app));
    }

    [Fact]
    public void RecognitionProfile_AppMirror_RoundTripsAndExhaustivelyMapsProto()
    {
        foreach (var app in Enum.GetValues<AppRecognitionProfile>())
        {
            Assert.Equal(app, RecognitionProfileGrpcMapper.FromProto(RecognitionProfileGrpcMapper.ToProto(app)));
        }

        foreach (var proto in Enum.GetValues<ProtoRecognitionProfile>())
        {
            Assert.Contains(RecognitionProfileGrpcMapper.FromProto(proto), Enum.GetValues<AppRecognitionProfile>());
        }

        Assert.Equal(AppRecognitionProfile.Conversational, RecognitionProfileGrpcMapper.FromProto(ProtoRecognitionProfile.Unspecified));
        Assert.Equal(AppRecognitionProfile.Conversational, RecognitionProfileGrpcMapper.FromProto((ProtoRecognitionProfile)999));

        foreach (var app in Enum.GetValues<AppRecognitionProfile>())
        {
            Assert.NotEqual(ProtoRecognitionProfile.Unspecified, RecognitionProfileGrpcMapper.ToProto(app));
        }

        // Ein nur auf einer Seite ergänzter Enumwert soll auffallen; Unspecified gibt es nur im Protobuf-Vertrag.
        Assert.Equal(Enum.GetValues<ProtoRecognitionProfile>().Length - 1, Enum.GetValues<AppRecognitionProfile>().Length);
    }
}
