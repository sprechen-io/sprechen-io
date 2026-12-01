using Sprechen.Speech.App.Contracts.Services;
using Sprechen.Speech.State;

namespace Sprechen.VoiceAssistant.Orchestration.Dialogs.SpeechAssistant;

internal sealed class VoiceCommandPreferenceChange(
    SpeechAssistantTraceScope scope,
    SpeechErrorCode failureCode,
    string failureMessage,
    Func<SpeechAssistantEvent> createFailureEvent)
{
    internal async ValueTask ExecuteAsync(
        SpeechAssistantContext context,
        IEventDispatcher<SpeechAssistantEvent> dispatcher,
        CancellationToken cancellationToken,
        string? correlationId,
        string applyingMessage,
        Func<IUserLanguageSettingsWorkflow, CancellationToken,
            ValueTask<(string TraceMessage, Func<SpeechAssistantEvent> CreateEvent)>> persistAsync)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(dispatcher);

        var resolvedCorrelationId = string.IsNullOrWhiteSpace(correlationId)
            ? Guid.NewGuid().ToString("N")
            : correlationId.Trim();
        await context.InteractionDependencies.SpeechAssistantTrace
            .WriteIfConfiguredAsync(
                resolvedCorrelationId,
                scope,
                SpeechAssistantTraceLevel.Information,
                applyingMessage,
                cancellationToken)
            .ConfigureAwait(false);

        try
        {
            var (traceMessage, createEvent) = await persistAsync(
                    context.SetupDependencies.UserLanguageSettingsWorkflow, cancellationToken)
                .ConfigureAwait(false);

            await context.InteractionDependencies.SpeechAssistantTrace
                .WriteIfConfiguredAsync(
                    resolvedCorrelationId,
                    scope,
                    SpeechAssistantTraceLevel.Information,
                    traceMessage,
                    cancellationToken)
                .ConfigureAwait(false);
            await dispatcher.DispatchAsync(createEvent(), DispatchMode.Enqueue, cancellationToken)
                .ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            await SpeechAssistantEffectFailure.ReportAsync(
                    context.InteractionDependencies,
                    resolvedCorrelationId,
                    scope,
                    failureCode,
                    failureMessage,
                    ex)
                .ConfigureAwait(false);

            await dispatcher.DispatchAsync(createFailureEvent(), DispatchMode.Enqueue, cancellationToken)
                .ConfigureAwait(false);
        }
    }
}
