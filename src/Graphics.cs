using System.Security.Cryptography;
using System.Text;
using static System.BitConverter;

internal static class Graphics
{
    // The GPARAM field directory contains relative offsets to descriptors.
    // Match internal names, since translated display names can vary by map.
    private static (int Ca, int Vignette) DisableEffects(byte[] raw)
    {
        if (!raw.AsSpan(0, 8).SequenceEqual("f\0i\0l\0t\0"u8))
            throw new InvalidDataException("Invalid GPARAM header.");
        int fields = ToInt32(raw, 36), values = ToInt32(raw, 40);
        int ca = 0, vignette = 0;
        for (int i = ToInt32(raw, 32); i < fields; i += 4)
        {
            int field = fields + ToInt32(raw, i);
            int name = field + 12, end = name;
            while (ToUInt16(raw, end) != 0) end += 2;
            string key = Encoding.Unicode.GetString(raw, name, end - name);
            bool isCa = key == "GS Presents - Chromatic Aberration Enable";
            if (!isCa && key != "GS Presents - Vignetting Power") continue;

            // CA uses two different 32-bit flag types. Vignette power is a float.
            byte type = raw[field + 8];
            if (isCa ? type is not (3 or 7) : type != 9)
                throw new InvalidDataException($"Unexpected GPARAM type for {key}.");
            int start = values + ToInt32(raw, field);
            int count = raw[field + 9];
            for (int j = 0; j < count; j++)
            {
                var value = raw.AsSpan(start + 4 * j, 4);
                if (ToInt32(value) == 0) continue;
                if (isCa) ca++; else vignette++;
                value.Clear();
            }
        }
        return (ca, vignette);
    }

    public static void Publish(string game, string folder)
    {
        if (!File.Exists(Path.Combine(game, "Data0.bhd")) && !File.Exists(Path.Combine(game, "Data0.bdt")))
        {
            Console.WriteLine("No Data0 archive beside regulation.bin. Building regulation only, leaving graphics untouched.");
            return;
        }

        using var archive = new DrawArchive(game);
        using var codec = new Kraken(game);
        using var digest = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        var files = new Dictionary<string, byte[]>(StringComparer.OrdinalIgnoreCase);
        int ca = 0, vignette = 0;
        foreach (var line in File.ReadLines("layouts/drawparam.csv").Skip(1))
        {
            var columns = line.Split(',');
            string name = columns[0];
            if (Path.GetFileName(name) != name || !name.EndsWith(".gparam.dcx", StringComparison.Ordinal))
                throw new InvalidDataException($"Invalid draw parameter name: {name}");
            byte[] dcx = archive.Read(name, int.Parse(columns[1]), columns[2]);
            var raw = codec.Decode(dcx);
            var changes = DisableEffects(raw);
            if (changes == (0, 0)) continue;
            ca += changes.Ca;
            vignette += changes.Vignette;
            var patched = codec.Encode(dcx, raw);
            if (!codec.Decode(patched).AsSpan().SequenceEqual(raw))
                throw new InvalidDataException($"Reopened {name} differs from the patched data.");
            files.Add(name, patched);
            digest.AppendData(Encoding.UTF8.GetBytes(name));
            digest.AppendData(raw);
        }
        if (files.Count != 222 || ca != 744 || vignette != 586)
            throw new InvalidDataException("Incomplete graphics edits for AC6 1.09.1.");

        // Validate the entire set before replacing any previous override.
        Directory.CreateDirectory(folder);
        foreach (var (name, data) in files)
        {
            string path = Path.Combine(folder, name);
            if (File.Exists(path) && File.ReadAllBytes(path).AsSpan().SequenceEqual(data)) continue;
            string temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                File.WriteAllBytes(temp, data);
                File.Move(temp, path, overwrite: true);
            }
            finally { File.Delete(temp); }
        }
        Console.WriteLine($"Graphics: {ca} CA and {vignette} vignette edits in {files.Count} files.");
        Console.WriteLine($"Decoded graphics SHA-256: {Convert.ToHexString(digest.GetHashAndReset())}");
    }
}
