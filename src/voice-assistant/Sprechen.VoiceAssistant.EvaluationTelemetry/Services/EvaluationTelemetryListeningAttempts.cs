using System.Collections.Concurrent;

namespace Sprechen.VoiceAssistant.EvaluationTelemetry;

/// <summary>
/// Zählt Aufnahmeversuche je Sitzung und stellt den zuletzt begonnenen Versuch einmalig bereit.
/// </summary>
internal sealed class EvaluationTelemetryListeningAttempts
{
    private readonly ConcurrentDictionary<string, int> _listeningAttemptNumbersBySession = new(StringComparer.Ordinal);
    private readonly ConcurrentDictionary<string, int> _currentListeningAttemptBySession = new(StringComparer.Ordinal);

    public int RecordListeningStarted(string sessionId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sessionId);

        var attemptNumber = _listeningAttemptNumbersBySession.AddOrUpdate(
            sessionId,
            1,
            static (_, current) => current == int.MaxValue ? int.MaxValue : current + 1);
        _currentListeningAttemptBySession[sessionId] = attemptNumber;
        return attemptNumber;
    }

    public bool TryConsumeListeningAttempt(
        string sessionId,
        out int attemptNumber)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sessionId);

        if (!_currentListeningAttemptBySession.TryRemove(sessionId, out attemptNumber))
        {
            attemptNumber = 0;
            return false;
        }

        return true;
    }

    public void ResetListeningAttempts(string sessionId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sessionId);

        _listeningAttemptNumbersBySession.TryRemove(sessionId, out _);
        _currentListeningAttemptBySession.TryRemove(sessionId, out _);
    }
}
