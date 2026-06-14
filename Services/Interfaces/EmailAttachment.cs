namespace Parqueadero.Services.Interfaces;

public class EmailAttachment
{
    public string FileName { get; set; } = null!;
    public string ContentType { get; set; } = "application/octet-stream";
    public byte[] Content { get; set; } = null!;
}
