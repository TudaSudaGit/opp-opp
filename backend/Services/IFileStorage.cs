namespace bugtracker.Services;

public interface IFileStorage
{
    Task<string> SaveAsync(string folder, Stream content, string extension, CancellationToken cancellationToken);

    Stream? Open(string folder, string key);

    void Delete(string folder, string key);
}