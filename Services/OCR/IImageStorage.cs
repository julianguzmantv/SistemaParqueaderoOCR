using System.IO;
using System.Threading.Tasks;

namespace Parqueadero.Services.OCR;

public interface IImageStorage
{
    /// <summary>
    /// Open a read stream for the given image identifier/path.
    /// For FileSystem mode this is a relative path under wwwroot.
    /// For Database mode this might resolve from an OcrJob or other blob store.
    /// Returns null if the image cannot be found.
    /// </summary>
    Task<Stream?> OpenReadAsync(string path);
}
