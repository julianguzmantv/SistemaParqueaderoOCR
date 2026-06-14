using System.Threading.Channels;
using Parqueadero.Models;
using Parqueadero.Repositories.Interfaces;
using Parqueadero.Services.OCR;
using Microsoft.Extensions.Configuration;
using System.IO;

namespace Parqueadero.Services.BackgroundServices;

/// <summary>
/// Background service that processes OCR jobs from a Channel queue
/// with configurable degree of parallelism (default: 4 workers)
/// </summary>
public class OcrProcessingBackgroundService : BackgroundService
{
    private readonly ILogger<OcrProcessingBackgroundService> _logger;
    private readonly IServiceProvider _serviceProvider;
    private readonly Channel<OcrJobMessage> _ocrQueue;
    private readonly int _degreeOfParallelism;
    private readonly TimeSpan _retryDelay;

    public OcrProcessingBackgroundService(
        ILogger<OcrProcessingBackgroundService> logger,
        IServiceProvider serviceProvider,
        IConfiguration configuration)
    {
        _logger = logger;
        _serviceProvider = serviceProvider;
        
        // Channel options
        var channelOptions = new BoundedChannelOptions(1000) 
        { 
            FullMode = BoundedChannelFullMode.Wait 
        };
        _ocrQueue = Channel.CreateBounded<OcrJobMessage>(channelOptions);

        // Parallelism configuration
        _degreeOfParallelism = configuration.GetValue("Ocr:DegreeOfParallelism", 4);
        _retryDelay = TimeSpan.FromSeconds(configuration.GetValue("Ocr:RetryDelaySeconds", 5));
    }

    public async ValueTask EnqueueOcrJobAsync(OcrJobMessage message, CancellationToken cancellationToken = default)
    {
        await _ocrQueue.Writer.WriteAsync(message, cancellationToken);
        _logger.LogInformation($"OCR job enqueued: JobId={message.OcrJobId}, ReservaId={message.ReservaId}");
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation($"OCR Processing Service started with {_degreeOfParallelism} workers");

        var tasks = new List<Task>();
        for (int i = 0; i < _degreeOfParallelism; i++)
        {
            tasks.Add(ProcessOcrJobsAsync(i, stoppingToken));
        }

        await Task.WhenAll(tasks);
    }

    private async Task ProcessOcrJobsAsync(int workerId, CancellationToken stoppingToken)
    {
        _logger.LogInformation($"OCR Worker {workerId} started");

        try
        {
            await foreach (var message in _ocrQueue.Reader.ReadAllAsync(stoppingToken))
            {
                try
                {
                    _logger.LogInformation($"Worker {workerId}: Processing OCR job {message.OcrJobId}");
                    await ProcessSingleJobAsync(message, stoppingToken);
                }
                catch (Exception ex)
                {
                    _logger.LogError($"Worker {workerId}: Error processing job {message.OcrJobId}: {ex.Message}");
                }
            }
        }
        catch (OperationCanceledException)
        {
            _logger.LogInformation($"OCR Worker {workerId} cancelled");
        }
    }

