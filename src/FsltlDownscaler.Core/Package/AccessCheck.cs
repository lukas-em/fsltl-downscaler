using System.Runtime.Versioning;
using System.Security;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text;

namespace FsltlDownscaler.Package;

/// <summary>
/// Windows denied the tool access to a file of the package. This happens when the folder's permissions
/// don't include the Windows user, e.g. after it was copied from another PC, an old Windows installation
/// or another drive, or when it was created by a program that ran as administrator. Common with packages
/// that are linked into the Community folder from another drive.
/// </summary>
public sealed class PackageAccessException(string message, string path, string root, Exception inner) : Exception(message, inner)
{
    /// <summary>The file or folder Windows denied access to.</summary>
    public string Path { get; } = path;

    /// <summary>The real package folder.</summary>
    public string Root { get; } = root;

    /// <summary>One line for places with little room.</summary>
    public string ShortMessage => $"Windows denies access to {Root}";
}

/// <summary>Turns "Access to the path is denied" into a message users can act on, and collects details for the diagnostics.</summary>
public static class AccessCheck
{
    /// <summary>True when the tool runs as administrator.</summary>
    public static bool IsElevated { get; } = GetElevated();

    /// <summary>
    /// The exception to show when Windows denies access to <paramref name="path"/> inside the package
    /// in <paramref name="root"/>. <paramref name="selected"/> is the folder the user chose, if it is a link.
    /// </summary>
    public static PackageAccessException Denied(string path, string root, string? selected, Exception inner)
    {
        string nl = Environment.NewLine;
        var sb = new StringBuilder();
        sb.Append($"Windows doesn't allow the tool to open {System.IO.Path.GetFileName(path)} in {root}.");
        if (selected is not null && !string.Equals(selected, root, StringComparison.OrdinalIgnoreCase))
        {
            sb.Append($" Your Community folder links to this folder.");
        }

        sb.Append(nl).Append(nl);
        sb.Append("The folder's permissions don't include your Windows user. ");
        sb.Append("This happens when the folder was copied from another PC or drive, or was created by a program that ran as administrator. ");
        sb.Append("To fix it, open the folder's Properties > Security and give your user Full control for the folder and everything in it. ");
        sb.Append("The tool doesn't need admin rights once the permissions are right.");
        return new PackageAccessException(sb.ToString(), path, root, inner);
    }

    /// <summary>Runs <paramref name="action"/> and turns a denied access into a <see cref="PackageAccessException"/>.</summary>
    public static T Guard<T>(string path, string root, string? selected, Func<T> action)
    {
        try
        {
            return action();
        }
        catch (UnauthorizedAccessException ex)
        {
            throw Denied(path, root, selected, ex);
        }
    }

    /// <summary>
    /// Lines for the diagnostics: attributes, owner and permissions of <paramref name="path"/>.
    /// Never throws. Each part that can't be read says so.
    /// </summary>
    public static IEnumerable<string> Describe(string path)
    {
        var lines = new List<string>();
        try
        {
            var attr = File.GetAttributes(path);
            lines.Add($"Attributes: {attr}");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            lines.Add($"Attributes: ? ({ex.Message})");
        }

        try
        {
            var root = new DirectoryInfo(System.IO.Path.GetPathRoot(System.IO.Path.GetFullPath(path)) ?? path);
            var drive = new DriveInfo(root.FullName);
            lines.Add($"Drive: {drive.Name} {drive.DriveType}, {drive.DriveFormat}");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
        {
            lines.Add($"Drive: ? ({ex.Message})");
        }

        if (!OperatingSystem.IsWindows())
        {
            return lines;
        }

        try
        {
            FileSystemSecurity sec = Directory.Exists(path)
                ? new DirectoryInfo(path).GetAccessControl(AccessControlSections.Owner | AccessControlSections.Access)
                : new FileInfo(path).GetAccessControl(AccessControlSections.Owner | AccessControlSections.Access);
            lines.Add($"Owner: {Name(sec.GetOwner(typeof(SecurityIdentifier)))}");
            foreach (FileSystemAccessRule rule in sec.GetAccessRules(true, true, typeof(SecurityIdentifier)))
            {
                lines.Add($"  {rule.AccessControlType} {Name(rule.IdentityReference)}: {rule.FileSystemRights}{(rule.IsInherited ? " (inherited)" : string.Empty)}");
            }
        }
        catch (SystemException ex)
        {
            lines.Add($"Permissions: can't be read ({ex.Message})");
        }

        try
        {
            using var id = WindowsIdentity.GetCurrent();
            lines.Add($"Current user: {Name(id.User)}");
        }
        catch (SecurityException ex)
        {
            lines.Add($"Current user: ? ({ex.Message})");
        }

        return lines;
    }

    /// <summary>Account name with SID. The SID stays when the account is unknown, e.g. a user of an old Windows installation.</summary>
    [SupportedOSPlatform("windows")]
    private static string Name(IdentityReference? id)
    {
        if (id is null)
        {
            return "?";
        }

        try
        {
            string name = id.Translate(typeof(NTAccount)).Value;
            return $"{name} ({id.Value})";
        }
        catch (SystemException)
        {
            return $"unknown account ({id.Value})";
        }
    }

    private static bool GetElevated()
    {
        if (!OperatingSystem.IsWindows())
        {
            return false;
        }

        try
        {
            using var id = WindowsIdentity.GetCurrent();
            return new WindowsPrincipal(id).IsInRole(WindowsBuiltInRole.Administrator);
        }
        catch (SecurityException)
        {
            return false;
        }
    }
}
