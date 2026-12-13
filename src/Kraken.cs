using System.Buffers.Binary;
using System.Runtime.InteropServices;
using System.Security.Cryptography;

// Use the game's own Oodle codec for DCX/KRAK, loaded only from the verified install.
internal sealed class Kraken : IDisposable
{
    private const int HeaderSize = 76;
    private const int Compressor = 8;
    private const string CodecDigest = "CBEFECB251694B74B0FC5CEA90C51F54BE9F83CE57188E5825BDDAEC618042F5";
    private delegate long BufferSize(int codec, long size);
    private delegate long Compress(int codec, byte[] input, long size, [Out] byte[] output, int level,
        nint options, nint dictionary, nint lrm, nint scratch, long scratchSize);
    private delegate long Decompress(byte[] input, long size, [Out] byte[] output, long length,
        int safe, int crc, int verbosity, nint buffer, long bufferSize, nint callback, nint context,
        nint memory, long memorySize, int threadPhase);

    private readonly nint library;
    private readonly BufferSize bound;
    private readonly Compress compress;
    private readonly Decompress decompress;

    public Kraken(string game)
    {
        string path = Path.Combine(game, "oo2core_8_win64.dll");
        using var file = File.OpenRead(path);
        if (Convert.ToHexString(SHA256.HashData(file)) != CodecDigest)
            throw new InvalidDataException("Expected the original AC6 1.09.1 oo2core_8_win64.dll.");
        library = NativeLibrary.Load(path);
        T Load<T>(string name) where T : Delegate =>
            Marshal.GetDelegateForFunctionPointer<T>(NativeLibrary.GetExport(library, "OodleLZ_" + name));
        bound = Load<BufferSize>("GetCompressedBufferSizeNeeded");
        compress = Load<Compress>("Compress");
        decompress = Load<Decompress>("Decompress");
    }

    public byte[] Decode(byte[] dcx)
    {
        int length = BinaryPrimitives.ReadInt32BigEndian(dcx.AsSpan(28));
        int size = BinaryPrimitives.ReadInt32BigEndian(dcx.AsSpan(32));
        if (!dcx.AsSpan(40, 4).SequenceEqual("KRAK"u8) || length is <= 0 or > 1_000_000 ||
            size <= 0 || size > dcx.Length - HeaderSize)
            throw new InvalidDataException("Expected a KRAK draw parameter.");
        var result = new byte[length];
        if (decompress(dcx[HeaderSize..], size, result, length, 1, 0, 0, 0, 0, 0, 0, 0, 0, 3) != length)
            throw new InvalidDataException("Kraken decompression failed.");
        return result;
    }

    public byte[] Encode(byte[] original, byte[] raw)
    {
        var packed = new byte[bound(Compressor, raw.Length)];
        int size = checked((int)compress(Compressor, raw, raw.Length, packed, 6, 0, 0, 0, 0, 0));
        if (size <= 0 || size > packed.Length) throw new InvalidDataException("Kraken compression failed.");
        var dcx = new byte[(HeaderSize + size + 15) & ~15];
        original.AsSpan(0, HeaderSize).CopyTo(dcx);
        dcx[48] = 6;
        BinaryPrimitives.WriteInt32BigEndian(dcx.AsSpan(32), size);
        packed.AsSpan(0, size).CopyTo(dcx.AsSpan(HeaderSize));
        return dcx;
    }

    public void Dispose() => NativeLibrary.Free(library);
}
