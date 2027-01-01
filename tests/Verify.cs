using WarpedSoft;
using System.Security.Cryptography;

internal static class Verify
{
    private const string ThirdPerson = "B5DA7A094E9C7EDAE87773BA575C4B9FD66A22E684D926333078DFFB628574A0";
    private const string FirstPerson = "F7508A594B59F568922FDD0313CFB92A4BF1A72E079E2F424A9A85AB8671370C";
    private const string GraphicsDigest = "DBB8917BD8CF8BF9DA230AEC48C61A91814A7282713C6114BBD043AA2FD6A2A8";

    public static void Build(BuildResult result, bool firstPerson, string[] files)
    {
        var (stock, patch, graphics, output) = result;
        // Verify the actual package assembled from all selected files, including custom layers.
        var (_, mod) = Game.Regulation.Read(Path.Combine(output, "regulation.bin"), requireVanilla: false);
        CheckGameplay(mod, patch);
        string expected = firstPerson ? FirstPerson : ThirdPerson;
        string actual = Convert.ToHexString(SHA256.HashData(mod));
        if (actual != expected)
            throw new InvalidDataException($"Decoded regulation digest mismatch. Expected {expected}, found {actual}.");

        if (graphics != null)
        {
            var folder = Path.Combine(output, "param", "drawparam");
            if (graphics.Digest != GraphicsDigest || Directory.GetFiles(folder, "*.gparam.dcx").Length != graphics.Changed)
                throw new InvalidDataException("Unexpected decoded graphics output.");
        }

        if (!firstPerson) CheckLayers(stock, files);
        Console.WriteLine("Regression tests passed.");
    }

    private static void CheckGameplay(byte[] mod, Patching patch)
    {
        var tables = Binder.Index(mod);
        void Expect(string table, int id, string name, decimal expected)
        {
            decimal actual = patch.Fields[(table, name)].Read(mod, tables[table].Offset(new RowKey(id)));
            if (actual != expected)
                throw new InvalidDataException($"{table} {id} {name} expected {expected}, found {actual}.");
        }

        Expect("NpcParam", 41000100, "hp", 40110); // BALTEUS
        Expect("NpcParam", 64200000, "hp", 17960); // STRIDER eye
        Expect("NpcParam", 10201000, "spEffectID5", -1); // Sulla
        Expect("SpEffectParam", 9981, "maxHpRate", 0.7m);
        Expect("SpEffectParam", 2020018, "maxHpRate", 1); // Hostile Iguazu and Volta

        foreach (int hand in new[] { 10000000, 15000000 })
        {
            Expect("EquipParamWeapon", hand + 40000, "totalBulletNum", 160);
            Expect("EquipParamWeapon", hand + 70300, "totalBulletNum", 1000);
            Expect("EquipParamWeapon", hand + 80100, "totalBulletNum", 360);
            Expect("EquipParamWeapon", hand + 200, "heat_OverHeatSubValueScalePercent", 250);
            Expect("EquipParamWeapon", hand + 200, "unk54c_3", 1);
            Expect("EquipParamWeapon", hand, "behaviorVariationId", 10000);
        }
        Expect("BehaviorParam_PC", 110000000, "variationId", 10000);
        Expect("BehaviorParam_PC", 110000000, "numContinueShoot", 3);
        Expect("BehaviorParam_PC", 110000000, "shootInterval", 0.06m);
    }

    // Historical intermediate hashes refer to the third-person layer sequence.
    private static void CheckLayers(byte[] stock, string[] files)
    {
        (string Layer, string Digest)[] checkpoints =
        [
            ("20", "D54F6775050610A303714CEB15C7A5254D646A3177789910B5ABBB54031CA41D"),
            ("30", "740419234EE34B689B4FAE0D6077D80BD2268F009D50E3CF013BDF4EA8B45174"),
            ("40", "97220E27C0674CD61CCDF0A8AA7A835F641FC1EB5B9AB53C7C6C58BD68D3E521"),
            ("50", "E43AF915C635E55B0B45A4570BCBA24267604EBF52EF7018B0F027D3505A1CB8"),
            ("60", "6AF252A025A7E7322DF3A4A1F6B02F362A627C92FAC08FDF82DEEB41A938BBC0"),
            ("70", "37CBDD7B8A5B48B0FBF689B0931ADDAB51DD6DB698DBC976CCB2C92439A3B865"),
            ("80", "A13F488F3E64FE28DFB44D67422F894E8B04783977483A72E5D5414DDE28FA57"),
            ("90", "F25BBE57389A8683AC60705A98918C6E65D48336CB61F56D81181C44294BD258"),
            ("91", ThirdPerson)
        ];
        foreach (var (layer, expected) in checkpoints)
        {
            var prefix = files.Where(path => string.CompareOrdinal(Path.GetFileName(path), 0, layer, 0, 2) <= 0);
            var patch = Patching.Build(stock, $"layouts/{Game.Regulation.Version}.csv", prefix);
            if (Convert.ToHexString(SHA256.HashData(patch.Data)) != expected)
                throw new InvalidDataException($"Cumulative build through layer {layer} differs from reference.");
        }
    }
}
