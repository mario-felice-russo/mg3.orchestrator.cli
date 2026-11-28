using System.Security.AccessControl;

namespace Mg3.Orchestrator.Tests.Shared;

/// <summary>
/// Rende un file o una cartella non accessibile per l'utente corrente (lettura/scrittura negate con
/// <see cref="UnauthorizedAccessException"/>), con ripristino dei permessi originali a Dispose.
/// Su Linux i permessi Unix non impediscono nulla a root: in quel caso <see cref="Supported"/> è false.
/// </summary>
internal static class FileAccessGuard
{
    /// <summary>False solo su Unix quando il processo gira come root (i permessi non valgono).</summary>
    public static bool Supported => OperatingSystem.IsWindows() || Environment.UserName != "root";

    /// <summary>File esistente ma non leggibile: File.Exists resta true, la lettura fallisce.</summary>
    public static IDisposable DenyFileRead(string path)
    {
        if (OperatingSystem.IsWindows())
        {
            var rule = new FileSystemAccessRule(Environment.UserName, FileSystemRights.ReadData, AccessControlType.Deny);
            var info = new FileInfo(path);
            var security = info.GetAccessControl();
            security.AddAccessRule(rule);
            info.SetAccessControl(security);
            return new Restore(() =>
            {
                if (OperatingSystem.IsWindows())
                {
                    var current = info.GetAccessControl();
                    current.RemoveAccessRuleSpecific(rule);
                    info.SetAccessControl(current);
                }
            });
        }

        SetUnixMode(path, UnixFileMode.None);
        return new Restore(() =>
        {
            if (!OperatingSystem.IsWindows())
            {
                File.SetUnixFileMode(path, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.GroupRead | UnixFileMode.OtherRead);
            }
        });
    }

    /// <summary>Cartella non elencabile: Directory.GetFiles fallisce con UnauthorizedAccessException.</summary>
    public static IDisposable DenyDirectoryList(string directory)
    {
        if (OperatingSystem.IsWindows())
        {
            var rule = new FileSystemAccessRule(Environment.UserName, FileSystemRights.ListDirectory, AccessControlType.Deny);
            var info = new DirectoryInfo(directory);
            var security = info.GetAccessControl();
            security.AddAccessRule(rule);
            info.SetAccessControl(security);
            return new Restore(() =>
            {
                if (OperatingSystem.IsWindows())
                {
                    var current = info.GetAccessControl();
                    current.RemoveAccessRuleSpecific(rule);
                    info.SetAccessControl(current);
                }
            });
        }

        SetUnixMode(directory, UnixFileMode.None);
        return new Restore(() =>
        {
            if (!OperatingSystem.IsWindows())
            {
                File.SetUnixFileMode(directory, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute | UnixFileMode.GroupRead | UnixFileMode.GroupExecute | UnixFileMode.OtherRead | UnixFileMode.OtherExecute);
            }
        });
    }

    /// <summary>Cartella leggibile ma non scrivibile: la creazione di file dentro fallisce.</summary>
    public static IDisposable DenyDirectoryWrite(string directory)
    {
        if (OperatingSystem.IsWindows())
        {
            var rule = new FileSystemAccessRule(Environment.UserName, FileSystemRights.CreateFiles | FileSystemRights.WriteData, AccessControlType.Deny);
            var info = new DirectoryInfo(directory);
            var security = info.GetAccessControl();
            security.AddAccessRule(rule);
            info.SetAccessControl(security);
            return new Restore(() =>
            {
                if (OperatingSystem.IsWindows())
                {
                    var current = info.GetAccessControl();
                    current.RemoveAccessRuleSpecific(rule);
                    info.SetAccessControl(current);
                }
            });
        }

        SetUnixMode(directory, UnixFileMode.UserRead | UnixFileMode.UserExecute | UnixFileMode.GroupRead | UnixFileMode.GroupExecute | UnixFileMode.OtherRead | UnixFileMode.OtherExecute);
        return new Restore(() =>
        {
            if (!OperatingSystem.IsWindows())
            {
                File.SetUnixFileMode(directory, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute | UnixFileMode.GroupRead | UnixFileMode.GroupWrite | UnixFileMode.GroupExecute | UnixFileMode.OtherRead | UnixFileMode.OtherWrite | UnixFileMode.OtherExecute);
            }
        });
    }

    private static void SetUnixMode(string path, UnixFileMode mode)
    {
        if (!OperatingSystem.IsWindows())
        {
            File.SetUnixFileMode(path, mode);
        }
    }

    private sealed class Restore(Action action) : IDisposable
    {
        public void Dispose() => action();
    }
}
