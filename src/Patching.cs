using Microsoft.VisualBasic.FileIO;
using System.Globalization;

internal sealed class Patching
{
    // Unedited rows, including copies. Scale-vanilla uses this even after earlier edits.
    private readonly byte[] baseline;
    private readonly Dictionary<string, Regulation.Table> tables;
    private readonly Dictionary<(string, string), Field> fields = new();
    private readonly HashSet<(string, int, int, string)> touched = new();
    public byte[] Data { get; }
    public int Operations { get; private set; }
    public int Targets => touched.Count;

    public static Patching Build(byte[] binder, string layout, IEnumerable<string> files)
    {
        var paths = files.OrderBy(Path.GetFileName, StringComparer.Ordinal).ToArray();
        static bool IsCopy(string path) => path.EndsWith(".copies.csv", StringComparison.OrdinalIgnoreCase);

        // Resolve all sources against clean input, before any field edits or other copies.
        var tables = Regulation.Index(binder);
        var copies = ReadCopies(paths.Where(IsCopy), tables);
        if (copies.Count > 0)
        {
            binder = Regulation.CopyRows(binder, tables.Values, copies);
            tables = Regulation.Index(binder);
        }

        var patcher = new Patching(binder, tables, layout);
        foreach (var path in paths.Where(path => !IsCopy(path))) patcher.Apply(path);
        return patcher;
    }

    private static Dictionary<Regulation.Table, Dictionary<int, int>> ReadCopies(
        IEnumerable<string> paths, Dictionary<string, Regulation.Table> tables)
    {
        var copies = new Dictionary<Regulation.Table, Dictionary<int, int>>();
        foreach (var path in paths)
        {
            int count = 0;
            ReadCsv(path, "Table,SourceId,Occurrence,NewId,Label", c =>
            {
                string name = c[0];
                int id = int.Parse(c[1]), occurrence = int.Parse(c[2]), target = int.Parse(c[3]);
                if (!tables.TryGetValue(name, out var table))
                    throw new InvalidDataException($"Unknown table {name}.");
                if (!table.Rows.TryGetValue((id, occurrence), out int source))
                    throw new InvalidDataException($"Missing source row {name} {id} occurrence {occurrence}.");
                if (!copies.TryGetValue(table, out var sourceOffsetByNewId))
                    copies.Add(table, sourceOffsetByNewId = new());
                if (table.Rows.ContainsKey((target, 1)) || !sourceOffsetByNewId.TryAdd(target, source))
                    throw new InvalidDataException($"Copy destination {name} {target} already exists.");
                if (table.Count + sourceOffsetByNewId.Count > ushort.MaxValue)
                    throw new InvalidDataException($"Too many rows in {name}.");
                count++;
            });
            Console.WriteLine($"{Path.GetFileName(path)}  {count} row copies");
        }
        return copies;
    }

    private Patching(byte[] binder, Dictionary<string, Regulation.Table> tables, string layout)
    {
        baseline = binder;
        Data = (byte[])binder.Clone();
        this.tables = tables;
        ReadCsv(layout, "Table,Width,Version,Field,Type,Offset,Bits,Shift", c =>
        {
            int width = int.Parse(c[1]);
            if (!tables.TryGetValue(c[0], out var table) || table.Version != int.Parse(c[2]) ||
                table.Width != width)
                throw new InvalidDataException($"Unexpected layout for {c[0]}.");
            var field = new Field(c[4], int.Parse(c[5]), int.Parse(c[6]), int.Parse(c[7]));
            field.Validate(width);
            fields.Add((c[0], c[3]), field);
        });
    }

    private void Apply(string path)
    {
        var seen = new HashSet<(string, int, int, string)>();
        ReadCsv(path, "Table,Id,Occurrence,Field,Expect,Operation,Value,Label", c =>
        {
            var (name, id, occurrence, key) = (c[0], int.Parse(c[1]), int.Parse(c[2]), c[3]);
            var cell = (name, id, occurrence, key);
            if (!seen.Add(cell)) throw new InvalidDataException($"Duplicate edit {cell} in one layer.");
            if (!fields.TryGetValue((name, key), out var field))
                throw new InvalidDataException($"Unknown field {name}.{key}.");
            if (!tables[name].Rows.TryGetValue((id, occurrence), out int start))
                throw new InvalidDataException($"Missing row {name} {id} occurrence {occurrence}.");

            decimal current = field.Read(Data, start);
            decimal expected = decimal.Parse(c[4], NumberStyles.Float);
            if (current != expected)
                throw new InvalidDataException($"{cell} expected {expected}, found {current}.");
            decimal argument = decimal.Parse(c[6], NumberStyles.Float);
            decimal value = c[5] switch
            {
                "set" => argument,
                "scale" => current * argument,
                "scale-vanilla" => field.Read(baseline, start) * argument,
                _ => throw new InvalidDataException($"Unknown operation '{c[5]}'.")
            };
            if (field.Type != "f32" && c[5] != "set")
                value = decimal.Round(value, 0, MidpointRounding.ToEven);
            field.Write(Data, start, value);
            touched.Add(cell);
        });
        Operations += seen.Count;
        Console.WriteLine($"{Path.GetFileName(path)}  {seen.Count}");
    }

    private static void ReadCsv(string path, string header, Action<string[]> process)
    {
        using var csv = new TextFieldParser(path);
        csv.SetDelimiters(",");
        var headings = header.Split(',');
        if (csv.ReadFields() is not { } names || !names.SequenceEqual(headings))
            throw new InvalidDataException($"{path} requires this header: {header}");
        if (csv.EndOfData) throw new InvalidDataException($"No entries in {path}.");
        while (!csv.EndOfData)
        {
            var line = csv.LineNumber;
            try
            {
                var c = csv.ReadFields();
                if (c == null || c.Length != headings.Length)
                    throw new InvalidDataException($"Expected {headings.Length} columns.");
                process(c);
            }
            catch (Exception ex)
            {
                throw new InvalidDataException($"{path}:{line}: {ex.Message}", ex);
            }
        }
    }
}
