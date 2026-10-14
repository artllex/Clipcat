using System.IO;

namespace Clipcat.Services;

public static class ImageFileService
{
    public static string SaveOriginal(byte[] bytes, string folder)
    {
        if (!ExplorerFolderService.IsUsableFolder(folder)) throw new DirectoryNotFoundException("The selected Explorer folder is no longer available.");
        var extension = GetExtension(bytes);
        var path = Path.Combine(folder, $"Clipcat_{DateTime.Now:yyyy-MM-dd_HH-mm-ss_fff}_{Guid.NewGuid():N}{extension}");
        var created = false;
        try
        {
            using var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
            created = true;
            stream.Write(bytes);
            return path;
        }
        catch
        {
            if (created) { try { File.Delete(path); } catch (IOException) { } catch (UnauthorizedAccessException) { } }
            throw;
        }
    }

    internal static string GetExtension(ReadOnlySpan<byte> bytes)
    {
        if (bytes.StartsWith(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A })) return ".png";
        if (bytes.StartsWith(new byte[] { 0xFF, 0xD8, 0xFF })) return ".jpg";
        if (bytes.StartsWith("GIF87a"u8) || bytes.StartsWith("GIF89a"u8)) return ".gif";
        if (bytes.StartsWith("BM"u8)) return ".bmp";
        if (bytes.StartsWith(new byte[] { 0x49, 0x49, 0x2A, 0 }) || bytes.StartsWith(new byte[] { 0x4D, 0x4D, 0, 0x2A })) return ".tif";
        if (bytes.Length >= 12 && bytes[..4].SequenceEqual("RIFF"u8) && bytes.Slice(8, 4).SequenceEqual("WEBP"u8)) return ".webp";
        throw new InvalidDataException("Unsupported image format for automatic file saving.");
    }
}
