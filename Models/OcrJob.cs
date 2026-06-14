namespace Parqueadero.Models;

public enum OcrJobStatus
{
    Pendiente,      // Waiting in queue
    Procesando,     // Currently processing
    Completado,     // Successfully processed
    Error,          // Failed after retries
    Cancelado       // Cancelled by user
}

public class OcrJob
{
    public int Id { get; set; }
    public int ReservaId { get; set; }
    public string ImagePath { get; set; } = string.Empty;
    public OcrJobStatus Estado { get; set; } = OcrJobStatus.Pendiente;
    
    // OCR Results
    public string? PlacaDetectada { get; set; }
    public decimal? Confianza { get; set; }
    public string? RawOcrResponse { get; set; }
    public string? RecognizerUsed { get; set; }
    // Optionally store original image bytes when ImageStorage:Mode=Database
    public byte[]? OriginalImageData { get; set; }
    public string? OriginalContentType { get; set; }
    
    // Retry tracking
    public int IntentosCuenta { get; set; }
    public int MaxIntentos { get; set; } = 3;
    public DateTime FechaCreacion { get; set; } = DateTime.UtcNow;
    public DateTime? FechaActualizacion { get; set; }
    public DateTime? FechaCompletado { get; set; }
    public string? MensajeError { get; set; }

    public virtual Reserva? Reserva { get; set; }
}
