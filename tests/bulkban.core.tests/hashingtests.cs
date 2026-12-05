using System.Text;
using bulkban.Core;

namespace bulkban.core.tests;

public class HashingTests
{
    // SHA-256("abc")
    private const string AbcSha256 = "ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad";

    [Fact]
    public void Sha256HexHashesBytesAsLowercaseHex()
    {
        Assert.Equal(AbcSha256, Hashing.Sha256Hex(Encoding.UTF8.GetBytes("abc")));
    }

    [Fact]
    public void Sha256HexStreamMatchesBytes()
    {
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes("abc"));

        Assert.Equal(AbcSha256, Hashing.Sha256Hex(stream));
    }

    [Fact]
    public void SidecarContentUsesLfAndFileSize()
    {
        Assert.Equal($"{AbcSha256}  a.xml\n", Hashing.SidecarContent("a.xml", AbcSha256));
    }
}
