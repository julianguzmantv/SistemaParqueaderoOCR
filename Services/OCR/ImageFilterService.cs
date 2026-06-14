using System.Threading.Channels;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Processing;
using Parqueadero.Models;
using Parqueadero.Repositories.Interfaces;

namespace Parqueadero.Services.OCR;

/// <summary>
/// Service to apply image filters using SixLabors.ImageSharp
/// Supports: Grayscale, Brightness adjustment, Resize, Rotate (45, 90, 180)
/// </summary>
public class ImageFilterService : IImageFilterService
{
    private readonly ILogger<ImageFilterService> _logger;
    private readonly IConfiguration _configuration;
    private readonly Channel<FilterJob> _filterQueue;
    private readonly IImageStorage? _imageStorage;

    public class FilterJob
    {
        public int OcrJobId { get; set; }
        public string ImagePath { get; set; } = string.Empty;
        public FilterType FilterType { get; set; }
    }

    public ImageFilterService(
        ILogger<ImageFilterService> logger,
        IConfiguration configuration)
    {
        _logger = logger;
        _configuration = configuration;

        var channelOptions = new BoundedChannelOptions(500) 
        { 
            FullMode = BoundedChannelFullMode.Wait 
        };
        _filterQueue = Channel.CreateBounded<FilterJob>(channelOptions);
    }

    public ImageFilterService(ILogger<ImageFilterService> logger, IConfiguration configuration, IImageStorage imageStorage)
    {
        _logger = logger;
        _configuration = configuration;
        _imageStorage = imageStorage;

        var channelOptions = new BoundedChannelOptions(500)
        {
            FullMode = BoundedChannelFullMode.Wait
        };
        _filterQueue = Channel.CreateBounded<FilterJob>(channelOptions);
    }

    public async Task<List<FilteredImage>> ApplyAllFiltersAsync(int ocrJobId, string imagePath)
    {
        var results = new List<FilteredImage>();

        try
        {
            // Try to open image stream using configured IImageStorage (if available), else fallback to filesystem
            Stream? imageStream = null;
            if (_imageStorage != null)
            {
                imageStream = await _imageStorage.OpenReadAsync(imagePath);
            }

            if (imageStream == null)
            {
                var fullPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", imagePath);
                if (File.Exists(fullPath)) imageStream = File.OpenRead(fullPath);
            }

            if (imageStream == null)
            {
                _logger.LogWarning("Image file not found for filtering: {ImagePath}", imagePath);
                return results;
            }

            // Create all filter jobs
            var filterTypes = new[] 
            { 
                FilterType.Grayscale, 
                FilterType.Brightness, 
                FilterType.Resize,
                FilterType.Rotate45,
                FilterType.Rotate90,
                FilterType.Rotate180
            };
            // Read original image bytes once and create separate memory streams per filter
            byte[] originalBytes;
            using (var ms = new MemoryStream())
            {
                await imageStream.CopyToAsync(ms);
                originalBytes = ms.ToArray();
            }

            var tasks = filterTypes.Select(filterType => ApplyFilterAsync(ocrJobId, imagePath, filterType, new MemoryStream(originalBytes))).ToList();

            var filteredImages = await Task.WhenAll(tasks);
            results.AddRange(filteredImages.Where(f => f != null)!);

            _logger.LogInformation("Applied {FilterCount} filters to OCR Job {OcrJobId}", results.Count, ocrJobId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error applying filters to OCR Job {OcrJobId}", ocrJobId);
        }

        return results;
    }

    public async Task<FilteredImage?> ApplyFilterAsync(int ocrJobId, string imagePath, FilterType filterType, Stream inputStream)
    {
        try
        {
            var uploadPath = _configuration["Ocr:FilteredImagePath"] ?? "uploads/ocr-filtered";
            var outputDir = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", uploadPath);
            Directory.CreateDirectory(outputDir);

            // Ensure input stream is at start
            if (inputStream.CanSeek) inputStream.Position = 0;

            using var image = await Image.LoadAsync(inputStream);

            // Apply filter
            ApplyImageFilter(image, filterType);

            // Save result into memory stream as PNG
            using var outMs = new MemoryStream();
            await image.SaveAsPngAsync(outMs);
            var resultBytes = outMs.ToArray();

            // Decide storage mode (FileSystem by default)
            var storageMode = (_configuration["ImageStorage:Mode"] ?? "FileSystem").ToLowerInvariant();

            var fileName = $"{Path.GetFileNameWithoutExtension(imagePath)}__{filterType}.png";

            if (storageMode == "database")
            {
                // Store bytes in FilteredImage.Data
                return new FilteredImage
                {
                    OcrJobId = ocrJobId,
                    FilterType = filterType,
                    Data = resultBytes,
                    ContentType = "image/png",
                    FileName = fileName,
                    FileSizeBytes = resultBytes.LongLength,
                    CreatedAt = DateTime.UtcNow,
                    Notes = $"Applied {filterType} filter (stored in DB)"
                };
            }

            // Default: FileSystem
            var outputPath = Path.Combine(outputDir, fileName);
            await File.WriteAllBytesAsync(outputPath, resultBytes);

            var fileInfo = new FileInfo(outputPath);

            return new FilteredImage
            {
                OcrJobId = ocrJobId,
                FilterType = filterType,
                ImagePath = Path.Combine(uploadPath, fileName),
                FileSizeBytes = fileInfo.Length,
                CreatedAt = DateTime.UtcNow,
                Notes = $"Applied {filterType} filter"
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error applying {FilterType} filter to OCR Job {OcrJobId}", filterType, ocrJobId);
            return null;
        }
    }

    // Interface-compatible wrapper: open stream via configured storage and delegate
    public async Task<FilteredImage?> ApplyFilterAsync(int ocrJobId, string imagePath, FilterType filterType)
    {
        Stream? inputStream = null;

        try
        {
            if (_imageStorage != null)
            {
                inputStream = await _imageStorage.OpenReadAsync(imagePath);
            }
            else
            {
                // fallback to filesystem path under wwwroot
                var fullPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", imagePath);
                if (File.Exists(fullPath)) inputStream = File.OpenRead(fullPath);
            }

            if (inputStream == null)
            {
                _logger.LogWarning("Image not found for ApplyFilterAsync: {ImagePath}", imagePath);
                return null;
            }

            using (inputStream)
            {
                return await ApplyFilterAsync(ocrJobId, imagePath, filterType, inputStream);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error opening image for ApplyFilterAsync: {ImagePath}", imagePath);
            return null;
        }
    }

    private void ApplyImageFilter(Image image, FilterType filterType)
    {
        switch (filterType)
        {
            case FilterType.Grayscale:
                image.Mutate(x => x.Grayscale());
                break;

            case FilterType.Brightness:
                // Increase brightness by 20%
                image.Mutate(x => x.Brightness(1.2f));
                break;

            case FilterType.Resize:
                // Resize to 800x600 maintaining aspect ratio
                image.Mutate(x => x.Resize(
                    new ResizeOptions
                    {
                        Size = new Size(800, 600),
                        Mode = ResizeMode.Max
                    }
                ));
                break;

            case FilterType.Rotate45:
                image.Mutate(x => x.Rotate(45));
                break;

            case FilterType.Rotate90:
                image.Mutate(x => x.Rotate(90));
                break;

            case FilterType.Rotate180:
                image.Mutate(x => x.Rotate(180));
                break;

            case FilterType.Original:
                // No transformation
                break;
        }
    }
}
