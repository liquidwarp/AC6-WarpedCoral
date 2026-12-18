using System.CommandLine;
using System.Globalization;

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

var outputPath = new Option<string>("--output")
{
    Description = "Destination for the package (default: artifacts/mod)."
};
var test = new Option<bool>("--test") { Description = "Verify the selected preset against its reference hashes." };
var command = new RootCommand("Build Warped Coral from the repository root.") { inputPath, firstPerson, outputPath, test };
command.SetAction(result => Build(result.GetRequiredValue(inputPath), result.GetValue(outputPath),
                                  result.GetValue(firstPerson), result.GetValue(test)));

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

static void Build(string inputPath, string? outputPath, bool firstPerson, bool test)
{
    if (test && outputPath == null)
        throw new ArgumentException("Use --output with --test to verify a staged package.");
    var files = SelectLayers(firstPerson);
    var result = Game.Builder.Build(inputPath, outputPath ?? "artifacts/mod", files);
    if (test) Verify.Build(result.Stock, result.Output, result.Graphics, firstPerson, files);
    if (outputPath == null) Console.WriteLine(Path.Combine(result.Output, Game.Regulation.FileName));
}

static string[] SelectLayers(bool firstPerson)
{
    string[] third = ["40-camera.csv", "70-responsive-camera.csv"];
    string[] first = ["99-first-person.csv"];
    var required = firstPerson ? first : third;
    var excluded = firstPerson ? third : first;
    var files = Directory.GetFiles("patches", "*.csv");
    foreach (string name in required)
        if (!File.Exists(Path.Combine("patches", name)))
            throw new FileNotFoundException($"Missing layer file {name}.");

    return files.Where(path => !excluded.Contains(Path.GetFileName(path), StringComparer.OrdinalIgnoreCase)).ToArray();
}
