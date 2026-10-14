using System.IO;
using System.Runtime.InteropServices;
using Microsoft.CSharp.RuntimeBinder;

namespace Clipcat.Services;

public readonly record struct ExplorerFolderTarget(WindowTarget Window, string Path, nint Tab);

public sealed class ExplorerFolderService
{
    private readonly ForegroundWindowService _foreground;

    public ExplorerFolderService(ForegroundWindowService foreground) => _foreground = foreground;

    public ExplorerFolderTarget? CaptureFolder(WindowTarget target)
    {
        if (target.Application != TargetApplication.Explorer || !_foreground.IsStillActive(target)) return null;
        object? shell = null, windows = null;
        try
        {
            var shellType = Type.GetTypeFromProgID("Shell.Application");
            if (shellType is null) return null;
            shell = Activator.CreateInstance(shellType);
            if (shell is null) return null;
            windows = ((dynamic)shell).Windows();
            var activeTab = FindActiveTab(target.Window);
            var candidates = new List<ExplorerFolderTarget>();
            for (var index = 0; index < (int)((dynamic)windows).Count; index++)
            {
                object? browser = null, document = null, folder = null, item = null;
                try
                {
                    browser = ((dynamic)windows).Item(index);
                    if (browser is null || new nint((long)((dynamic)browser).HWND) != target.Window) continue;
                    var tab = GetBrowserWindow(browser);
                    if (activeTab != 0 && tab != activeTab) continue;
                    document = ((dynamic)browser).Document;
                    folder = ((dynamic)document).Folder;
                    item = ((dynamic)folder).Self;
                    if (!(bool)((dynamic)item).IsFileSystem) continue;
                    string path = ((dynamic)item).Path;
                    if (!IsUsableFolder(path)) continue;
                    candidates.Add(new ExplorerFolderTarget(target, System.IO.Path.TrimEndingDirectorySeparator(System.IO.Path.GetFullPath(path)), tab));
                }
                catch (Exception ex) when (ex is COMException or RuntimeBinderException or InvalidCastException or ArgumentException)
                {
                    // A closing tab or virtual Shell view is not a save destination.
                }
                finally { Release(item); Release(folder); Release(document); Release(browser); }
            }
            return candidates.Count == 1 && _foreground.IsStillActive(target) ? candidates[0] : null;
        }
        catch (Exception ex) when (ex is COMException or RuntimeBinderException or InvalidCastException)
        {
            return null;
        }
        finally { Release(windows); Release(shell); }
    }

    public bool IsStillActiveFolder(ExplorerFolderTarget original) => CaptureFolder(original.Window) == original;

    internal static bool IsUsableFolder(string? path) => !string.IsNullOrWhiteSpace(path) &&
        !path.StartsWith("::", StringComparison.Ordinal) && System.IO.Path.IsPathFullyQualified(path) && Directory.Exists(path);

    private static nint FindActiveTab(nint window)
    {
        // Explorer keeps the selected tab first in the child-window Z order.
        // Inactive tabs can still report WS_VISIBLE, so visibility is not a filter.
        return FindWindowEx(window, 0, "ShellTabWindowClass", null);
    }

    private static nint GetBrowserWindow(object browser)
    {
        nint pointer = 0;
        object? native = null;
        try
        {
            var service = new Guid("4C96BE40-915C-11CF-99D3-00AA004AE837");
            var shellBrowser = new Guid("000214E2-0000-0000-C000-000000000046");
            if (((INativeServiceProvider)browser).QueryService(ref service, ref shellBrowser, out pointer) < 0 || pointer == 0) return 0;
            native = Marshal.GetObjectForIUnknown(pointer);
            return ((IOleWindow)native).GetWindow(out var window) >= 0 ? window : 0;
        }
        finally { Release(native); if (pointer != 0) Marshal.Release(pointer); }
    }

    private static void Release(object? value)
    {
        if (value is not null && Marshal.IsComObject(value)) Marshal.ReleaseComObject(value);
    }

    [ComImport, Guid("6D5140C1-7436-11CE-8034-00AA006009FA"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface INativeServiceProvider
    {
        [PreserveSig] int QueryService(ref Guid service, ref Guid iid, out nint result);
    }

    [ComImport, Guid("00000114-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IOleWindow
    {
        [PreserveSig] int GetWindow(out nint window);
        [PreserveSig] int ContextSensitiveHelp([MarshalAs(UnmanagedType.Bool)] bool enterMode);
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern nint FindWindowEx(nint parent, nint after, string className, string? title);
}
