namespace EmsiFind.Services;

public interface IImageStorageService
{
    /// <summary>
    /// Validates the uploaded photo (extension, content type, file signature, max 5 MB) and saves it
    /// under wwwroot/uploads with a new GUID name. On success, Value is the relative path
    /// (e.g. "uploads/3f2a....jpg"); otherwise Message is a French error.
    /// </summary>
    Task<ServiceResult<string>> SaveAsync(IFormFile file, CancellationToken cancellationToken = default);

    /// <summary>
    /// Deletes a previously saved photo. Does nothing for null, unknown paths, or any path
    /// that resolves outside wwwroot/uploads.
    /// </summary>
    void Delete(string? relativePath);
}
