using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Parqueadero.Models;
using Parqueadero.Services.Interfaces;

namespace Parqueadero.Controllers.Api;

[Authorize(Roles = "Administrador,SuperUsuario,Trabajador")]
[Route("api/OCR")]
[ApiController]
public class OcrApiController : ControllerBase
{
    private readonly IOcrServicio _ocrServicio;
    private readonly ILogger<OcrApiController> _logger;
    private readonly IConfiguration _configuration;

    public OcrApiController(
        IOcrServicio ocrServicio,
        ILogger<OcrApiController> logger,
        IConfiguration configuration)
    {
        _ocrServicio = ocrServicio;
        _logger = logger;
        _configuration = configuration;
    }

    [HttpPost("enqueue")]
    public async Task<ActionResult<OcrJob>> EnqueueJob([FromForm] int reservaId, IFormFile image)
    {
        if (image == null || image.Length == 0)
        {
            return BadRequest(new { mensaje = "No se proporcionó imagen" });
        }

        try
        {
            // Validate image type
            var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".gif", ".bmp" };
            var fileExtension = Path.GetExtension(image.FileName).ToLower();
            
            if (!allowedExtensions.Contains(fileExtension))
            {
                return BadRequest(new { mensaje = "Formato de imagen no permitido. Solo se aceptan: jpg, png, gif, bmp" });
            }

            // Validate file size (max 10MB)
            if (image.Length > 10 * 1024 * 1024)
            {
                return BadRequest(new { mensaje = "La imagen es demasiado grande. Máximo 10MB" });
            }

            // Create upload directory if it doesn't exist
            var uploadPath = _configuration["Ocr:ImageUploadPath"] ?? "uploads/ocr-images";
            var fullPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", uploadPath);
            Directory.CreateDirectory(fullPath);

            // Save image file
            var fileName = $"{Guid.NewGuid()}{fileExtension}";
            var filePath = Path.Combine(fullPath, fileName);
            
            using (var stream = new FileStream(filePath, FileMode.Create))
            {
                await image.CopyToAsync(stream);
            }

            // Enqueue OCR job
            var relativePath = Path.Combine(uploadPath, fileName);
            var ocrJob = await _ocrServicio.EnqueueOcrJobAsync(reservaId, relativePath);

            _logger.LogInformation($"OCR job enqueued: JobId={ocrJob.Id}, ReservaId={reservaId}");

            return CreatedAtAction(nameof(GetJob), new { id = ocrJob.Id }, ocrJob);
        }
        catch (Exception ex)
        {
            _logger.LogError($"Error enqueuing OCR job: {ex.Message}");
            return StatusCode(500, new { mensaje = "Error al procesar la imagen", detalle = ex.Message });
        }
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<OcrJob>> GetJob(int id)
    {
        var ocrJob = await _ocrServicio.ObtenerPorIdAsync(id);
        if (ocrJob == null)
        {
            return NotFound(new { mensaje = "Trabajo OCR no encontrado" });
        }
        return Ok(ocrJob);
    }

    [HttpGet("pendientes")]
    public async Task<ActionResult<IEnumerable<OcrJob>>> GetPendingJobs()
    {
        var jobs = await _ocrServicio.ObtenerPendientesAsync();
        return Ok(jobs);
    }

    [HttpGet("estado/{estado}")]
    public async Task<ActionResult<IEnumerable<OcrJob>>> GetJobsByStatus(OcrJobStatus estado)
    {
        var jobs = await _ocrServicio.ObtenerPorEstadoAsync(estado);
        return Ok(jobs);
    }
}
