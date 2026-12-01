using Microsoft.Extensions.Options;
using University_Application.DTO;
using University_Application.Interfaces.Iservice;
using University_Infrastructure.Options;

namespace University_Infrastructure.Services
{
    public sealed class FileStorageService(
        IOptions<StorageOptions> storageOptions)
        : IFileStorageService
    {
        private readonly string _rootPath = Path.TrimEndingDirectorySeparator(
            Path.GetFullPath(storageOptions.Value.RootPath));

        public async Task<string> SaveAsync(
            FileUpload file,
            string folder,
            CancellationToken ct)
        {
            string extension = Path.GetExtension(file.FileName).ToLowerInvariant();

            string relativePath = $"{folder}/{Guid.NewGuid():N}{extension}";

            string? fullPath = ResolvePath(relativePath);

            if (fullPath is null)
            {
                throw new InvalidOperationException("Invalid storage path.");
            }

            Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);

            await using var target = new FileStream(
                fullPath,
                FileMode.CreateNew,
                FileAccess.Write);

            await file.Content.CopyToAsync(target, ct);

            return relativePath;
        }

        public Stream? OpenRead(string relativePath)
        {
            string? fullPath = ResolvePath(relativePath);

            if (fullPath is null || !File.Exists(fullPath))
            {
                return null;
            }

            return new FileStream(
                fullPath,
                FileMode.Open,
                FileAccess.Read,
                FileShare.Read);
        }

        public void Delete(string relativePath)
        {
            string? fullPath = ResolvePath(relativePath);

            if (fullPath is null || !File.Exists(fullPath))
            {
                return;
            }

            try
            {
                File.Delete(fullPath);
            }
            catch (IOException)
            {
                // The database record is already gone; a locked file is not fatal.
            }
        }

        private string? ResolvePath(string relativePath)
        {
            string fullPath = Path.GetFullPath(
                Path.Combine(_rootPath, relativePath));

            return fullPath.StartsWith(
                _rootPath + Path.DirectorySeparatorChar,
                StringComparison.Ordinal)
                ? fullPath
                : null;
        }
    }
}
