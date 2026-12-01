using Sprechen.Proto;
using Sprechen.Speech.App.GrpcInfrastructure.Services;

namespace Sprechen.Speech.Runtime.Tests.Services;

[Collection("gRPC mapper tests")]
public sealed class SpeechConversationEventGrpcMapperTests
{
    [Fact]
    public void SpeechConversationEventGrpcMapper_MapsEveryPayloadCase()
    {
        Assert.IsType<SpeechConversationTranscriptUpdateEvent>(SpeechConversationEventGrpcMapper.FromProto(new SpeechConversationEventMessage
        {
            TranscriptUpdate = new SpeechConversationTranscriptUpdate
            {
                Text = "partial",
                Confidence = 80,
                TurnIndex = 1
            }
        }));
        Assert.IsType<SpeechConversationTranscriptFinalizedEvent>(SpeechConversationEventGrpcMapper.FromProto(new SpeechConversationEventMessage
        {
            TranscriptFinalized = new SpeechConversationTranscriptFinalized
            {
                Text = "final",
                Confidence = 90,
                TurnIndex = 2
            }
        }));
        Assert.IsType<SpeechConversationTurnStartedEvent>(SpeechConversationEventGrpcMapper.FromProto(new SpeechConversationEventMessage
        {
            TurnStarted = new SpeechConversationTurnStarted { TurnIndex = 3 }
        }));
        Assert.IsType<SpeechConversationEndOfTurnEvent>(SpeechConversationEventGrpcMapper.FromProto(new SpeechConversationEventMessage
        {
            EndOfTurn = new SpeechConversationEndOfTurn { TurnIndex = 4, Transcript = "done" }
        }));
        Assert.IsType<SpeechConversationEagerEndOfTurnEvent>(SpeechConversationEventGrpcMapper.FromProto(new SpeechConversationEventMessage
        {
            EagerEndOfTurn = new SpeechConversationEagerEndOfTurn { TurnIndex = 5, Transcript = "eager" }
        }));
        Assert.IsType<SpeechConversationTurnResumedEvent>(SpeechConversationEventGrpcMapper.FromProto(new SpeechConversationEventMessage
        {
            TurnResumed = new SpeechConversationTurnResumed { TurnIndex = 6 }
        }));

        var languageDetected = Assert.IsType<SpeechConversationLanguageDetectedEvent>(SpeechConversationEventGrpcMapper.FromProto(new SpeechConversationEventMessage
        {
            LanguageDetected = new SpeechConversationLanguageDetected
            {
                TurnIndex = 7,
                LanguageCodes = { "de", "en" },
                HintedLanguageCodes = { "de", "en", "es" }
            }
        }));
        Assert.Equal(["de", "en"], languageDetected.Languages);
        Assert.Equal(["de", "en", "es"], languageDetected.HintedLanguages);

        var languageDetectedWithoutHints = Assert.IsType<SpeechConversationLanguageDetectedEvent>(SpeechConversationEventGrpcMapper.FromProto(new SpeechConversationEventMessage
        {
            LanguageDetected = new SpeechConversationLanguageDetected { TurnIndex = 9, LanguageCodes = { "de" } }
        }));
        Assert.Equal(["de"], languageDetectedWithoutHints.Languages);
        Assert.Empty(languageDetectedWithoutHints.HintedLanguages);

        var languageLocked = Assert.IsType<SpeechConversationLanguageLockedEvent>(SpeechConversationEventGrpcMapper.FromProto(new SpeechConversationEventMessage
        {
            LanguageLocked = new SpeechConversationLanguageLocked { TurnIndex = 8, LanguageCode = "de" }
        }));
        Assert.Equal("de", languageLocked.LanguageCode);

        Assert.IsType<SpeechConversationCompletedEvent>(SpeechConversationEventGrpcMapper.FromProto(new SpeechConversationEventMessage
        {
            ConversationCompleted = new SpeechConversationCompleted()
        }));
        Assert.IsType<SpeechConversationCancelledEvent>(SpeechConversationEventGrpcMapper.FromProto(new SpeechConversationEventMessage
        {
            ConversationCancelled = new SpeechConversationCancelled()
        }));

        var failed = Assert.IsType<SpeechConversationFailedEvent>(SpeechConversationEventGrpcMapper.FromProto(new SpeechConversationEventMessage
        {
            ConversationFailed = new SpeechConversationFailed
            {
                ErrorCode = "provider.failure",
                Detail = "boom"
            }
        }));
        Assert.Equal("provider.failure", failed.ErrorCode);
        Assert.Equal("boom", failed.Detail);
    }

    [Fact]
    public void SpeechConversationEventGrpcMapper_CoversEveryKnownPayloadCase()
    {
        var missing = Enum.GetValues<SpeechConversationEventMessage.PayloadOneofCase>()
            .Where(static payloadCase => payloadCase != SpeechConversationEventMessage.PayloadOneofCase.None)
            .Except(SpeechConversationEventGrpcMapper.MappedPayloadCases)
            .ToArray();

        Assert.Empty(missing);
    }

    [Fact]
    public void SpeechConversationEventGrpcMapper_WhenPayloadMissing_Throws()
    {
        Assert.Throws<InvalidOperationException>(() => SpeechConversationEventGrpcMapper.FromProto(new SpeechConversationEventMessage()));
    }
}
