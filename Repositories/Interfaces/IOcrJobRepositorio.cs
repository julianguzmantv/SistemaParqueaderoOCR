using Parqueadero.Models;

namespace Parqueadero.Repositories.Interfaces;

public interface IOcrJobRepositorio
{
    Task<OcrJob> CreaAsync(OcrJob ocrJob);
    Task<OcrJob?> ObtenerPorIdAsync(int id);
    Task<IEnumerable<OcrJob>> ObtenerPendientesAsync();
    Task<IEnumerable<OcrJob>> ObtenerPorEstadoAsync(OcrJobStatus estado);
    Task ActualizarAsync(OcrJob ocrJob);
    Task EliminarAsync(int id);
}
