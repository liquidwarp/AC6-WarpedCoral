using WarpedSoft;

internal static class Game
{
    // AC6 Data0 public key from Smithbox / Andre.Formats.
    private const string PublicKey = """
        -----BEGIN RSA PUBLIC KEY-----
        MIIBDAKCAQEA7F43Ss9kroawBSUW6GBhSUo6GtxYtUV8zCPkcHhSJLGPASHhwsaX
        zMRrd+Ul9qB3oYchb4xYtdMWKFe0/ZDi9vgYXvF3rlWaZKAu1k/F6RwVAd//I3Kj
        JsYlhayskInKqB3BvB/KL2Ga8QBsZ/G9cLlUYsqIj3as9oqbfEXVmGVeuhg0I+NQ
        NL+2sThqp5eOQstfXQgqduOt0ixd/r9e5VjLhyj2z4hCEF2TVsDw9wGEBem1TkcO
        C/E8obl9fTHwEK7l2i8a4HafY7flU220r8y4UwQ+9Aq94xUYT2xdcTjdyBIaZtyS
        YmR86B680OyL9oiEonEFhh4cor/84PSmNQIFAOHX27k=
        -----END RSA PUBLIC KEY-----
        """;

    public static readonly Regulation Regulation = new(
        fileName: "regulation.bin",
        version: "10910042",
        vanillaDigest: "8D83BD5ECA602DBC7ABF49CF4766D24C85C04832469C4DA35FB7A7CE7CA1B670",
        key: Convert.FromHexString("10CEED477B7CD9D7E6938E114713E787D53913B10D318EC135E4BE50504E0E10"),
        codec: Dcx.Deflate);

    public static readonly ModBuilder Builder = new(Regulation, new Graphics(
        archive: new Archive("Data0", PublicKey,
            "35C8FD511E78CAF6998A553A54B30649AF2E1C24EA4594BA5D027161D751AC05",
            ArchiveLayout.Hash64, RequireEncryption: true),
        expected: new Coverage(284, 222, 744, 586),
        effects: new EffectFields(["GS Presents - Chromatic Aberration Enable"],
            [3, 7], "GS Presents - Vignetting Power"),
        oodle: new Oodle(OodleVersion.V8, "CBEFECB251694B74B0FC5CEA90C51F54BE9F83CE57188E5825BDDAEC618042F5"),
        optional: true,
        hashFileNameOnly: true,
        manifestHeader: "File,HeaderOffset,DcxSHA256"));
}
