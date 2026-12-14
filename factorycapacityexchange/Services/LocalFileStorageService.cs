using factorycapacityexchange.Options;
using Microsoft.Extensions.Options;

namespace factorycapacityexchange.Services
{
    public sealed class LocalFileStorageService : ILocalFileStorage
    {
        private const long MaximumPermittedSize = 10 * 1024 * 1024;
        private readonly string _storageRoot;
        private readonly long _maxFileSizeBytes;

        public LocalFileStorageService(
            IOptions<LocalFileStorageOptions> options,
            IWebHostEnvironment environment)
        {
            var storagePath = options.Value.StoragePath;
            _maxFileSizeBytes = options.Value.MaxFileSizeBytes;

            if (string.IsNullOrWhiteSpace(storagePath))
            {
                throw new InvalidOperationException("FileStorage:StoragePath must be configured.");
            }

            if (_maxFileSizeBytes <= 0 || _maxFileSizeBytes > MaximumPermittedSize)
            {
                throw new InvalidOperationException(
                    "FileStorage:MaxFileSizeBytes must be between 1 byte and 10 MB.");
            }

            _storageRoot = Path.GetFullPath(Path.IsPathRooted(storagePath)
                ? storagePath
                : Path.Combine(environment.ContentRootPath, storagePath));

            var webRoot = Path.GetFullPath(environment.WebRootPath ?? Path.Combine(environment.ContentRootPath, "wwwroot"));
            var webRootWithSeparator = Path.EndsInDirectorySeparator(webRoot)
                ? webRoot
                : webRoot + Path.DirectorySeparatorChar;

            if (_storageRoot.Equals(webRoot, StringComparison.OrdinalIgnoreCase) ||
                _storageRoot.StartsWith(webRootWithSeparator, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("Request file storage must be outside wwwroot.");
            }
        }

        public async Task<string> SaveAsync(
            Stream content,
            string extension,
            CancellationToken cancellationToken)
        {
            Directory.CreateDirectory(_storageRoot);

            var storedFileName = $"{Guid.NewGuid():N}{extension.ToLowerInvariant()}";
            var absolutePath = ResolvePath(storedFileName);

            await using var destination = new FileStream(
                absolutePath,
                FileMode.CreateNew,
                FileAccess.Write,
                FileShare.None,
                bufferSize: 81920,
                useAsync: true);

            var buffer = new byte[81920];
            long totalBytes = 0;

            try
            {
                int bytesRead;
                while ((bytesRead = await content.ReadAsync(buffer, cancellationToken)) > 0)
                {
                    totalBytes += bytesRead;
                    if (totalBytes > _maxFileSizeBytes)
                    {
                        throw new FileTooLargeException();
                    }

                    await destination.WriteAsync(buffer.AsMemory(0, bytesRead), cancellationToken);
                }

                await destination.FlushAsync(cancellationToken);
                return storedFileName;
            }
            catch
            {
                await destination.DisposeAsync();
                File.Delete(absolutePath);
                throw;
            }
        }

        public Task<Stream?> OpenReadAsync(string relativePath, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var absolutePath = ResolvePath(relativePath);

            try
            {
                Stream stream = new FileStream(
                    absolutePath,
                    FileMode.Open,
                    FileAccess.Read,
                    FileShare.Read,
                    bufferSize: 81920,
                    useAsync: true);
                return Task.FromResult<Stream?>(stream);
            }
            catch (FileNotFoundException)
            {
                return Task.FromResult<Stream?>(null);
            }
            catch (DirectoryNotFoundException)
            {
                return Task.FromResult<Stream?>(null);
            }
        }

        public Task DeleteIfExistsAsync(string relativePath, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            File.Delete(ResolvePath(relativePath));
            return Task.CompletedTask;
        }

        private string ResolvePath(string relativePath)
        {
            if (string.IsNullOrWhiteSpace(relativePath) || Path.IsPathRooted(relativePath))
            {
                throw new InvalidOperationException("The stored file path is invalid.");
            }

            var absolutePath = Path.GetFullPath(Path.Combine(_storageRoot, relativePath));
            var rootWithSeparator = Path.EndsInDirectorySeparator(_storageRoot)
                ? _storageRoot
                : _storageRoot + Path.DirectorySeparatorChar;

            if (!absolutePath.StartsWith(rootWithSeparator, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("The stored file path is outside the private storage folder.");
            }

            return absolutePath;
        }
    }

    public sealed class FileTooLargeException : Exception
    {
    }
}
