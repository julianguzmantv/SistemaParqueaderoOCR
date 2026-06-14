using System.IO;
using System.Threading.Tasks;

namespace Parqueadero.Services.OCR;

public class FileSystemImageStorage : IImageStorage
{
    private readonly string _wwwroot;

    public FileSystemImageStorage()
    {
        _wwwroot = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");
    }

    public Task<Stream?> OpenReadAsync(string path)
    {
        if (string.IsNullOrEmpty(path)) return Task.FromResult<Stream?>(null);

        var fullPath = Path.Combine(_wwwroot, path.TrimStart('/', '\\'));
        if (!File.Exists(fullPath)) return Task.FromResult<Stream?>(null);

        // Return a FileStream (async read supported)
        var fs = new FileStream(fullPath, FileMode.Open, FileAccess.Read, FileShare.Read, 4096, useAsync: true);
        return Task.FromResult<Stream?>(fs);
    }
}
