using System.Buffers.Binary;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using static System.BitConverter;

// AC6 regulation.bin: IV + AES-CBC(DCX/DFLT(BND4)).
internal static class Regulation
{
    private static readonly byte[] Key = Convert.FromHexString(
        "10CEED477B7CD9D7E6938E114713E787D53913B10D318EC135E4BE50504E0E10");
    private const int DcxHeaderSize = 76, DcxRawSize = 28, DcxCompressedSize = 32;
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
        if (!dcx.AsSpan(0, 4).SequenceEqual("DCX\0"u8) || Size(20) != DcxHeaderSize ||
            !dcx.AsSpan(40, 4).SequenceEqual("DFLT"u8))
            throw new InvalidDataException("Expected a DFLT regulation from AC6 for PC.");

        int length = Size(DcxRawSize), compressed = Size(DcxCompressedSize);
        if (length is < BinderHeaderSize or > 100_000_000 || compressed <= 0 || compressed > dcx.Length - DcxHeaderSize)
            throw new InvalidDataException("Invalid DCX size.");
        var binder = new byte[length];
        using var source = new MemoryStream(dcx, DcxHeaderSize, compressed);
        using var zlib = new ZLibStream(source, CompressionMode.Decompress);
        zlib.ReadExactly(binder);
        if (zlib.ReadByte() != -1 || !binder.AsSpan(0, 4).SequenceEqual("BND4"u8))
            throw new InvalidDataException("Invalid BND4.");

