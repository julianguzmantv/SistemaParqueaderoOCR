using Parqueadero.Models;

namespace Parqueadero.Repositories.Interfaces;

public interface IFilteredImageRepositorio
{
    Task<FilteredImage> CreaAsync(FilteredImage filteredImage);
    Task<FilteredImage?> ObtenerPorIdAsync(int id);
    Task<IEnumerable<FilteredImage>> ObtenerPorOcrJobAsync(int ocrJobId);
    Task<IEnumerable<FilteredImage>> ObtenerPorTipoAsync(FilterType filterType);
    Task ActualizarAsync(FilteredImage filteredImage);
    Task EliminarAsync(int id);
}
