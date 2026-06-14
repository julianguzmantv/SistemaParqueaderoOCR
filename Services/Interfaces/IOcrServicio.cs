using Parqueadero.Models;
using Parqueadero.Services.OCR;

namespace Parqueadero.Services.Interfaces;

public interface IOcrServicio
{
    /// <summary>
    /// Enqueues an OCR job for processing
    /// </summary>
    Task<OcrJob> EnqueueOcrJobAsync(int reservaId, string imagePath);

    /// <summary>
    /// Gets OCR job by ID
    /// </summary>
    Task<OcrJob?> ObtenerPorIdAsync(int id);

    /// <summary>
    /// Gets all pending OCR jobs
    /// </summary>
    Task<IEnumerable<OcrJob>> ObtenerPendientesAsync();

    /// <summary>
    /// Gets OCR jobs by status
    /// </summary>
    Task<IEnumerable<OcrJob>> ObtenerPorEstadoAsync(OcrJobStatus estado);
}
