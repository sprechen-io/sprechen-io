using Grpc.Core;
using Microsoft.Extensions.Logging;
using Monstertacle.SharpQrs;
using Sprechen.Service.Application.Cqrs.SpeechTranscription;
using SprechenProto = Sprechen.Proto;

namespace Sprechen.Service.Grpc;

/// <summary>
/// Verarbeitet einen PCM-Audiostrom zu einer einzelnen Transkriptantwort.
/// </summary>
internal sealed class SpeechToTextEndpoint(
    ICommandDispatcher commandDispatcher,
    SpeechRequestValidator requestValidator,
    SpeechRecognitionDiagnosticsEmitter diagnosticsEmitter,
    ProviderExceptionToRpcMapper exceptionMapper,
    ILogger<SpeechGrpcService> logger)
{
    private readonly ICommandDispatcher _commandDispatcher = commandDispatcher ?? throw new ArgumentNullException(nameof(commandDispatcher));
    private readonly SpeechRequestValidator _requestValidator = requestValidator ?? throw new ArgumentNullException(nameof(requestValidator));
    private readonly SpeechRecognitionDiagnosticsEmitter _diagnosticsEmitter = diagnosticsEmitter ?? throw new ArgumentNullException(nameof(diagnosticsEmitter));
    private readonly ProviderExceptionToRpcMapper _exceptionMapper = exceptionMapper ?? throw new ArgumentNullException(nameof(exceptionMapper));
    private readonly ILogger<SpeechGrpcService> _logger = logger ?? throw new ArgumentNullException(nameof(logger));

    public async Task<SprechenProto.SpeechTranscript> HandleAsync(
        IAsyncStreamReader<SprechenProto.AudioChunk> requestStream,
        ServerCallContext context)
    {
        var clientCorrelationId = SpeechRecognitionEndpointRequest.GetCorrelationId(requestStream, context);
        try
        {
            var (ct, audioReader, startTask) = SpeechRecognitionEndpointRequest.BeginReading(requestStream, context);
            var start = await startTask.ConfigureAwait(false);
            SpeechRequestValidator.ValidateUnarySpeechToTextStartRequiresPcm(start);
            var (mimeType, isoLanguageCode) = _requestValidator.ValidateRequiredSpeechStart(start);
            var traceId = ProviderExceptionToRpcMapper.ResolveTraceId();
            var provider = _diagnosticsEmitter.SttProvider;

            _logger.LogDebug(
                "SpeechToText request started (provider={Provider}, languageCode={LanguageCode}, mimeType={MimeType}, clientCorrelationId={ClientCorrelationId}, traceId={TraceId}).",
                provider, isoLanguageCode, mimeType, clientCorrelationId, traceId);

            var result = await _commandDispatcher
                .DispatchAsync(
                    new TranscribeSpeechCommand(
                        audioReader.ReadAllChunksAsync(start.BufferedChunks, requestStream, ct),
                        mimeType,
                        isoLanguageCode,
                        start.RecognitionProfile,
                        start.Keyterms,
                        clientCorrelationId,
                        start.DiagnosticSession),
                    ct)
                .ConfigureAwait(false);

            if (result.IsEmpty)
            {
                _diagnosticsEmitter.RecordEmptyTranscript("SpeechToText", isoLanguageCode, mimeType);
                return GrpcSpeechTranscriptMapper.Map(result.Transcript);
            }

            _logger.LogDebug(
                "SpeechToText request completed (provider={Provider}, languageCode={LanguageCode}, mimeType={MimeType}, transcriptLength={TranscriptLength}, confidencePercent={ConfidencePercent}, clientCorrelationId={ClientCorrelationId}, traceId={TraceId}).",
                provider, isoLanguageCode, mimeType, result.Transcript.Text.Length, result.Transcript.ConfidencePercent, clientCorrelationId, traceId);
            return GrpcSpeechTranscriptMapper.Map(result.Transcript);
        }
        catch (Exception ex) when (SpeechRecognitionEndpointRequest.ShouldMapProviderException(ex))
        {
            throw SpeechRecognitionEndpointRequest.MapProviderException(_exceptionMapper, ex, "SpeechToText", clientCorrelationId);
        }
    }
}
