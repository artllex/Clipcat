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
            if (args.Contains("--installed")) { VerifyInstalled(args.Contains("--expect-paste")); return 0; }
            VerifyAutoPasteGuards();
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
        Require(ChatGptAutoPasteService.IsChatGptProcess("ChatGPT"), "ChatGPT desktop detection");
        Require(ChatGptAutoPasteService.IsChatGptProcess("chatgpt"), "Case-insensitive desktop detection");
        foreach (var name in new[] { "firefox", "chrome", "msedge", "notepad", "ChatGPT-helper", "codex" })
            Require(!ChatGptAutoPasteService.IsChatGptProcess(name), "Other processes must not receive auto-paste");
        var original = new PasteTarget(100, 10);
        PasteTarget? current = original;
        var busy = false;
        var sent = 0;
        var service = new ChatGptAutoPasteService(() => current, () => busy, () => { sent++; return true; });
        Require(service.TryPaste(service.CaptureTarget()) && sent == 1, "Active ChatGPT must receive one paste");
        Require(!service.TryPaste(null) && sent == 1, "No paste if ChatGPT was inactive on arrival");
        current = null;
        Require(!service.TryPaste(original) && sent == 1, "Switched away from ChatGPT");
        current = new PasteTarget(101, 10);
        Require(!service.TryPaste(original) && sent == 1, "Different ChatGPT window");
        current = new PasteTarget(100, 11);
        Require(!service.TryPaste(original) && sent == 1, "Different foreground process");
        current = original; busy = true;
        Require(!service.TryPaste(original) && sent == 1, "Do not interfere with held keys");
        busy = false;
        var reads = 0;
        service = new ChatGptAutoPasteService(() => ++reads == 1 ? original : null, () => false, () => { sent++; return true; });
        Require(!service.TryPaste(original) && sent == 1, "Focus changed immediately before injection");
        var keys = ChatGptAutoPasteService.CreatePasteInputs();
        Require(keys.Select(input => input.Data.Keyboard.VirtualKey).SequenceEqual(new ushort[] { 0x11, 0x56, 0x56, 0x11 }), "Only Ctrl+V may be injected");
        Require(keys.Select(input => input.Data.Keyboard.Flags).SequenceEqual(new uint[] { 0, 0, 2, 2 }), "Key press/release balance");
        Require(Marshal.SizeOf<ChatGptAutoPasteService.Input>() == (Environment.Is64BitProcess ? 40 : 28), "Windows INPUT struct layout");
        Console.WriteLine("PASS: ChatGPT process, foreground switch, held-key and Ctrl+V-only guards");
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
