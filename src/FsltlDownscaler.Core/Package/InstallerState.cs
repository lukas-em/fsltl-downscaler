using System.Text.Json;

namespace FsltlDownscaler.Package;

/// <summary>
/// fsltl-install-state.json, written by the FSLTL Installer (since FSLTL 1.7.3) into the package folder.
/// It lists every file of the package with size and SHA256. The installer uses it to check the package.
/// This tool only reads it and never changes it: after a downscale the installer reports the downscaled
/// textures as damaged and offers a repair, which downloads the full-size textures again.
/// </summary>
public sealed record InstallerState(
    string? Version,
    string? Channel,
    IReadOnlyList<string> Sets,
    int Files,
    int Textures,
    int TexturesChanged)
{
    public const string FileName = "fsltl-install-state.json";

    public static bool Exists(PackageContext pkg) => File.Exists(Path.Combine(pkg.Root, FileName));

    /// <summary>Reads the file and compares the listed texture sizes with the disk. Null if there is no such file.</summary>
    public static InstallerState? TryLoad(PackageContext pkg)
    {
        string path = Path.Combine(pkg.Root, FileName);
        if (!File.Exists(path))
        {
            return null;
        }

        using var doc = JsonDocument.Parse(File.ReadAllBytes(path));
        var root = doc.RootElement;
        string? version = String(root, "version");
        string? channel = String(root, "channel");

        var sets = new List<string>();
        if (root.TryGetProperty("selection", out var selection) && selection.ValueKind == JsonValueKind.Object
            && selection.TryGetProperty("sets", out var setList) && setList.ValueKind == JsonValueKind.Array)
        {
            sets.AddRange(setList.EnumerateArray().Where(s => s.ValueKind == JsonValueKind.String).Select(s => s.GetString()!));
        }

        int files = 0, textures = 0, changed = 0;
        if (root.TryGetProperty("units", out var units) && units.ValueKind == JsonValueKind.Object)
        {
            foreach (var unit in units.EnumerateObject())
            {
                if (!unit.Value.TryGetProperty("files", out var list) || list.ValueKind != JsonValueKind.Array)
                {
                    continue;
                }

                foreach (var file in list.EnumerateArray())
                {
                    files++;
                    string? rel = String(file, "path");
                    if (rel is null || !rel.EndsWith(".dds", StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    textures++;
                    long listed = file.TryGetProperty("size", out var size) && size.TryGetInt64(out long s) ? s : -1;
                    var info = new FileInfo(Path.Combine(pkg.Root, rel.Replace('/', Path.DirectorySeparatorChar)));
                    if (!info.Exists || info.Length != listed)
                    {
                        changed++;
                    }
                }
            }
        }

        return new InstallerState(version, channel, sets, files, textures, changed);
    }

    private static string? String(JsonElement obj, string name) =>
        obj.ValueKind == JsonValueKind.Object && obj.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String
            ? v.GetString()
            : null;
}
