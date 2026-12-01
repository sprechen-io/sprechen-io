namespace Sprechen.Speech.Runtime.Tests.Services;

internal static class PackageMicrophonePcm
{
    internal static byte[] LoudChunk()
    {
        var bytes = new byte[640];
        for (var index = 0; index < bytes.Length; index += 2)
        {
            bytes[index] = 0xA0;
            bytes[index + 1] = 0x0F;
        }

        return bytes;
    }
}
