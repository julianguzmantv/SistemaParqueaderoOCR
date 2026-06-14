using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Parqueadero.Models;
using Parqueadero.Services.Interfaces;

namespace Parqueadero.Controllers.Api;

[ApiController]
[Route("api/users/{userId}/receipts")]
public class ReceiptsApiController : ControllerBase
{
    private readonly ApplicationDbContext _db;
    private readonly IReciboGeneradorPdfService _pdfService;

    public ReceiptsApiController(ApplicationDbContext db, IReciboGeneradorPdfService pdfService)
    {
        _db = db;
        _pdfService = pdfService;
    }

    [HttpGet("{receiptId}")]
    public async Task<IActionResult> GetReceiptMetadata(int userId, int receiptId)
    {
        var recibo = await _db.Recibos.Include(r => r.Cobro).ThenInclude(c => c.Reserva).FirstOrDefaultAsync(r => r.Id == receiptId);
        if (recibo == null) return NotFound();
        if (recibo.Cobro?.Reserva?.UsuarioId != userId) return Forbid();

        return Ok(new
        {
            id = recibo.Id,
            codigo = recibo.Cobro != null ? recibo.Cobro.Id : 0,
            fecha = recibo.FechaEmision,
            pdfDownloadUrl = $"/api/users/{userId}/receipts/{recibo.Id}/download"
        });
    }

    [HttpGet("{receiptId}/download")]
    public async Task<IActionResult> DownloadReceiptPdf(int userId, int receiptId)
    {
        var recibo = await _db.Recibos.Include(r => r.Cobro).ThenInclude(c => c.Reserva).FirstOrDefaultAsync(r => r.Id == receiptId);
        if (recibo == null) return NotFound();
        if (recibo.Cobro?.Reserva?.UsuarioId != userId) return Forbid();

        var cobro = recibo.Cobro;
        if (cobro == null) return BadRequest("Cobro missing for recibo");

        var pdf = await _pdfService.GenerarReciboAsync(cobro);
        return File(pdf, "application/pdf", $"recibo_{recibo.Id}.pdf");
    }
}
