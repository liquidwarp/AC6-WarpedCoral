using System.CommandLine;
using System.Globalization;
using System.Security.Cryptography;

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
var inputPath = new Argument<string>("input") { Description = "Game folder or clean regulation.bin file." };
var firstPerson = new Option<bool>("--first-person")
{
    Description = "Use the first-person camera. The default is responsive third person.",
    Arity = ArgumentArity.Zero
};
firstPerson.Validators.Add(result =>
{
    if (result.IdentifierTokenCount > 1)
        result.AddError($"{result.Option.Name} may only be specified once.");
});

var command = new RootCommand("Build Warped Coral from the repository root.") { inputPath, firstPerson };
command.SetAction(result => Build(result.GetRequiredValue(inputPath), result.GetValue(firstPerson)));

try
{
    var result = command.Parse(args);
    int exitCode = result.Invoke(new InvocationConfiguration { EnableDefaultExceptionHandler = false });
    return result.Errors.Count > 0 ? 2 : exitCode;
}
catch (Exception ex)
{
    Console.Error.WriteLine($"Build failed: {ex.Message}");
    return 1;
}

static void Build(string inputPath, bool firstPerson)
{
    if (!BitConverter.IsLittleEndian) throw new PlatformNotSupportedException();
    string input = Regulation.Find(inputPath);
    string output = Path.GetFullPath("artifacts/mod/regulation.bin");
    if (string.Equals(input, output, StringComparison.OrdinalIgnoreCase))
        throw new InvalidDataException("The input cannot also be the output.");

    var (header, binder) = Regulation.Read(input, requireVanilla: true);
    var files = Directory.GetFiles("patches", "*.csv").ToList();
    string firstPersonLayer = Path.Combine("patches", "99-first-person.csv");
    if (!firstPerson)
        files.RemoveAll(path => path.Equals(firstPersonLayer, StringComparison.OrdinalIgnoreCase));
    else if (!File.Exists(firstPersonLayer))
        throw new FileNotFoundException($"Missing layer file {firstPersonLayer}.");
    if (files.Count == 0) throw new InvalidDataException("No CSV files in patches.");
    var patcher = Patching.Build(binder, $"layouts/{Regulation.Version}.csv", files);

    string mod = Directory.CreateDirectory(Path.GetDirectoryName(output)!).FullName;
    Graphics.Publish(Path.GetDirectoryName(input)!, Path.Combine(mod, "param", "drawparam"));
    Regulation.Publish(output, header, patcher.Data);
    Console.WriteLine($"Verified {patcher.Operations} operations on {patcher.Targets} distinct fields.");
    Console.WriteLine($"Decoded SHA-256: {Convert.ToHexString(SHA256.HashData(patcher.Data))}");
    Console.WriteLine(output);
}