    private async Task ProcessSingleJobAsync(OcrJobMessage message, CancellationToken cancellationToken)
    {
        using var scope = _serviceProvider.CreateAsyncScope();
        var ocrJobRepo = scope.ServiceProvider.GetRequiredService<IOcrJobRepositorio>();
        var plateRecognizerService = scope.ServiceProvider.GetRequiredService<IPlateRecognizerService>();
        var tesseractService = scope.ServiceProvider.GetService<ITesseractPlateRecognizerService>();
        var imageFilterService = scope.ServiceProvider.GetRequiredService<IImageFilterService>();
        var filteredImageRepo = scope.ServiceProvider.GetRequiredService<IFilteredImageRepositorio>();

        var ocrJob = await ocrJobRepo.ObtenerPorIdAsync(message.OcrJobId);
        if (ocrJob == null)
        {
            _logger.LogWarning("OCR Job {OcrJobId} not found", message.OcrJobId);
            return;
        }

        try
        {
            // Update status to Procesando
            ocrJob.Estado = OcrJobStatus.Procesando;
            ocrJob.IntentosCuenta = message.Attempt;
            await ocrJobRepo.ActualizarAsync(ocrJob);

            // If configured to store images in DB, read file bytes from wwwroot and persist into OcrJob.OriginalImageData
            var configuration = scope.ServiceProvider.GetRequiredService<IConfiguration>();
            var imageStorageMode = configuration["ImageStorage:Mode"] ?? "FileSystem";
            if (imageStorageMode.Equals("Database", StringComparison.OrdinalIgnoreCase))
            {
                try
                {
                    var fullPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", message.ImagePath.TrimStart('/', '\\'));
                    if (File.Exists(fullPath))
                    {
                        var bytes = await File.ReadAllBytesAsync(fullPath, cancellationToken);
                        ocrJob.OriginalImageData = bytes;
                        var ext = Path.GetExtension(fullPath).ToLowerInvariant();
                        ocrJob.OriginalContentType = ext switch
                        {
                            ".png" => "image/png",
                            ".jpg" or ".jpeg" => "image/jpeg",
                            ".gif" => "image/gif",
                            _ => "application/octet-stream"
                        };
                        await ocrJobRepo.ActualizarAsync(ocrJob);
                    }
                    else
                    {
                        _logger.LogWarning("Original image file not found for OCR Job {OcrJobId}: {ImagePath}", ocrJob.Id, message.ImagePath);
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error saving original image bytes for OCR Job {OcrJobId}", ocrJob.Id);
                }
            }

            // Call Plate Recognizer
            _logger.LogInformation("OCR Job {OcrJobId}: Calling Plate Recognizer for image {ImagePath}", message.OcrJobId, message.ImagePath);
            var plateResponse = await plateRecognizerService.RecognizePlateAsync(message.ImagePath);

            if (plateResponse == null || plateResponse.Results.Count == 0)
            {
                _logger.LogWarning("OCR Job {OcrJobId}: No plates detected", message.OcrJobId);
                ocrJob.Estado = OcrJobStatus.Completado;
                ocrJob.FechaCompletado = DateTime.UtcNow;
                ocrJob.PlacaDetectada = null;
                ocrJob.Confianza = null;
            }
            else
            {
                // Get best result (first one with highest confidence)
                var bestResult = plateResponse.Results
                    .OrderByDescending(r => r.Confidence ?? 0)
                    .FirstOrDefault();

                if (bestResult != null)
                {
                    ocrJob.PlacaDetectada = bestResult.Plate;
                    ocrJob.Confianza = Convert.ToDecimal(bestResult.Confidence ?? 0);
                    ocrJob.RawOcrResponse = System.Text.Json.JsonSerializer.Serialize(plateResponse);
                    ocrJob.Estado = OcrJobStatus.Completado;
                    ocrJob.FechaCompletado = DateTime.UtcNow;
                    ocrJob.RecognizerUsed = "PlateRecognizer";

                    _logger.LogInformation("OCR Job {OcrJobId}: Plate detected: {Plate} (confidence: {Confidence})", message.OcrJobId, bestResult.Plate, bestResult.Confidence);
                }
            }

            // If confidence is below threshold or no detection, try Tesseract fallback (if available)
            var fallbackThreshold = configuration.GetValue<double>("Ocr:FallbackConfidenceThreshold", 0.8);
            if ((ocrJob.PlacaDetectada == null || (ocrJob.Confianza.HasValue && ocrJob.Confianza.Value < Convert.ToDecimal(fallbackThreshold))) && tesseractService != null)
            {
                _logger.LogInformation("OCR Job {OcrJobId}: Attempting Tesseract fallback", message.OcrJobId);
                var tResp = await tesseractService.RecognizePlateAsync(message.ImagePath);
                if (tResp != null && tResp.Results.Count > 0)
                {
                    var tBest = tResp.Results.OrderByDescending(r => r.Confidence ?? 0).First();
                    ocrJob.PlacaDetectada = tBest.Plate;
                    ocrJob.Confianza = Convert.ToDecimal(tBest.Confidence ?? 0);
                    // Append raw responses (PlateRecognizer first, then Tesseract)
                    var combined = new { PlateRecognizer = plateResponse, Tesseract = tResp };
                    ocrJob.RawOcrResponse = System.Text.Json.JsonSerializer.Serialize(combined);
                    ocrJob.Estado = OcrJobStatus.Completado;
                    ocrJob.FechaCompletado = DateTime.UtcNow;
                    ocrJob.RecognizerUsed = "Tesseract";
                    await ocrJobRepo.ActualizarAsync(ocrJob);
                    _logger.LogInformation("OCR Job {OcrJobId}: Tesseract fallback detected plate {Plate} (confidence: {Confidence})", message.OcrJobId, tBest.Plate, tBest.Confidence);
                }
            }

            await ocrJobRepo.ActualizarAsync(ocrJob);

            // Apply image filters in parallel (4 workers concurrent)
            _logger.LogInformation("OCR Job {OcrJobId}: Applying image filters", message.OcrJobId);
            var filteredImages = await imageFilterService.ApplyAllFiltersAsync(message.OcrJobId, message.ImagePath);
            
            // Save filtered images to database; for DB-stored blobs ensure ImagePath points to filtered/{id}
            foreach (var filteredImage in filteredImages)
            {
                var created = await filteredImageRepo.CreaAsync(filteredImage);
                if (created != null)
                {
                    // If the image was stored as blob (Data != null) and ImagePath not set, assign an identifier
                    if (created.Data != null && string.IsNullOrEmpty(created.ImagePath))
                    {
                        created.ImagePath = $"filtered/{created.Id}";
                        await filteredImageRepo.ActualizarAsync(created);
                    }
                }
            }

            _logger.LogInformation("OCR Job {OcrJobId}: Applied {FilterCount} image filters successfully", message.OcrJobId, filteredImages.Count);
            _logger.LogInformation("OCR Job {OcrJobId}: Completed successfully", message.OcrJobId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "OCR Job {OcrJobId}: Error processing", message.OcrJobId);

            // Retry logic
            if (message.Attempt < ocrJob.MaxIntentos)
            {
                _logger.LogInformation("OCR Job {OcrJobId}: Retrying (attempt {Attempt}/{MaxIntentos})", message.OcrJobId, message.Attempt + 1, ocrJob.MaxIntentos);
                
                // Re-enqueue with incremented attempt
                await Task.Delay(_retryDelay);
                var retryMessage = new OcrJobMessage
                {
                    OcrJobId = message.OcrJobId,
                    ReservaId = message.ReservaId,
                    ImagePath = message.ImagePath,
                    Attempt = message.Attempt + 1,
                    CreatedAt = message.CreatedAt
                };
                await EnqueueOcrJobAsync(retryMessage, cancellationToken);
            }
            else
            {
                // Mark as error after max retries
                ocrJob.Estado = OcrJobStatus.Error;
                ocrJob.MensajeError = ex.Message;
                ocrJob.FechaCompletado = DateTime.UtcNow;
                await ocrJobRepo.ActualizarAsync(ocrJob);

                _logger.LogError("OCR Job {OcrJobId}: Failed after {MaxIntentos} attempts", message.OcrJobId, ocrJob.MaxIntentos);
            }
        }
    }
}
