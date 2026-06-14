namespace Parqueadero.Services.Interfaces;

public interface IEmailServicio
{
    /// <summary>
    /// Send an email. If <paramref name="existingEmailLogId"/> is provided and the EmailLog exists,
    /// the service will update that log entry instead of creating a new one (useful for resends).
    /// </summary>
    Task Enviar(string correo, string asunto, string cuerpo, IEnumerable<EmailAttachment>? attachments = null, int? existingEmailLogId = null);
}
