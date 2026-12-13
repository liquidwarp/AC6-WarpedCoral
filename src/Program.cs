using System.Globalization;
using System.Security.Cryptography;

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
if (args.Length != 1)
{
    Console.Error.WriteLine("Usage from repository root: dotnet run --project src -- <game folder or regulation.bin>");
    return 2;
}

try
{
    if (!BitConverter.IsLittleEndian) throw new PlatformNotSupportedException();
    string input = Regulation.Find(args[0]);
    string output = Path.GetFullPath("artifacts/mod/regulation.bin");
    if (string.Equals(input, output, StringComparison.OrdinalIgnoreCase))
        throw new InvalidDataException("The input cannot also be the output.");

    var (header, binder) = Regulation.Read(input, requireVanilla: true);
    var patcher = new Patching(binder, $"layouts/{Regulation.Version}.csv");
    var files = Directory.GetFiles("patches", "*.csv").Order(StringComparer.Ordinal).ToArray();
    if (files.Length == 0) throw new InvalidDataException("No CSV files in patches.");
    foreach (var path in files) patcher.Apply(path);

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
