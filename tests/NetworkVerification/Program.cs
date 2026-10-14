using System.Buffers.Binary;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Clipcat.Services;

internal static class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        try
        {
            if (args.Contains("--explorer-installed")) { VerifyExplorerInstalled(args[Array.IndexOf(args, "--explorer-installed") + 1]); return 0; }
            if (args.Contains("--paint-installed")) { VerifyPaintInstalled(args[Array.IndexOf(args, "--paint-installed") + 1]); return 0; }
            if (args.Contains("--probe-folder"))
            {
                var target = new ForegroundWindowService().CaptureTarget();
                Require(target is { Application: TargetApplication.Explorer }, "Explorer is not foreground");
                var folder = new ExplorerFolderService(new ForegroundWindowService()).CaptureFolder(target!.Value);
                var resolved = folder ?? throw new Exception("No unambiguous filesystem folder resolved");
                Console.WriteLine($"Explorer folder: {resolved.Path}; tab={resolved.Tab}");
                var expected = args[Array.IndexOf(args, "--probe-folder") + 1];
                Require(string.Equals(Path.GetFullPath(expected), resolved.Path, StringComparison.OrdinalIgnoreCase), "Wrong Explorer folder");
                return 0;
            }
            if (args.Contains("--installed")) { VerifyInstalled(args.Contains("--expect-paste")); return 0; }
            VerifyAutoPasteGuards();
            VerifyImageSaving();
            Require(!new Clipcat.Models.AppSettings().ShowPreview, "Fresh installation must not open image previews");
            Require(new Clipcat.Models.AppSettings().CopyToClipboard, "Fresh installation must copy images to the clipboard");
            var wifi = (IPAddress.Parse("192.168.0.23"), true, true, "wifi");
            var virtualBox = (IPAddress.Parse("192.168.56.1"), false, true, "virtualbox");
            var wsl = (IPAddress.Parse("172.23.64.1"), false, true, "wsl");
            var vpn = (IPAddress.Parse("10.8.0.2"), true, false, "vpn");
            var candidates = new[] { wifi, virtualBox, wsl, vpn };
            var permutations = Permute(candidates).ToArray();
            foreach (var order in permutations)
                Require(NetworkHelpers.SelectLocalIPv4(order).Equals(wifi.Item1), "LAN selection depends on adapter enumeration order");
            Require(NetworkHelpers.SelectLocalIPv4(Array.Empty<(IPAddress, bool, bool, string)>()).Equals(IPAddress.Loopback), "No-network fallback");
            Require(NetworkHelpers.SelectLocalIPv4(new[] { vpn }).Equals(vpn.Item1), "VPN-only fallback");
            Require(NetworkHelpers.SelectLocalIPv4(new[] { virtualBox, wifi }).Equals(wifi.Item1), "Wi-Fi connecting after virtual network");
            Console.WriteLine($"PASS: {permutations.Length} adapter-order permutations and offline/fallback cases");
            Console.WriteLine($"Selected current LAN: {NetworkHelpers.GetActiveLocalIPv4()}");
            VerifyReceiver().GetAwaiter().GetResult();
            return 0;
        }
        catch (Exception ex) { Console.Error.WriteLine(ex); return 1; }
    }

    private static async Task VerifyReceiver()
    {
        var key = AesGcmCrypto.GenerateKey();
        var completion = new TaskCompletionSource<byte[]>(TaskCreationOptions.RunContinuationsAsynchronously);
        await using var server = new TcpImageServer(key, bytes => completion.TrySetResult(bytes), _ => {}, ex => completion.TrySetException(ex));
        server.Start(18080);
        var expected = new byte[] { 1, 2, 3, 4, 5 };
        using var client = new TcpClient();
        await client.ConnectAsync(NetworkHelpers.GetActiveLocalIPv4(), server.BoundPort);
        await Send(client, expected, key);
        Require((await completion.Task.WaitAsync(TimeSpan.FromSeconds(5))).SequenceEqual(expected), "Encrypted receiver output mismatch");
        Console.WriteLine("PASS: encrypted TCP payload received through selected LAN address");
    }

    private static void VerifyInstalled(bool expectPaste)
    {
        Require(PairingIdentityService.TryLoadKey(out var key), "Existing pairing identity unreadable");
        var settings = SettingsService.Load();
        Require(settings.CopyToClipboard, "Clipboard copying disabled");
        var originalClipboard = Clipboard.GetDataObject();
        var bitmap = BitmapSource.Create(2, 2, 96, 96, PixelFormats.Bgra32, null,
            new byte[] { 0, 0, 255, 255, 0, 255, 0, 255, 255, 0, 0, 255, 255, 255, 255, 255 }, 8);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using var image = new MemoryStream();
        encoder.Save(image);
        var app = new System.Windows.Application();
        var box = new TextBox { Margin = new Thickness(12), MinHeight = 32 };
        var panel = new StackPanel();
        panel.Children.Add(new TextBlock { Text = "Clipcat — test odbioru i automatycznego wklejania", Margin = new Thickness(12) });
        panel.Children.Add(box);
        var window = new Window { Title = "Clipcat — test", Width = 480, Height = 180, Content = panel };
        var pasteCount = 0;
        var enterCount = 0;
        Exception? failure = null;
        box.PreviewKeyDown += (_, e) =>
        {
            if (e.Key == Key.Enter) enterCount++;
            if (e.Key == Key.V && Keyboard.Modifiers.HasFlag(ModifierKeys.Control)) { pasteCount++; e.Handled = true; }
        };
        window.ContentRendered += async (_, _) =>
        {
            try
            {
                window.Activate();
                box.Focus();
                await Task.Delay(300);
                Require(GetForegroundWindow() == new WindowInteropHelper(window).Handle, "Test window is not foreground; no photo sent");
                using var client = new TcpClient();
                await client.ConnectAsync(NetworkHelpers.GetActiveLocalIPv4(), settings.Port);
                await Send(client, image.ToArray(), key);
                await Task.Delay(1200);
                var received = Clipboard.GetImage();
                Require(received is not null && received.PixelWidth == 2 && received.PixelHeight == 2, "No matching image in clipboard");
                var expectedPixels = new byte[16]; bitmap.CopyPixels(expectedPixels, 8, 0);
                var converted = new FormatConvertedBitmap(received, PixelFormats.Bgra32, null, 0);
                var actual = new byte[16]; converted.CopyPixels(actual, 8, 0);
                Require(actual.SequenceEqual(expectedPixels), "Clipboard pixels differ");
                Require(pasteCount == (expectPaste ? 1 : 0), $"Expected paste count {(expectPaste ? 1 : 0)}, received {pasteCount}");
                Require(enterCount == 0, "Enter must never be sent");
                Console.WriteLine($"PASS: installed receiver copied PNG; foreground native Ctrl+V count={pasteCount}; Enter count={enterCount}");
            }
            catch (Exception ex) { failure = ex; }
            finally
            {
                try
                {
                    if (originalClipboard is not null) Clipboard.SetDataObject(originalClipboard, true);
                    else Clipboard.Clear();
                }
                catch (Exception ex) { failure ??= ex; }
                window.Close();
            }
        };
        app.Run(window);
        if (failure is not null) throw failure;
    }

    private static void VerifyAutoPasteGuards()
    {
        Require(new Clipcat.Models.AppSettings().AutoPasteIntoActiveChatGpt, "Auto-paste default must be enabled");
        Require(ForegroundWindowService.IsChatGptProcess("ChatGPT"), "ChatGPT desktop detection");
        Require(ForegroundWindowService.IsChatGptProcess("chatgpt"), "Case-insensitive desktop detection");
        Require(ForegroundWindowService.ClassifyProcess("mspaint") == TargetApplication.Paint, "Modern Paint process detection");
        Require(ForegroundWindowService.ClassifyProcess("EXPLORER") == TargetApplication.Explorer, "Explorer process detection");
        foreach (var name in new[] { "firefox", "chrome", "msedge", "notepad", "ChatGPT-helper", "codex" })
            Require(!ForegroundWindowService.IsChatGptProcess(name), "Other processes must not receive auto-paste");
        var original = new WindowTarget(100, 10);
        WindowTarget? current = original;
        var busy = false;
        var sent = 0;
        var service = new ForegroundWindowService(() => current, () => busy, () => { sent++; return true; });
        Require(service.TryPaste(service.CaptureTarget()) && sent == 1, "Active ChatGPT must receive one paste");
        Require(!service.TryPaste(null) && sent == 1, "No paste if ChatGPT was inactive on arrival");
        current = null;
        Require(!service.TryPaste(original) && sent == 1, "Switched away from ChatGPT");
        current = new WindowTarget(101, 10);
        Require(!service.TryPaste(original) && sent == 1, "Different ChatGPT window");
        current = new WindowTarget(100, 11);
        Require(!service.TryPaste(original) && sent == 1, "Different foreground process");
        current = original; busy = true;
        Require(!service.TryPaste(original) && sent == 1, "Do not interfere with held keys");
        busy = false;
        var reads = 0;
        service = new ForegroundWindowService(() => ++reads == 1 ? original : null, () => false, () => { sent++; return true; });
        Require(!service.TryPaste(original) && sent == 1, "Focus changed immediately before injection");
        var keys = ForegroundWindowService.CreatePasteInputs();
        Require(keys.Select(input => input.Data.Keyboard.VirtualKey).SequenceEqual(new ushort[] { 0x11, 0x56, 0x56, 0x11 }), "Only Ctrl+V may be injected");
        Require(keys.Select(input => input.Data.Keyboard.Flags).SequenceEqual(new uint[] { 0, 0, 2, 2 }), "Key press/release balance");
        Require(Marshal.SizeOf<ForegroundWindowService.Input>() == (Environment.Is64BitProcess ? 40 : 28), "Windows INPUT struct layout");
        current = new WindowTarget(200, 20, TargetApplication.Paint);
        service = new ForegroundWindowService(() => current, () => false, () => { sent++; return true; });
        Require(service.TryPaste(current) && sent == 2, "Active Paint must receive one paste");
        current = new WindowTarget(300, 30, TargetApplication.Explorer);
        Require(!service.TryPaste(current) && sent == 2, "Explorer must never receive Ctrl+V");
        Console.WriteLine("PASS: ChatGPT process, foreground switch, held-key and Ctrl+V-only guards");
    }

    private static void VerifyImageSaving()
    {
        Require(new Clipcat.Models.AppSettings().AutoPasteIntoActivePaint, "Paint default");
        Require(new Clipcat.Models.AppSettings().SaveIntoActiveExplorerFolder, "Explorer default");
        Require(!ExplorerFolderService.IsUsableFolder("::{20D04FE0-3AEA-1069-A2D8-08002B30309D}"), "Virtual folder must be rejected");
        Require(!ExplorerFolderService.IsUsableFolder("relative-path"), "Relative path must be rejected");
        var folder = Path.Combine(Path.GetTempPath(), "Clipcat-FileTests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        var files = new List<string>();
        try
        {
            var formats = new (byte[] Bytes, string Extension)[]
            {
                (new byte[] { 0xFF, 0xD8, 0xFF, 1 }, ".jpg"),
                (new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1 }, ".png"),
                ("GIF89a-test"u8.ToArray(), ".gif"), ("BM-test"u8.ToArray(), ".bmp"),
                ("RIFF0000WEBP-test"u8.ToArray(), ".webp")
            };
            foreach (var format in formats)
            {
                for (var index = 0; index < 2; index++)
                {
                    var path = ImageFileService.SaveOriginal(format.Bytes, folder);
                    files.Add(path);
                    Require(Path.GetExtension(path) == format.Extension, "Saved extension mismatch");
                    Require(File.ReadAllBytes(path).SequenceEqual(format.Bytes), "Original image bytes changed");
                }
            }
            Require(files.Distinct(StringComparer.OrdinalIgnoreCase).Count() == files.Count, "File overwrite or name collision");
            Require(Directory.GetFiles(folder).Length == files.Count, "Unexpected files");
            var missing = Path.Combine(folder, "must-not-be-created");
            try { ImageFileService.SaveOriginal(formats[0].Bytes, missing); throw new Exception("Missing folder accepted"); }
            catch (DirectoryNotFoundException) { Require(!Directory.Exists(missing), "Unavailable folder was created"); }
            Console.WriteLine("PASS: Explorer filesystem paths, original image formats, unique names and unavailable-folder handling");
        }
        finally
        {
            foreach (var file in files) File.Delete(file);
            Directory.Delete(folder);
        }
    }

    private static byte[] TestPng()
    {
        var bitmap = BitmapSource.Create(2, 2, 96, 96, PixelFormats.Bgra32, null,
            new byte[] { 0, 0, 255, 255, 0, 255, 0, 255, 255, 0, 0, 255, 255, 255, 255, 255 }, 8);
        var encoder = new PngBitmapEncoder(); encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using var buffer = new MemoryStream(); encoder.Save(buffer); return buffer.ToArray();
    }

    private static void SendInstalled(byte[] bytes)
    {
        Require(PairingIdentityService.TryLoadKey(out var key), "Pairing identity unavailable");
        using var client = new TcpClient(); client.Connect(NetworkHelpers.GetActiveLocalIPv4(), SettingsService.Load().Port);
        Send(client, bytes, key).GetAwaiter().GetResult();
    }

    private static void VerifyExplorerInstalled(string expectedFolder)
    {
        var foreground = new ForegroundWindowService();
        var target = foreground.CaptureTarget() ?? throw new Exception("No foreground target");
        Require(target.Application == TargetApplication.Explorer, "Explorer is not foreground");
        var explorer = new ExplorerFolderService(foreground);
        var folder = explorer.CaptureFolder(target) ?? throw new Exception("No active filesystem folder");
        Require(string.Equals(Path.GetFullPath(expectedFolder), folder.Path, StringComparison.OrdinalIgnoreCase), "Unexpected Explorer folder");
        var before = Directory.GetFiles(folder.Path).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var originalClipboard = Clipboard.GetDataObject();
        string? saved = null;
        try
        {
            var image = TestPng(); SendInstalled(image);
            for (var attempt = 0; attempt < 30; attempt++)
            {
                Thread.Sleep(100);
                saved = Directory.GetFiles(folder.Path, "Clipcat_*.png").SingleOrDefault(path => !before.Contains(path));
                if (saved is not null) break;
            }
            Require(saved is not null && File.ReadAllBytes(saved).SequenceEqual(image), "No original PNG saved in active Explorer folder");
            Console.WriteLine($"PASS: installed receiver saved original PNG in active Explorer tab: {folder.Path}");
        }
        finally
        {
            if (saved is not null && File.Exists(saved)) File.Delete(saved);
            if (originalClipboard is not null) Clipboard.SetDataObject(originalClipboard, true); else Clipboard.Clear();
        }
    }

    private static void VerifyPaintInstalled(string testFile)
    {
        var target = new ForegroundWindowService().CaptureTarget();
        Require(target?.Application == TargetApplication.Paint, "Paint is not foreground");
        var originalClipboard = Clipboard.GetDataObject();
        try
        {
            SendInstalled(TestPng()); Thread.Sleep(1500);
            var root = System.Windows.Automation.AutomationElement.FromHandle(target!.Value.Window);
            var save = root.FindFirst(System.Windows.Automation.TreeScope.Descendants,
                new System.Windows.Automation.AndCondition(
                    new System.Windows.Automation.PropertyCondition(System.Windows.Automation.AutomationElement.ControlTypeProperty, System.Windows.Automation.ControlType.Button),
                    new System.Windows.Automation.OrCondition(
                        new System.Windows.Automation.PropertyCondition(System.Windows.Automation.AutomationElement.NameProperty, "Zapisz"),
                        new System.Windows.Automation.PropertyCondition(System.Windows.Automation.AutomationElement.NameProperty, "Save"))))
                ?? throw new Exception("Test Paint Save button not found");
            ((System.Windows.Automation.InvokePattern)save.GetCurrentPattern(System.Windows.Automation.InvokePattern.Pattern)).Invoke();
            Thread.Sleep(800);
            using var savedStream = new FileStream(testFile, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            var image = BitmapDecoder.Create(savedStream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad).Frames[0];
            Require(image.PixelWidth >= 2 && image.PixelHeight >= 2, "Invalid Paint canvas size");
            var crop = new CroppedBitmap(image, new Int32Rect(0, 0, 2, 2));
            var converted = new FormatConvertedBitmap(crop, PixelFormats.Bgra32, null, 0);
            var pixels = new byte[16]; converted.CopyPixels(pixels, 8, 0);
            Require(pixels.SequenceEqual(new byte[] { 0, 0, 255, 255, 0, 255, 0, 255, 255, 0, 0, 255, 255, 255, 255, 255 }), "Paint canvas does not contain pasted image pixels");
            Console.WriteLine($"PASS: actual Paint canvas contains received image pixels (canvas {image.PixelWidth}x{image.PixelHeight})");
        }
        finally
        {
            if (originalClipboard is not null) Clipboard.SetDataObject(originalClipboard, true); else Clipboard.Clear();
        }
    }


    [DllImport("user32.dll")] private static extern nint GetForegroundWindow();

    private static async Task Send(TcpClient client, byte[] plain, byte[] key)
    {
        var encrypted = AesGcmCrypto.Encrypt(plain, key, out var nonce);
        var header = new byte[4]; BinaryPrimitives.WriteInt32BigEndian(header, encrypted.Length);
        await client.GetStream().WriteAsync(header);
        await client.GetStream().WriteAsync(nonce);
        await client.GetStream().WriteAsync(encrypted);
    }

    private static IEnumerable<T[]> Permute<T>(T[] values)
    {
        if (values.Length == 0) { yield return Array.Empty<T>(); yield break; }
        for (var i = 0; i < values.Length; i++)
            foreach (var remainder in Permute(values.Where((_, index) => index != i).ToArray()))
                yield return new[] { values[i] }.Concat(remainder).ToArray();
    }

    private static void Require(bool condition, string message) { if (!condition) throw new Exception(message); }
}
