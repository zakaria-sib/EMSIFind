namespace EmsiFind.Services;

/// <summary>
/// Stores item photos in wwwroot/uploads. A file is accepted only if its extension, its declared
/// content type AND its first bytes (magic number) all agree, so a renamed file is refused.
/// </summary>
public class ImageStorageService(IWebHostEnvironment environment, ILogger<ImageStorageService> logger)
    : IImageStorageService
{
    public const long MaxBytes = 5 * 1024 * 1024; // 5 MB
    public const string UploadFolder = "uploads";

    /// <summary>Allowed formats: extension -> (expected content type, saved extension, signature check).</summary>
    private static readonly Dictionary<string, ImageFormat> Formats = new(StringComparer.OrdinalIgnoreCase)
    {
        [".jpg"] = ImageFormat.Jpeg,
        [".jpeg"] = ImageFormat.Jpeg,
        [".png"] = ImageFormat.Png,
        [".webp"] = ImageFormat.Webp
    };

    private string UploadRoot => Path.GetFullPath(Path.Combine(environment.WebRootPath, UploadFolder));

    public async Task<ServiceResult<string>> SaveAsync(IFormFile file, CancellationToken cancellationToken = default)
    {
        if (file.Length == 0)
        {
            return ServiceResult<string>.Fail("La photo est vide.");
        }
        if (file.Length > MaxBytes)
        {
            return ServiceResult<string>.Fail("La photo ne doit pas dépasser 5 Mo.");
        }

        var extension = Path.GetExtension(file.FileName);
        if (!Formats.TryGetValue(extension, out var format))
        {
            return ServiceResult<string>.Fail("Format de photo non accepté : utilisez JPG, PNG ou WEBP.");
        }
        if (!string.Equals(file.ContentType, format.ContentType, StringComparison.OrdinalIgnoreCase))
        {
            return ServiceResult<string>.Fail("Le type du fichier ne correspond pas à une image JPG, PNG ou WEBP.");
        }

        // Check the real content: the first bytes must match the announced format.
        var header = new byte[12];
        int read;
        await using (var input = file.OpenReadStream())
        {
            read = await input.ReadAtLeastAsync(header, header.Length, throwOnEndOfStream: false, cancellationToken);
        }
        if (!format.HasSignature(header.AsSpan(0, read)))
        {
            return ServiceResult<string>.Fail("Le contenu du fichier n'est pas une image valide.");
        }

        // Never reuse the user's file name.
        Directory.CreateDirectory(UploadRoot);
        var fileName = $"{Guid.NewGuid():N}{format.SavedExtension}";
        var fullPath = Path.Combine(UploadRoot, fileName);

        await using (var output = new FileStream(fullPath, FileMode.CreateNew, FileAccess.Write))
        await using (var input = file.OpenReadStream())
        {
            await input.CopyToAsync(output, cancellationToken);
        }

        return ServiceResult<string>.Ok($"{UploadFolder}/{fileName}");
    }

    public void Delete(string? relativePath)
    {
        if (string.IsNullOrWhiteSpace(relativePath))
        {
            return;
        }

        // Resolve the path, then refuse anything that is not strictly inside wwwroot/uploads
        // (protects against "../", absolute paths, etc.).
        var fullPath = Path.GetFullPath(Path.Combine(environment.WebRootPath, relativePath));
        var root = UploadRoot + Path.DirectorySeparatorChar;
        if (!fullPath.StartsWith(root, StringComparison.OrdinalIgnoreCase))
        {
            logger.LogWarning("Refused to delete a file outside the upload folder: {Path}", relativePath);
            return;
        }

        try
        {
            if (File.Exists(fullPath))
            {
                File.Delete(fullPath);
            }
        }
        catch (IOException ex)
        {
            // A missing or locked photo must not break the user's action.
            logger.LogWarning(ex, "Could not delete photo {Path}", relativePath);
        }
        catch (UnauthorizedAccessException ex)
        {
            logger.LogWarning(ex, "Could not delete photo {Path}", relativePath);
        }
    }

    private sealed record ImageFormat(string ContentType, string SavedExtension, Func<ReadOnlySpan<byte>, bool> Check)
    {
        public bool HasSignature(ReadOnlySpan<byte> header) => Check(header);

        // JPEG: FF D8 FF
        public static readonly ImageFormat Jpeg = new("image/jpeg", ".jpg",
            h => h.Length >= 3 && h[0] == 0xFF && h[1] == 0xD8 && h[2] == 0xFF);

        // PNG: 89 50 4E 47 0D 0A 1A 0A
        public static readonly ImageFormat Png = new("image/png", ".png",
            h => h.Length >= 8 && h[..8].SequenceEqual(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }));

        // WEBP: "RIFF" ???? "WEBP"
        public static readonly ImageFormat Webp = new("image/webp", ".webp",
            h => h.Length >= 12 && h[..4].SequenceEqual("RIFF"u8) && h[8..12].SequenceEqual("WEBP"u8));
    }
}
