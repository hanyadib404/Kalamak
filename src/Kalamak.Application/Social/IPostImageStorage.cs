namespace Kalamak.Application.Social;

public interface IPostImageStorage
{
    Task<string> SaveAsync(
        byte[] content, string contentType, CancellationToken cancellationToken = default);

    Task DeleteAsync(string storageKey, CancellationToken cancellationToken = default);
}
