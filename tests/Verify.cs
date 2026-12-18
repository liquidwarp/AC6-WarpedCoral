using WarpedSoft;
using System.Security.Cryptography;

internal static class Verify
{
    private const string ThirdPerson = "2E0B7DEEDBD1BB38985F19BF50FD24A807F3D2C5CEB2A5896000402EE58E7686";
    private const string FirstPerson = "5C453DA00C4B3B3F875D3CB1F6DCED0C87C6A096649C51BB8A83070A685D1DB1";
    private const string GraphicsDigest = "DBB8917BD8CF8BF9DA230AEC48C61A91814A7282713C6114BBD043AA2FD6A2A8";

    public static void Build(byte[] stock, string output, Graphics.Result? graphics, bool firstPerson, string[] files)
    {
        // Verify the actual package assembled from all selected files, including custom layers.
        var (_, mod) = Game.Regulation.Read(Path.Combine(output, "regulation.bin"), requireVanilla: false);
        string expected = firstPerson ? FirstPerson : ThirdPerson;
        string actual = Convert.ToHexString(SHA256.HashData(mod));
        if (actual != expected)
            throw new InvalidDataException($"Decoded regulation digest mismatch. Expected {expected}, found {actual}.");

        if (graphics != null)
        {
            var folder = Path.Combine(output, "param", "drawparam");
            if (graphics.Digest != GraphicsDigest || Directory.GetFiles(folder).Length != 222)
                throw new InvalidDataException("Unexpected decoded graphics output.");
        }

        if (!firstPerson) CheckLayers(stock, files);
        Console.WriteLine("Regression tests passed.");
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
            ("90", "ACE528765FE30E7CB1689C222F2F1C1F2AD9E574C98BF8D92E85382EFDB0D7F1"),
            ("91", "7067054D46DADE76EA737430C1F042A10AD37ABEB20B9D1EB4C86660A18A0DC9")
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
