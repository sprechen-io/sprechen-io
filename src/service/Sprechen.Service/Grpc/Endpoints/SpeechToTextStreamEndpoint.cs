using Grpc.Core;
using Microsoft.Extensions.Logging;
using Monstertacle.SharpQrs;
using Sprechen.Service.Application.Cqrs.SpeechTranscription;
using SprechenProto = Sprechen.Proto;

namespace Sprechen.Service.Grpc;

/// <summary>
/// Verarbeitet einen Audiostrom zu fortlaufenden Transkriptantworten.
/// </summary>
internal sealed class SpeechToTextStreamEndpoint(
    ICommandDispatcher commandDispatcher,
    SpeechRequestValidator requestValidator,
    SpeechRecognitionDiagnosticsEmitter diagnosticsEmitter,
    SpeechToTextTranscriptStreamWriter transcriptStreamWriter,
    ProviderExceptionToRpcMapper exceptionMapper,
    ILogger<SpeechGrpcService> logger)
{
    private readonly ICommandDispatcher _commandDispatcher = commandDispatcher ?? throw new ArgumentNullException(nameof(commandDispatcher));
    private readonly SpeechRequestValidator _requestValidator = requestValidator ?? throw new ArgumentNullException(nameof(requestValidator));
    private readonly SpeechRecognitionDiagnosticsEmitter _diagnosticsEmitter = diagnosticsEmitter ?? throw new ArgumentNullException(nameof(diagnosticsEmitter));
    private readonly SpeechToTextTranscriptStreamWriter _transcriptStreamWriter = transcriptStreamWriter ?? throw new ArgumentNullException(nameof(transcriptStreamWriter));
    private readonly ProviderExceptionToRpcMapper _exceptionMapper = exceptionMapper ?? throw new ArgumentNullException(nameof(exceptionMapper));
    private readonly ILogger<SpeechGrpcService> _logger = logger ?? throw new ArgumentNullException(nameof(logger));

    public async Task HandleAsync(
        IAsyncStreamReader<SprechenProto.AudioChunk> requestStream,
        IServerStreamWriter<SprechenProto.SpeechTranscript> responseStream,
        ServerCallContext context)
    {
        var clientCorrelationId = SpeechRecognitionEndpointRequest.GetCorrelationId(requestStream, responseStream, context);
        try
        {
            var (ct, audioReader, startTask) = SpeechRecognitionEndpointRequest.BeginReading(requestStream, context);
            var start = await startTask.ConfigureAwait(false);
            var validatedStart = _requestValidator.ValidateRequiredSpeechStart(start);
            var (mimeType, isoLanguageCode) = validatedStart;
            var traceId = ProviderExceptionToRpcMapper.ResolveTraceId();
            var provider = _diagnosticsEmitter.SttProvider;

            _logger.LogDebug(
                "SpeechToTextStream request started (provider={Provider}, languageCode={LanguageCode}, mimeType={MimeType}, clientCorrelationId={ClientCorrelationId}, traceId={TraceId}).",
                provider, isoLanguageCode, mimeType, clientCorrelationId, traceId);

            var conversationEvents = await _commandDispatcher
                .DispatchAsync(
                    new StreamSpeechTranscriptCommand(
                        audioReader.ReadAllChunksAsync(start.BufferedChunks, requestStream, ct),
                        mimeType,
                        isoLanguageCode,
                        start.RecognitionProfile),
                    ct)
                .ConfigureAwait(false);

            var transcriptCount = await _transcriptStreamWriter
                .WriteAsync(conversationEvents, responseStream, validatedStart, provider, clientCorrelationId, traceId, ct)
                .ConfigureAwait(false);

            _logger.LogDebug(
                "SpeechToTextStream request completed (provider={Provider}, languageCode={LanguageCode}, mimeType={MimeType}, transcriptCount={TranscriptCount}, clientCorrelationId={ClientCorrelationId}, traceId={TraceId}).",
                provider, isoLanguageCode, mimeType, transcriptCount, clientCorrelationId, traceId);
        }
        catch (Exception ex) when (SpeechRecognitionEndpointRequest.ShouldMapProviderException(ex))
        {
            throw SpeechRecognitionEndpointRequest.MapProviderException(_exceptionMapper, ex, "SpeechToTextStream", clientCorrelationId);
        }
    }
}
