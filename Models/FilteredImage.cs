namespace Parqueadero.Models;

public enum FilterType
{
    Original,
    Grayscale,
    Brightness,
    Resize,
    Rotate45,
    Rotate90,
    Rotate180
}

/// <summary>
/// Stores filtered image variants for OCR job
/// Each OcrJob can have multiple filtered images
/// </summary>
public class FilteredImage
{
    public int Id { get; set; }
    public int OcrJobId { get; set; }
    public FilterType FilterType { get; set; }
    // If using FileSystem storage this will contain a relative path under wwwroot
    public string? ImagePath { get; set; }

    // When storing blobs in DB, Data will contain the image bytes
    public byte[]? Data { get; set; }
    public string? ContentType { get; set; }
    public string? FileName { get; set; }

    public long FileSizeBytes { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public string? Notes { get; set; }

    public virtual OcrJob? OcrJob { get; set; }
}
