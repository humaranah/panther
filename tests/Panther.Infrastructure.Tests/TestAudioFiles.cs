namespace Panther.Infrastructure.Tests;

/// <summary>Writes minimal but valid audio files for the tag readers.</summary>
internal static class TestAudioFiles
{
    /// <summary>0.05 s of silence: 8 kHz, 16-bit, mono.</summary>
    public static void WriteWav(string path)
    {
        const int sampleRate = 8000, dataSize = 800;
        using var w = new BinaryWriter(File.Create(path));
        w.Write("RIFF"u8.ToArray());
        w.Write(36 + dataSize);
        w.Write("WAVEfmt "u8.ToArray());
        w.Write(16);
        w.Write((short)1);
        w.Write((short)1);
        w.Write(sampleRate);
        w.Write(sampleRate * 2);
        w.Write((short)2);
        w.Write((short)16);
        w.Write("data"u8.ToArray());
        w.Write(dataSize);
        w.Write(new byte[dataSize]);
    }

    /// <summary>Only the STREAMINFO block: one second of 96 kHz, 24-bit, stereo.</summary>
    public static void WriteFlac(string path)
    {
        const ulong sampleRate = 96000, channels = 2, bitsPerSample = 24, totalSamples = 96000;
        var packed = sampleRate << 44 | (channels - 1) << 41 | (bitsPerSample - 1) << 36 | totalSamples;

        var streamInfo = new byte[34];
        streamInfo[0] = streamInfo[2] = 0x10; // 4096-sample blocks
        System.Buffers.Binary.BinaryPrimitives.WriteUInt64BigEndian(streamInfo.AsSpan(10), packed);

        File.WriteAllBytes(path, [.. "fLaC"u8, 0x80, 0, 0, 34, .. streamInfo, .. new byte[64]]);
    }

    /// <summary>Silent MPEG-1 Layer III frames: 128 kbit/s, 44.1 kHz, joint stereo.</summary>
    public static void WriteMp3(string path)
    {
        var frame = new byte[417];
        new byte[] { 0xFF, 0xFB, 0x90, 0x64 }.CopyTo(frame, 0);
        File.WriteAllBytes(path, [.. Enumerable.Repeat(frame, 20).SelectMany(bytes => bytes)]);
    }
}
