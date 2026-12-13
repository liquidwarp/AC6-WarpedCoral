using System.Buffers.Binary;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using static System.BitConverter;

// AC6 regulation.bin: IV + AES-CBC(DCX/DFLT(BND4)). Only row payloads are edited.
// Keep the original directory, row IDs, embedded paths, flags and unknown bytes.
internal static class Regulation
{
    private static readonly byte[] Key = Convert.FromHexString(
        "10CEED477B7CD9D7E6938E114713E787D53913B10D318EC135E4BE50504E0E10");
    private const int HeaderSize = 76;
    public const string Version = "10910042";
    private const string VanillaDigest = "8D83BD5ECA602DBC7ABF49CF4766D24C85C04832469C4DA35FB7A7CE7CA1B670";

    public static string Find(string input)
    {
        var path = Path.GetFullPath(input);
        if (File.Exists(path)) return path;
        foreach (var relative in new[] { "regulation.bin", "Game/regulation.bin" })
        {
            var candidate = Path.Combine(path, relative);
            if (File.Exists(candidate)) return candidate;
        }
        throw new FileNotFoundException($"No regulation.bin in {path} or its Game directory.");
    }

    public static (byte[] Header, byte[] Binder) Read(string path, bool requireVanilla)
    {
        var file = File.ReadAllBytes(path);
        if (file.Length < 96 || file.Length % 16 != 0)
            throw new InvalidDataException("Invalid encrypted regulation length.");
        using var aes = Aes.Create();
        aes.Key = Key;
        // Stock uses zero padding, some editors use PKCS7. Use the DCX payload size.
        var dcx = aes.DecryptCbc(file.AsSpan(16), file.AsSpan(0, 16), PaddingMode.None);
        int Size(int offset) => BinaryPrimitives.ReadInt32BigEndian(dcx.AsSpan(offset));
        if (!dcx.AsSpan(0, 4).SequenceEqual("DCX\0"u8) || Size(20) != HeaderSize ||
            !dcx.AsSpan(40, 4).SequenceEqual("DFLT"u8))
            throw new InvalidDataException("Expected a DFLT regulation from AC6 for PC.");

        int length = Size(28), compressed = Size(32);
        if (length is < 64 or > 100_000_000 || compressed <= 0 || compressed > dcx.Length - HeaderSize)
            throw new InvalidDataException("Invalid DCX size.");
        var binder = new byte[length];
        using var source = new MemoryStream(dcx, HeaderSize, compressed);
        using var zlib = new ZLibStream(source, CompressionMode.Decompress);
        zlib.ReadExactly(binder);
        if (zlib.ReadByte() != -1 || !binder.AsSpan(0, 4).SequenceEqual("BND4"u8))
            throw new InvalidDataException("Invalid BND4.");

        var version = Encoding.ASCII.GetString(binder, 24, 8);
        if (version != Version)
            throw new InvalidDataException($"Found regulation {version}. Expected vanilla 1.09.1 ({Version}).");
        if (requireVanilla && Convert.ToHexString(SHA256.HashData(binder)) != VanillaDigest)
            throw new InvalidDataException("The decoded file differs from vanilla AC6 1.09.1. Use a clean game file.");
        return (dcx[..HeaderSize], binder);
    }

    public static void Publish(string path, byte[] header, byte[] binder)
    {
        using var buffer = new MemoryStream();
        buffer.Write(header);
        using (var zlib = new ZLibStream(buffer, CompressionLevel.SmallestSize, leaveOpen: true))
            zlib.Write(binder);
        var dcx = buffer.ToArray();
        BinaryPrimitives.WriteInt32BigEndian(dcx.AsSpan(28), binder.Length);
        BinaryPrimitives.WriteInt32BigEndian(dcx.AsSpan(32), dcx.Length - HeaderSize);

        using var aes = Aes.Create();
        aes.Key = Key;
        aes.GenerateIV();
        var temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            using (var output = new FileStream(temp, FileMode.CreateNew, FileAccess.Write))
            {
                output.Write(aes.IV);
                output.Write(aes.EncryptCbc(dcx, aes.IV, PaddingMode.PKCS7));
            }
            var saved = Read(temp, requireVanilla: false);
            if (!binder.AsSpan().SequenceEqual(saved.Binder))
                throw new InvalidDataException("Reopened regulation differs from the patched data.");
            File.Move(temp, path, overwrite: true);
        }
        finally { File.Delete(temp); }
    }

    public record Table(int Version, int Count, int Width, Dictionary<(int Id, int Occurrence), int> Rows);

    // Only called on a binder matching the pinned stock digest.
    public static Dictionary<string, Table> Index(byte[] data)
    {
        var tables = new Dictionary<string, Table>(StringComparer.Ordinal);
        int count = ToInt32(data, 12);
        int stride = checked((int)ToInt64(data, 32));
        for (int i = 0; i < count; i++)
        {
            int entry = 64 + stride * i;
            int start = ToInt32(data, entry + 24);
            int name = ToInt32(data, entry + 32);
            int end = name;
            while (ToUInt16(data, end) != 0) end += 2;
            var path = Encoding.Unicode.GetString(data, name, end - name).Replace('\\', '/');
            int rows = ToUInt16(data, start + 10);
            int width = rows >= 2 ? ToInt32(data, start + 96) - ToInt32(data, start + 72) : 0;
            var table = new Table(ToUInt16(data, start + 8), rows, width, new());
            tables.Add(Path.GetFileNameWithoutExtension(path), table);
            var occurrences = new Dictionary<int, int>();
            for (int j = 0; j < table.Count; j++)
            {
                int row = start + 64 + 24 * j;
                int id = ToInt32(data, row);
                int occurrence = occurrences[id] = occurrences.GetValueOrDefault(id) + 1;
                table.Rows.Add((id, occurrence), start + ToInt32(data, row + 8));
            }
        }
        return tables;
    }
}
