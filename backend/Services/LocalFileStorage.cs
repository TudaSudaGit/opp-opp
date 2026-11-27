using bugtracker.Settings;
using Microsoft.Extensions.Options;

namespace bugtracker.Services;

public sealed class LocalFileStorage : IFileStorage
{
    private readonly string _rootPath;

    public LocalFileStorage(IOptions<StorageOptions> options)
    {
        _rootPath = Path.GetFullPath(options.Value.RootPath);
    }

    public async Task<string> SaveAsync(
        string folder,
        Stream content,
        string extension,
        CancellationToken cancellationToken)
    {
        var directory = Path.Combine(_rootPath, folder);
        Directory.CreateDirectory(directory);

        var key = $"{Guid.NewGuid():N}{extension}";
        var path = Path.Combine(directory, key);

        await using var target = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        await content.CopyToAsync(target, cancellationToken);

        return key;
    }

    public Stream? Open(string folder, string key)
    {
        var path = BuildPath(folder, key);

        if (path is null || !File.Exists(path))
        {
            return null;
        }

        return new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
    }

    public void Delete(string folder, string key)
    {
        var path = BuildPath(folder, key);

        if (path is not null && File.Exists(path))
        {
            File.Delete(path);
        }
    }

    private string? BuildPath(string folder, string key)
    {
        if (key != Path.GetFileName(key))
        {
            return null;
        }

        return Path.Combine(_rootPath, folder, key);
    }
}