        var version = Encoding.ASCII.GetString(binder, 24, 8);
        if (version != Version)
            throw new InvalidDataException($"Found regulation {version}. Expected vanilla 1.09.1 ({Version}).");
        if (requireVanilla && Convert.ToHexString(SHA256.HashData(binder)) != VanillaDigest)
            throw new InvalidDataException("The decoded file differs from vanilla AC6 1.09.1. Use a clean game file.");
        return (dcx[..DcxHeaderSize], binder);
    }

    public static void Publish(string path, byte[] header, byte[] binder)
    {
        using var buffer = new MemoryStream();
        buffer.Write(header);
        using (var zlib = new ZLibStream(buffer, CompressionLevel.SmallestSize, leaveOpen: true))
            zlib.Write(binder);
        var dcx = buffer.ToArray();
        BinaryPrimitives.WriteInt32BigEndian(dcx.AsSpan(DcxRawSize), binder.Length);
        BinaryPrimitives.WriteInt32BigEndian(dcx.AsSpan(DcxCompressedSize), dcx.Length - DcxHeaderSize);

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

    // BND4 entry pointers are absolute within the binder.
    private const int BinderHeaderSize = 64;
    private const int EntryStoredSize = 8, EntryRawSize = 16, EntryDataOffset = 24, EntryNameOffset = 32;

    // PARAM header and row pointers are relative to the start of the table.
    private const int ParamHeaderSize = 64, ParamRowCount = 10, ParamTypeOffset = 16, ParamDataOffset = 48;
    private const int DescriptorSize = 24, RowPayloadOffset = 8, RowNameOffset = 16;

    public record Table(int Entry, int Start, int Size, int Version, int Count, int Width,
                        Dictionary<(int Id, int Occurrence), int> Rows);

    public static Dictionary<string, Table> Index(byte[] data)
    {
        var tables = new Dictionary<string, Table>(StringComparer.Ordinal);
        int count = ToInt32(data, 12);
        int stride = checked((int)ToInt64(data, 32));
        for (int i = 0; i < count; i++)
        {
            int entry = BinderHeaderSize + stride * i;
            int start = ToInt32(data, entry + EntryDataOffset);
            int name = ToInt32(data, entry + EntryNameOffset);
            int end = name;
            while (ToUInt16(data, end) != 0) end += 2;
            var path = Encoding.Unicode.GetString(data, name, end - name).Replace('\\', '/');
            int rows = ToUInt16(data, start + ParamRowCount);
            int size = checked((int)ToInt64(data, entry + EntryStoredSize));
            int descriptors = start + ParamHeaderSize;
            int first = descriptors + rows * DescriptorSize;
            int width = rows switch
            {
                0 => 0,
                1 => start + ToInt32(data, start + ParamTypeOffset) - first,
                _ => ToInt32(data, descriptors + DescriptorSize + RowPayloadOffset)
                     - ToInt32(data, descriptors + RowPayloadOffset)
            };
            var table = new Table(entry, start, size, ToUInt16(data, start + 8), rows, width, new());
            tables.Add(Path.GetFileNameWithoutExtension(path), table);
            var occurrences = new Dictionary<int, int>();
            for (int j = 0; j < table.Count; j++)
            {
                int row = descriptors + DescriptorSize * j;
                int id = ToInt32(data, row);
                int occurrence = occurrences[id] = occurrences.GetValueOrDefault(id) + 1;
                table.Rows.Add((id, occurrence), start + ToInt32(data, row + RowPayloadOffset));
            }
        }
        return tables;
    }

    // Build each expanded PARAM once. BND4 file lengths exclude the alignment padding.
    public static byte[] CopyRows(byte[] stock, IEnumerable<Table> tables,
                                  Dictionary<Table, Dictionary<int, int>> copies)
    {
        static int Align(int n) => checked(n + 15) & ~15;
        int Space(Table t, int size) => t.Start + t.Size == stock.Length ? size : Align(size);
        int Size(Table t) => copies.TryGetValue(t, out var rows)
            ? checked(t.Size + rows.Count * (DescriptorSize + t.Width)) : t.Size;

        int extra = copies.Keys.Sum(t => Space(t, Size(t)) - Space(t, t.Size));
        var result = new byte[checked(stock.Length + extra)];
        int shift = 0;
        stock.AsSpan(0, tables.Min(t => t.Start)).CopyTo(result);
        foreach (var table in tables.OrderBy(t => t.Start))
        {
            int start = table.Start + shift, size = Size(table);
            TryWriteBytes(result.AsSpan(table.Entry + EntryDataOffset), start);
            if (copies.TryGetValue(table, out var rows))
            {
                TryWriteBytes(result.AsSpan(table.Entry + EntryStoredSize), (long)size);
                TryWriteBytes(result.AsSpan(table.Entry + EntryRawSize), (long)size);
                ExpandTable(stock.AsSpan(table.Start, table.Size), result.AsSpan(start, size), table, rows);
                shift += Space(table, size) - Space(table, table.Size);
            }
            else
                stock.AsSpan(table.Start, Space(table, table.Size)).CopyTo(result.AsSpan(start));
        }
        return result;
    }

    private static void ExpandTable(ReadOnlySpan<byte> input, Span<byte> output, Table table,
                                    Dictionary<int, int> copies)
    {
        int first = ParamHeaderSize + DescriptorSize * table.Count;
        int tail = first + table.Count * table.Width;
        int growth = output.Length - input.Length;
        int newFirst = first + copies.Count * DescriptorSize;
        // Some stock type offsets are stale. Locate the trailing bytes from the row
        // data and preserve the relative positions of all non-null string pointers.
        input[..ParamHeaderSize].CopyTo(output);
        input[tail..].CopyTo(output[(tail + growth)..]);
        TryWriteBytes(output, ToInt32(input) + growth);
        TryWriteBytes(output[ParamRowCount..], checked((ushort)(table.Count + copies.Count)));
        TryWriteBytes(output[ParamTypeOffset..], ToInt64(input[ParamTypeOffset..]) + growth);
        TryWriteBytes(output[ParamDataOffset..], (long)newFirst);

        // Insert by ID only in sorted tables. Keep duplicate occurrences stable
        // and append to tables whose original order has a different meaning.
        var rows = new List<(int Id, int Index)>(table.Count + copies.Count);
        bool sorted = true;
        for (int i = 0; i < table.Count; i++)
        {
            int id = ToInt32(input[(ParamHeaderSize + DescriptorSize * i)..]);
            if (i > 0 && id < rows[^1].Id) sorted = false;
            rows.Add((id, i));
        }
        foreach (var (id, source) in copies.OrderBy(pair => pair.Key))
            rows.Add((id, (source - table.Start - first) / table.Width));
        if (sorted) rows = rows.OrderBy(row => row.Id).ToList();

        for (int i = 0; i < rows.Count; i++)
        {
            var (id, index) = rows[i];
            var original = input.Slice(ParamHeaderSize + index * DescriptorSize, DescriptorSize);
            var row = output.Slice(ParamHeaderSize + i * DescriptorSize, DescriptorSize);
            int payload = newFirst + i * table.Width;
            original.CopyTo(row);
            TryWriteBytes(row, id);
            TryWriteBytes(row[RowPayloadOffset..], (long)payload);
            long name = ToInt64(original[RowNameOffset..]);
            if (name != 0) TryWriteBytes(row[RowNameOffset..], name + growth);
            input.Slice(first + index * table.Width, table.Width).CopyTo(output[payload..]);
        }
    }
}
