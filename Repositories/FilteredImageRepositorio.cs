using Microsoft.EntityFrameworkCore;
using Parqueadero.Models;
using Parqueadero.Repositories.Interfaces;

namespace Parqueadero.Repositories;

public class FilteredImageRepositorio : IFilteredImageRepositorio
{
    private readonly ApplicationDbContext _context;

    public FilteredImageRepositorio(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<FilteredImage> CreaAsync(FilteredImage filteredImage)
    {
        _context.FilteredImages.Add(filteredImage);
        await _context.SaveChangesAsync();
        return filteredImage;
    }

    public async Task<FilteredImage?> ObtenerPorIdAsync(int id)
    {
        return await _context.FilteredImages
            .Include(fi => fi.OcrJob)
            .FirstOrDefaultAsync(fi => fi.Id == id);
    }

    public async Task<IEnumerable<FilteredImage>> ObtenerPorOcrJobAsync(int ocrJobId)
    {
        return await _context.FilteredImages
            .Where(fi => fi.OcrJobId == ocrJobId)
            .OrderBy(fi => fi.FilterType)
            .ToListAsync();
    }

    public async Task<IEnumerable<FilteredImage>> ObtenerPorTipoAsync(FilterType filterType)
    {
        return await _context.FilteredImages
            .Where(fi => fi.FilterType == filterType)
            .OrderBy(fi => fi.CreatedAt)
            .ToListAsync();
    }

    public async Task ActualizarAsync(FilteredImage filteredImage)
    {
        _context.FilteredImages.Update(filteredImage);
        await _context.SaveChangesAsync();
    }

    public async Task EliminarAsync(int id)
    {
        var filteredImage = await _context.FilteredImages.FindAsync(id);
        if (filteredImage != null)
        {
            // If image is stored on filesystem, try to delete physical file
            if (!string.IsNullOrEmpty(filteredImage.ImagePath))
            {
                try
                {
                    var fullPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", filteredImage.ImagePath);
                    if (File.Exists(fullPath))
                    {
                        File.Delete(fullPath);
                    }
                }
                catch (Exception)
                {
                    // Ignore file deletion errors
                }
            }

            // If Data exists, nothing special to delete (blob is in the same row)
            _context.FilteredImages.Remove(filteredImage);
            await _context.SaveChangesAsync();
        }
    }
}
