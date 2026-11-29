using HydrantManager.Application.Common.Interfaces;
using Microsoft.Extensions.Options;

namespace HydrantManager.Infrastructure.Storage;

public sealed class LocalFileStorageService(IOptions<LocalFileStorageOptions> options) : IFileStorageService
{
    private readonly string _rootDirectory = Path.GetFullPath(options.Value.RootPath);

    public async Task<string> SaveAsync(
        Stream content,
        string originalFileName,
        string contentType,
        string subDirectory,
        CancellationToken cancellationToken = default)
    {
        var sanitizedSubDir = SanitizeSegment(subDirectory);
        var extension = Path.GetExtension(originalFileName);
        var safeFileName = $"{Guid.NewGuid():N}{extension}";

        var targetDirectory = Path.GetFullPath(Path.Combine(_rootDirectory, sanitizedSubDir));
        EnsureInsideRoot(targetDirectory);
        Directory.CreateDirectory(targetDirectory);

        var targetPath = Path.GetFullPath(Path.Combine(targetDirectory, safeFileName));
        EnsureInsideRoot(targetPath);

        await using var fileStream = new FileStream(targetPath, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, useAsync: true);
        await content.CopyToAsync(fileStream, cancellationToken);

        return Path.Combine(sanitizedSubDir, safeFileName).Replace('\\', '/');
    }

    public Task<Stream?> OpenReadAsync(string storageKey, CancellationToken cancellationToken = default)
    {
        var fullPath = ResolveSafePath(storageKey);
        if (!File.Exists(fullPath))
        {
            return Task.FromResult<Stream?>(null);
        }

        Stream stream = new FileStream(fullPath, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, useAsync: true);
        return Task.FromResult<Stream?>(stream);
    }

    public Task DeleteAsync(string storageKey, CancellationToken cancellationToken = default)
    {
        var fullPath = ResolveSafePath(storageKey);
        if (File.Exists(fullPath))
        {
            File.Delete(fullPath);
        }

        return Task.CompletedTask;
    }

    private string ResolveSafePath(string storageKey)
    {
        var normalized = storageKey.Replace('/', Path.DirectorySeparatorChar);
        var fullPath = Path.GetFullPath(Path.Combine(_rootDirectory, normalized));
        EnsureInsideRoot(fullPath);
        return fullPath;
    }

    private void EnsureInsideRoot(string fullPath)
    {
        var rootWithSep = _rootDirectory.EndsWith(Path.DirectorySeparatorChar)
            ? _rootDirectory
            : _rootDirectory + Path.DirectorySeparatorChar;

        if (!fullPath.StartsWith(rootWithSep, StringComparison.OrdinalIgnoreCase)
            && !string.Equals(fullPath, _rootDirectory, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("Resolved storage path escapes the configured root directory.");
        }
    }

    private static string SanitizeSegment(string segment)
    {
        var clean = new string(segment.Where(c => char.IsLetterOrDigit(c) || c is '-' or '_').ToArray());
        return string.IsNullOrWhiteSpace(clean) ? "general" : clean;
    }
}
