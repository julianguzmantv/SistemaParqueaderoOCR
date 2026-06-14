namespace Parqueadero.Services.OCR;

/// <summary>
/// Represents an OCR processing job to be queued
/// </summary>
public class OcrJobMessage
{
    public int OcrJobId { get; set; }
    public int ReservaId { get; set; }
    public string ImagePath { get; set; } = string.Empty;
    public int Attempt { get; set; } = 1;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
