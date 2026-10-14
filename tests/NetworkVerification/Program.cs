using System.Buffers.Binary;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Windows;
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
            if (args.Contains("--installed")) { VerifyInstalled(); return 0; }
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

    private static void VerifyInstalled()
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
        try
        {
            using var client = new TcpClient();
            client.Connect(NetworkHelpers.GetActiveLocalIPv4(), settings.Port);
            Send(client, image.ToArray(), key).GetAwaiter().GetResult();
            BitmapSource? received = null;
            var expectedPixels = new byte[16]; bitmap.CopyPixels(expectedPixels, 8, 0);
            for (var i = 0; i < 30; i++)
            {
                Thread.Sleep(100);
                received = Clipboard.GetImage();
                if (received is null || received.PixelWidth != 2 || received.PixelHeight != 2) continue;
                var converted = new FormatConvertedBitmap(received, PixelFormats.Bgra32, null, 0);
                var actual = new byte[16]; converted.CopyPixels(actual, 8, 0);
                if (actual.SequenceEqual(expectedPixels))
                {
                    Console.WriteLine("PASS: running installed app decrypted PNG and copied matching image pixels to Windows clipboard");
                    return;
                }
            }
            throw new Exception("No matching image in Windows clipboard");
        }
        finally
        {
            if (originalClipboard is not null) Clipboard.SetDataObject(originalClipboard, true);
            else Clipboard.Clear();
        }
    }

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
