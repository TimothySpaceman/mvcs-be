namespace Lib.Modules.Transfers.Utils;

public class StoragePathResolver(string root, bool isAbsolute = false)
{
    public string Resolve(params string[] segments)
    {
        var parts = segments
            .Prepend(root)
            .Select(s => s.Trim('/'))
            .Where(s => s.Length > 0);

        var path = string.Join("/", parts);
        return isAbsolute ? "/" + path : path;
    }
}
