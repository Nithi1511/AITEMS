using AITEMS.Domain.Common;

namespace AITEMS.Web.Services;

public interface IProfilePhotoStore
{
    /// <summary>Checks and saves an uploaded photo; returns its site-relative path.</summary>
    Task<string> SaveAsync(Guid employeeId, IFormFile file, CancellationToken cancellationToken = default);

    /// <summary>Removes a photo saved earlier. Paths outside the photo folder are ignored.</summary>
    void Delete(string? photoPath);
}

/// <summary>Keeps profile photos as files under wwwroot/uploads/profile.</summary>
public class ProfilePhotoStore(IWebHostEnvironment environment) : IProfilePhotoStore
{
    public const long MaxBytes = 2 * 1024 * 1024;
    private const string Folder = "uploads/profile";

    public async Task<string> SaveAsync(Guid employeeId, IFormFile file, CancellationToken cancellationToken = default)
    {
        if (file.Length == 0) throw new DomainException("Choose a photo to upload.");
        if (file.Length > MaxBytes) throw new DomainException("The photo must be 2 MB or smaller.");

        await using var stream = file.OpenReadStream();
        var header = new byte[12];
        var read = await stream.ReadAsync(header, cancellationToken);
        var extension = DetectImageExtension(header.AsSpan(0, read))
            ?? throw new DomainException("The photo must be a JPG, PNG or WebP image.");
        stream.Position = 0;

        var directory = Path.Combine(environment.WebRootPath, Folder);
        Directory.CreateDirectory(directory);
        // The name comes from us, never from the uploaded file name.
        var fileName = $"{employeeId:N}-{DateTime.UtcNow.Ticks}{extension}";
        await using var target = File.Create(Path.Combine(directory, fileName));
        await stream.CopyToAsync(target, cancellationToken);
        return $"/{Folder}/{fileName}";
    }

    public void Delete(string? photoPath)
    {
        if (string.IsNullOrEmpty(photoPath) || !photoPath.StartsWith($"/{Folder}/", StringComparison.Ordinal)) return;
        var file = Path.Combine(environment.WebRootPath, Folder, Path.GetFileName(photoPath));
        if (File.Exists(file)) File.Delete(file);
    }

    /// <summary>Recognises the image by its first bytes, not by its file name.</summary>
    private static string? DetectImageExtension(ReadOnlySpan<byte> header)
    {
        if (header.StartsWith<byte>([0xFF, 0xD8, 0xFF])) return ".jpg";
        if (header.StartsWith<byte>([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A])) return ".png";
        if (header.Length >= 12 && header[..4].SequenceEqual("RIFF"u8) && header.Slice(8, 4).SequenceEqual("WEBP"u8)) return ".webp";
        return null;
    }
}
