using System.Globalization;
using System.Security.Cryptography;

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
try
{
    if (args is not ([_] or [_, "--first-person"]))
    {
        Console.Error.WriteLine("Usage from repository root: dotnet run --project src -- <game folder or regulation.bin> [--first-person]");
        return 2;
    }

    if (!BitConverter.IsLittleEndian) throw new PlatformNotSupportedException();
    string input = Regulation.Find(args[0]);
    string output = Path.GetFullPath("artifacts/mod/regulation.bin");
    if (string.Equals(input, output, StringComparison.OrdinalIgnoreCase))
        throw new InvalidDataException("The input cannot also be the output.");

    var (header, binder) = Regulation.Read(input, requireVanilla: true);
    var files = Directory.GetFiles("patches", "*.csv").ToList();
    string firstPerson = Path.Combine("patches", "99-first-person.csv");
    if (args.Length == 1)
        files.RemoveAll(path => path.Equals(firstPerson, StringComparison.OrdinalIgnoreCase));
    else if (!File.Exists(firstPerson))
        throw new FileNotFoundException($"Missing layer file {firstPerson}.");
    if (files.Count == 0) throw new InvalidDataException("No CSV files in patches.");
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
