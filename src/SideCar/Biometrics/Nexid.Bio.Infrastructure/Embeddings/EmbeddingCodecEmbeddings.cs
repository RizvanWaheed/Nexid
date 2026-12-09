using System.Buffers.Binary;
using System.Runtime.InteropServices;

namespace Nexid.Bio.Embeddings;

/// <summary>Binary format for float embeddings: "EMB1" | int32 length (LE) | float32[] (LE).</summary>
public static class EmbeddingCodecEmbeddings
{
    private const int HeaderSize = 8;
    private static ReadOnlySpan<byte> Magic => "EMB1"u8;

    public static byte[] Encode(ReadOnlySpan<float> vector)
    {
        if (vector.IsEmpty)
        {
            throw new ArgumentException("Embedding is empty.", nameof(vector));
        }

        if (!BitConverter.IsLittleEndian)
        {
            throw new PlatformNotSupportedException("Big-endian platforms are not supported.");
        }

        var bytes = new byte[HeaderSize + (vector.Length * sizeof(float))];
        Magic.CopyTo(bytes);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(4), vector.Length);
        MemoryMarshal.AsBytes(vector).CopyTo(bytes.AsSpan(HeaderSize));
        return bytes;
    }

    public static float[] Decode(ReadOnlySpan<byte> bytes)
    {
        if (bytes.Length < HeaderSize || !bytes[..4].SequenceEqual(Magic))
        {
            throw new InvalidDataException("Not an embedding template.");
        }

        var length = BinaryPrimitives.ReadInt32LittleEndian(bytes[4..]);
        if (length <= 0 || bytes.Length != HeaderSize + (length * sizeof(float)))
        {
            throw new InvalidDataException("Embedding template length is inconsistent.");
        }

        var vector = new float[length];
        MemoryMarshal.Cast<byte, float>(bytes[HeaderSize..]).CopyTo(vector);
        return vector;
    }
}
