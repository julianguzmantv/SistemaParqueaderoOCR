using Parqueadero.Models;
using Parqueadero.Repositories.Interfaces;
using Parqueadero.Services.BackgroundServices;
using Parqueadero.Services.Interfaces;
using Parqueadero.Services.OCR;

namespace Parqueadero.Services;

public class OcrServicio : IOcrServicio
{
    private readonly IOcrJobRepositorio _ocrJobRepo;
    private readonly OcrProcessingBackgroundService _backgroundService;
    private readonly ILogger<OcrServicio> _logger;

    public OcrServicio(
        IOcrJobRepositorio ocrJobRepo,
        OcrProcessingBackgroundService backgroundService,
        ILogger<OcrServicio> logger)
    {
        _ocrJobRepo = ocrJobRepo;
        _backgroundService = backgroundService;
        _logger = logger;
    }

    public async Task<OcrJob> EnqueueOcrJobAsync(int reservaId, string imagePath)
    {
        // Create new OCR job
        var ocrJob = new OcrJob
        {
            ReservaId = reservaId,
            ImagePath = imagePath,
            Estado = OcrJobStatus.Pendiente,
            FechaCreacion = DateTime.UtcNow
        };

        // Save to database
        await _ocrJobRepo.CreaAsync(ocrJob);

        // Enqueue to processing channel
        var message = new OcrJobMessage
        {
            OcrJobId = ocrJob.Id,
            ReservaId = reservaId,
            ImagePath = imagePath,
            Attempt = 1,
            CreatedAt = DateTime.UtcNow
        };

        await _backgroundService.EnqueueOcrJobAsync(message);

        _logger.LogInformation($"OCR job {ocrJob.Id} enqueued for reserva {reservaId}");

        return ocrJob;
    }

    public async Task<OcrJob?> ObtenerPorIdAsync(int id)
    {
        return await _ocrJobRepo.ObtenerPorIdAsync(id);
    }

    public async Task<IEnumerable<OcrJob>> ObtenerPendientesAsync()
    {
        return await _ocrJobRepo.ObtenerPendientesAsync();
    }

    public async Task<IEnumerable<OcrJob>> ObtenerPorEstadoAsync(OcrJobStatus estado)
    {
        return await _ocrJobRepo.ObtenerPorEstadoAsync(estado);
    }
}
