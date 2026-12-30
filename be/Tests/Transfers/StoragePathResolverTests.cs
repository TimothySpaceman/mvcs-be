using Lib.Modules.Transfers.Utils;

namespace Tests.Transfers;

public class StoragePathResolverTests
{
    [Theory]
    [InlineData("", false, "scope/file")]
    [InlineData("root", false, "root/scope/file")]
    [InlineData("/root/nested/", false, "root/nested/scope/file")]
    [InlineData("/root", true, "/root/scope/file")]
    [InlineData("/", true, "/scope/file")]
    public void ResolvesPathInsideRoot(string root, bool isAbsolute, string expected)
    {
        var resolver = new StoragePathResolver(root, isAbsolute);

        Assert.Equal(expected, resolver.Resolve("scope", "file"));
        Assert.Equal(expected, resolver.Resolve("scope/file"));
    }
}
