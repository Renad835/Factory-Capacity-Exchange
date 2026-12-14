namespace factorycapacityexchange.Services
{
    public interface ILocalFileStorage
    {
        Task<string> SaveAsync(Stream content, string extension, CancellationToken cancellationToken);

        Task<Stream?> OpenReadAsync(string relativePath, CancellationToken cancellationToken);

        Task DeleteIfExistsAsync(string relativePath, CancellationToken cancellationToken);
    }
}
