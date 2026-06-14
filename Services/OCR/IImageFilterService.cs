using Parqueadero.Models;

namespace Parqueadero.Services.OCR;

public interface IImageFilterService
{
    /// <summary>
    /// Applies all available filters to an image and saves results
    /// </summary>
    Task<List<FilteredImage>> ApplyAllFiltersAsync(int ocrJobId, string imagePath);

    /// <summary>
    /// Applies a specific filter to an image
    /// </summary>
    Task<FilteredImage?> ApplyFilterAsync(int ocrJobId, string imagePath, FilterType filterType);
}
