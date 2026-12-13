using System.Numerics;
using System.Security.Cryptography;
using static System.BitConverter;

// AC6 1.09.1 Data0. The layout indexes the decoded BHD5 directory, so no
// other game assets need to be unpacked or copied into the project.
internal sealed class DrawArchive : IDisposable
{
    private const string DirectoryDigest = "35C8FD511E78CAF6998A553A54B30649AF2E1C24EA4594BA5D027161D751AC05";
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

    private readonly byte[] index;
    private readonly FileStream data;

    public DrawArchive(string game)
    {
        var bhd = File.ReadAllBytes(Path.Combine(game, "Data0.bhd"));
        if (Convert.ToHexString(SHA256.HashData(bhd)) != DirectoryDigest)
            throw new InvalidDataException("Expected the vanilla AC6 1.09.1 Data0.bhd.");

        using var rsa = RSA.Create();
        rsa.ImportFromPem(PublicKey);
        var key = rsa.ExportParameters(false);
        var modulus = new BigInteger(key.Modulus, true, true);
        var exponent = new BigInteger(key.Exponent, true, true);
        // Each 256-byte block encodes 255 bytes, including leading zeroes.
        index = new byte[bhd.Length / 256 * 255];
        for (int i = 0; i < bhd.Length / 256; i++)
        {
            var block = new BigInteger(bhd.AsSpan(i * 256, 256), true, true);
            var bytes = BigInteger.ModPow(block, exponent, modulus).ToByteArray(true, true);
            bytes.CopyTo(index, (i + 1) * 255 - bytes.Length);
        }
        data = File.OpenRead(Path.Combine(game, "Data0.bdt"));
    }

    public byte[] Read(string name, int entry, string digest)
    {
        ulong hash = 0;
        foreach (char c in "/param/drawparam/" + name) hash = hash * 0x85 + c;
        if (ToUInt64(index, entry) != hash)
            throw new InvalidDataException($"Wrong Data0 entry for {name}.");

        // All draw parameters in this build have one full-file AES range.
        int size = ToInt32(index, entry + 8);
        int key = ToInt32(index, entry + 32);
        if (ToInt32(index, key + 16) != 1 || ToInt64(index, key + 20) != 0 ||
            ToInt64(index, key + 28) != size)
            throw new InvalidDataException($"Unexpected archive layout for {name}.");
        data.Position = ToInt64(index, entry + 16);
        var encrypted = new byte[size];
        data.ReadExactly(encrypted);
        using var aes = Aes.Create();
        aes.Key = index[key..(key + 16)];
        var dcx = aes.DecryptEcb(encrypted, PaddingMode.None);
        if (Convert.ToHexString(SHA256.HashData(dcx)) != digest)
            throw new InvalidDataException($"{name} differs from vanilla AC6 1.09.1.");
        return dcx;
    }

    public void Dispose() => data.Dispose();
}
