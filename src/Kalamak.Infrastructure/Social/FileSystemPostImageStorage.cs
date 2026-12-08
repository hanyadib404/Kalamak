using Kalamak.Application.Social;

namespace Kalamak.Infrastructure.Social;

public sealed class FileSystemPostImageStorage : IPostImageStorage
{
    private const int MaxImageSizeBytes = 5 * 1024 * 1024;
    private const string StoragePrefix = "/api/v1/uploads/posts/";
    private readonly string _directory;

    public FileSystemPostImageStorage(string directory) => _directory = directory;

    public async Task<string> SaveAsync(
        byte[] content, string contentType, CancellationToken cancellationToken = default)
    {
        if (content.Length == 0 || content.Length > MaxImageSizeBytes)
            throw new ArgumentException("INVALID_POST_IMAGE_SIZE");

        var extension = contentType.ToLowerInvariant() switch
        {
            "image/jpeg" when IsJpeg(content) => ".jpg",
            "image/png" when IsPng(content) => ".png",
            "image/webp" when IsWebp(content) => ".webp",
            _ => throw new ArgumentException("UNSUPPORTED_POST_IMAGE")
        };

        Directory.CreateDirectory(_directory);
        var fileName = $"{Guid.NewGuid():N}{extension}";
        var filePath = Path.Combine(_directory, fileName);
        await File.WriteAllBytesAsync(filePath, content, cancellationToken);
        return $"{StoragePrefix}{fileName}";
    }

    public Task DeleteAsync(string storageKey, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!storageKey.StartsWith(StoragePrefix, StringComparison.Ordinal))
            throw new ArgumentException("INVALID_POST_IMAGE_KEY");

        var fileName = storageKey[StoragePrefix.Length..];
        if (Path.GetFileName(fileName) != fileName)
            throw new ArgumentException("INVALID_POST_IMAGE_KEY");

        var filePath = Path.Combine(_directory, fileName);
        if (File.Exists(filePath))
            File.Delete(filePath);
        return Task.CompletedTask;
    }

    private static bool IsWebp(byte[] content)
        => content.Length >= 12 &&
           content.AsSpan(0, 4).SequenceEqual("RIFF"u8) &&
           content.AsSpan(8, 4).SequenceEqual("WEBP"u8);

    private static bool IsJpeg(byte[] content)
        => content.Length >= 3 && content[0] == 0xFF && content[1] == 0xD8 && content[2] == 0xFF;

    private static bool IsPng(byte[] content)
        => content.Length >= 8 &&
           content.AsSpan(0, 8).SequenceEqual(
               new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A });
}
