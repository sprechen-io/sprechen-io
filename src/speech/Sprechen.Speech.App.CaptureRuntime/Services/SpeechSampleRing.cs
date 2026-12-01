using System.Buffers;

namespace Sprechen.Speech.App.CaptureRuntime.Services;

/// <summary>
/// Hält den laufenden PCM-Strom für unabhängig positionierte Leser.
/// Die Sitzungspumpe schreibt Audio-Chunks. Leser adressieren Samples
/// über <see cref="SampleCursor"/>.
/// </summary>
/// <remarks>
/// Die Sitzungspumpe schreibt vor der Weiterleitung an Aufnahmeverbraucher.
/// Diese schreiben die empfangenen Chunks nicht erneut in den Ring. Leser öffnen
/// ihre Cursor über <see cref="OpenCursor"/> und kopieren Daten über <see cref="Read"/>.
/// </remarks>
public abstract class SpeechSampleRing
{
    /// <summary>
    /// Hängt die gelieferten PCM-Samples an den Ring. Als Schreiber ist die Sitzungspumpe vorgesehen.
    /// Der Vertrag verlangt keine Unterstützung mehrerer gleichzeitiger Schreiber.
    /// </summary>
    public abstract void WriteSamples(ReadOnlySpan<byte> samples);

    /// <summary>
    /// Öffnet einen Cursor gemäß <paramref name="origin"/>.
    /// Der zurückgegebene Cursor ist ein Wert im Besitz des Aufrufers.
    /// </summary>
    public abstract SampleCursor OpenCursor(SampleCursorOrigin origin);

    /// <summary>
    /// Kopiert verfügbare Samples ab <paramref name="cursor"/> nach
    /// <paramref name="destination"/> und liefert die Zahl kopierter Bytes, gegebenenfalls 0.
    /// Wirft <see cref="RingCursorStaleException"/>, wenn der Cursor vor dem ältesten
    /// gespeicherten Sample liegt, und <see cref="ArgumentException"/> bei leerem Zielpuffer.
    /// </summary>
    public abstract int Read(SampleCursor cursor, Span<byte> destination);

    /// <summary>
    /// Copies at most <paramref name="maxBytes"/> into a new array owned by the caller and advances
    /// <paramref name="cursor"/> by the number of bytes copied. Returns null without advancing when no bytes are available.
    /// </summary>
    /// <remarks>
    /// The default implementation uses <see cref="Read"/>. Overrides can provide a direct bounded copy.
    /// </remarks>
    public virtual byte[]? ReadRightSized(ref SampleCursor cursor, int maxBytes)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxBytes);
        var scratch = ArrayPool<byte>.Shared.Rent(maxBytes);
        try
        {
            var destination = scratch.AsSpan(0, maxBytes);
            destination.Clear();
            var bytesRead = Read(cursor, destination);
            if ((uint)bytesRead > (uint)destination.Length)
            {
                throw new InvalidOperationException("Ring read returned a byte count outside the destination buffer.");
            }

            if (bytesRead == 0)
            {
                return null;
            }

            var nextCursor = new SampleCursor(checked(cursor.SampleIndex + bytesRead));
            var copied = destination[..bytesRead].ToArray();
            cursor = nextCursor;
            return copied;
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(scratch, clearArray: true);
        }
    }
}
