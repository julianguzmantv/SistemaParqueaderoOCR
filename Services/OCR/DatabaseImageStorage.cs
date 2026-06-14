using System.IO;
using Microsoft.EntityFrameworkCore;
using Parqueadero.Models;
using Microsoft.Extensions.Logging;

namespace Parqueadero.Services.OCR;

/// <summary>
/// Image storage implementation that reads/writes images from the database using repositories/DbContext.
/// This implementation streams bytes to avoid holding extra copies when possible.
/// </summary>
public class DatabaseImageStorage : IImageStorage
{
    private readonly ApplicationDbContext _db;
    private readonly ILogger<DatabaseImageStorage> _logger;

    public DatabaseImageStorage(ApplicationDbContext db, ILogger<DatabaseImageStorage> logger)
    {
        _db = db;
        _logger = logger;
    }

    /// <summary>
    /// Open a read stream for the given image identifier or path. Expected usage:
    /// - For original images referenced by OcrJob, pass an identifier like "ocrjob/{id}".
    /// - For filtered images, pass "filtered/{id}".
    /// </summary>
    public async Task<Stream?> OpenReadAsync(string path)
    {
        try
        {
            if (path.StartsWith("ocrjob/", StringComparison.OrdinalIgnoreCase))
            {
                var idPart = path.Substring("ocrjob/".Length);
                if (!int.TryParse(idPart, out var id)) return null;
                var job = await _db.OcrJobs.AsNoTracking().FirstOrDefaultAsync(j => j.Id == id);
                if (job?.OriginalImageData == null) return null;
                return new MemoryStream(job.OriginalImageData);
            }

            if (path.StartsWith("filtered/", StringComparison.OrdinalIgnoreCase))
            {
                var idPart = path.Substring("filtered/".Length);
                if (!int.TryParse(idPart, out var id)) return null;
                var filtered = await _db.FilteredImages.AsNoTracking().FirstOrDefaultAsync(f => f.Id == id);
                if (filtered?.Data == null) return null;
                return new MemoryStream(filtered.Data);
            }

            _logger.LogWarning("DatabaseImageStorage.OpenReadAsync: unsupported path format {Path}", path);
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error reading image from database for path {Path}", path);
            return null;
        }
    }

    /// <summary>
    /// Save bytes into a filtered image row (creates a new FilteredImage record) and return a path identifier.
    /// Path format returned: "filtered/{id}" so callers can later OpenReadAsync with it.
    /// </summary>
    public async Task<string> SaveFilteredImageAsync(FilteredImage filtered)
    {
        try
        {
            await _db.FilteredImages.AddAsync(filtered);
            await _db.SaveChangesAsync();
            return $"filtered/{filtered.Id}";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error saving filtered image to DB");
            throw;
        }
    }
}
