using Parqueadero.Models;
using Parqueadero.Services.Interfaces;
using Parqueadero.Services;

namespace Parqueadero.Observers.FacturaObserver;

public class EmailFacturaObserver : IFacturaObserver
{
    private readonly IEmailServicio _emailServicio;
    private readonly IReciboGeneradorPdfService _reciboPdfService;

    public EmailFacturaObserver(IEmailServicio emailServicio, IReciboGeneradorPdfService reciboPdfService)
    {
        _emailServicio = emailServicio;
        _reciboPdfService = reciboPdfService;
    }

    public async Task Actualizar(Recibo recibo, string detalle)
    {
        var correo = recibo.Cobro.Reserva!.Usuario!.Correo;
        if (!string.IsNullOrEmpty(correo))
        {
            var pdf = await _reciboPdfService.GenerarReciboAsync(recibo.Cobro);
            var attachment = new EmailAttachment
            {
                FileName = $"recibo_{recibo.Id:D6}.pdf",
                ContentType = "application/pdf",
                Content = pdf
            };

            await _emailServicio.Enviar(correo, "Factura Electronica", detalle, new[] { attachment });
        }
    }
}