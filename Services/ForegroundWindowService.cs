using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace Clipcat.Services;

public enum TargetApplication { ChatGpt, Paint, Explorer }

public readonly record struct WindowTarget(nint Window, uint ProcessId, TargetApplication Application = TargetApplication.ChatGpt);

public sealed class ForegroundWindowService
{
    private readonly Func<WindowTarget?> _readTarget;
    private readonly Func<bool> _keysPressed;
    private readonly Func<bool> _sendPaste;

    public ForegroundWindowService() : this(ReadNativeTarget, ArePasteKeysPressed, SendNativePaste) { }

    internal ForegroundWindowService(Func<WindowTarget?> readTarget, Func<bool> keysPressed, Func<bool> sendPaste)
    {
        _readTarget = readTarget;
        _keysPressed = keysPressed;
        _sendPaste = sendPaste;
    }

    public WindowTarget? CaptureTarget() => _readTarget();

    public bool IsStillActive(WindowTarget target) => _readTarget() == target;

    public bool TryPaste(WindowTarget? originalTarget)
    {
        // Never activate a window or retry later: only the window active when
        // the image arrived may receive one Ctrl+V, while it is still active.
        if (originalTarget is not { Window: not 0, ProcessId: > 0 } target ||
            target.Application == TargetApplication.Explorer ||
            _readTarget() != target || _keysPressed() || _readTarget() != target)
        {
            return false;
        }

        return _sendPaste();
    }

    internal static bool IsChatGptProcess(string processName) =>
        string.Equals(processName, "ChatGPT", StringComparison.OrdinalIgnoreCase);

    internal static TargetApplication? ClassifyProcess(string processName) => processName.ToLowerInvariant() switch
    {
        "chatgpt" => TargetApplication.ChatGpt,
        "mspaint" => TargetApplication.Paint,
        "explorer" => TargetApplication.Explorer,
        _ => null
    };

    private static WindowTarget? ReadNativeTarget()
    {
        var window = GetForegroundWindow();
        if (window == 0) return null;
        GetWindowThreadProcessId(window, out var processId);
        if (processId == 0) return null;
        try
        {
            using var process = Process.GetProcessById((int)processId);
            var application = ClassifyProcess(process.ProcessName);
            if (application is null) return null;
            if (application == TargetApplication.Explorer)
            {
                var className = new System.Text.StringBuilder(128);
                GetClassName(window, className, className.Capacity);
                if (className.ToString() is not ("CabinetWClass" or "ExploreWClass")) return null;
            }
            return new WindowTarget(window, processId, application.Value);
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or Win32Exception)
        {
            return null;
        }
    }

    private static bool ArePasteKeysPressed() =>
        new[] { 0x10, 0x11, 0x12, 0x5B, 0x5C, 0x56 }.Any(key => (GetAsyncKeyState(key) & 0x8000) != 0);

    internal static Input[] CreatePasteInputs() => new[]
    {
        Key(0x11, false), Key(0x56, false), Key(0x56, true), Key(0x11, true)
    };

    private static bool SendNativePaste()
    {
        var inputs = CreatePasteInputs();
        var sent = SendInput((uint)inputs.Length, inputs, Marshal.SizeOf<Input>());
        if (sent > 0 && sent < inputs.Length)
        {
            // Release only keys belonging to this incomplete injection.
            var releases = new[] { Key(0x56, true), Key(0x11, true) };
            SendInput((uint)releases.Length, releases, Marshal.SizeOf<Input>());
        }
        return sent == inputs.Length;
    }

    private static Input Key(ushort virtualKey, bool up) => new()
    {
        Type = 1,
        Data = new InputData { Keyboard = new KeyboardInput { VirtualKey = virtualKey, Flags = up ? 2u : 0u } }
    };

    [StructLayout(LayoutKind.Sequential)]
    internal struct Input { public uint Type; public InputData Data; }

    [StructLayout(LayoutKind.Explicit)]
    internal struct InputData
    {
        [FieldOffset(0)] public KeyboardInput Keyboard;
        [FieldOffset(0)] public MouseInput Mouse;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct KeyboardInput
    {
        public ushort VirtualKey, Scan;
        public uint Flags, Time;
        public nuint ExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct MouseInput
    {
        public int X, Y;
        public uint MouseData, Flags, Time;
        public nuint ExtraInfo;
    }

    [DllImport("user32.dll")] private static extern nint GetForegroundWindow();
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(nint window, out uint processId);
    [DllImport("user32.dll")] private static extern short GetAsyncKeyState(int virtualKey);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetClassName(nint window, System.Text.StringBuilder className, int maxCount);
    [DllImport("user32.dll", SetLastError = true)]
    private static extern uint SendInput(uint count, Input[] inputs, int size);
}
