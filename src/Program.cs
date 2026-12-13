using System.Globalization;
using System.Security.Cryptography;
using System.Text.Json;

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
try
{
    var layers = JsonSerializer.Deserialize<Dictionary<string, string[]>>(File.ReadAllText("patches/layers.json"))
        ?? throw new InvalidDataException("Invalid patches/layers.json.");
    var options = args.Skip(1).ToHashSet(StringComparer.Ordinal);
    if (args.Length == 0 || options.Count != args.Length - 1 || !options.IsSubsetOf(layers.Keys.Select(k => "--" + k)))
    {
        string flags = string.Join(" ", layers.Keys.Select(name => $"[--{name}]"));
        Console.Error.WriteLine($"Usage from repository root: dotnet run --project src -- <game folder or regulation.bin> {flags}");
        return 2;
    }

    if (!BitConverter.IsLittleEndian) throw new PlatformNotSupportedException();
    string input = Regulation.Find(args[0]);
    string output = Path.GetFullPath("artifacts/mod/regulation.bin");
    if (string.Equals(input, output, StringComparison.OrdinalIgnoreCase))
        throw new InvalidDataException("The input cannot also be the output.");

    var (header, binder) = Regulation.Read(input, requireVanilla: true);
    var files = Directory.GetFiles("patches", "*.csv").ToList();
    if (files.Count == 0) throw new InvalidDataException("No CSV files in patches.");
    foreach (var (name, filenames) in layers)
    {
        if (!options.Contains("--" + name)) continue;
        if (filenames is not { Length: > 0 }) throw new InvalidDataException($"No files for layer {name}.");
        foreach (var filename in filenames)
        {
            string path = Path.Combine("patches", name, filename);
            if (!File.Exists(path)) throw new FileNotFoundException($"Missing layer file {path}.");
            files.Add(path);
        }
    }
    var patcher = Patching.Build(binder, $"layouts/{Regulation.Version}.csv", files);

    string mod = Directory.CreateDirectory(Path.GetDirectoryName(output)!).FullName;
    Graphics.Publish(Path.GetDirectoryName(input)!, Path.Combine(mod, "param", "drawparam"));
    Regulation.Publish(output, header, patcher.Data);
    Console.WriteLine($"Verified {patcher.Operations} operations on {patcher.Targets} distinct fields.");
    Console.WriteLine($"Decoded SHA-256: {Convert.ToHexString(SHA256.HashData(patcher.Data))}");
    Console.WriteLine(output);
    return 0;
}
catch (Exception ex)
{
    Console.Error.WriteLine($"Build failed: {ex.Message}");
    return 1;
}
