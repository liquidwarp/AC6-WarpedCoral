using System.Globalization;
using System.Security.Cryptography;

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
bool firstPerson = args is [_, "--first-person"];
if (args.Length != 1 && !firstPerson)
{
    Console.Error.WriteLine("Usage from repository root: dotnet run --project src -- <game folder or regulation.bin> [--first-person]");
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
    var files = Directory.GetFiles("patches", "*.csv");
    if (files.Length == 0) throw new InvalidDataException("No CSV files in patches.");
    if (firstPerson) files = [.. files, "patches/first-person/first-person.csv"];
    var patcher = new Patching(binder, $"layouts/{Regulation.Version}.csv");
    foreach (var path in files.OrderBy(Path.GetFileName, StringComparer.Ordinal)) patcher.Apply(path);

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
