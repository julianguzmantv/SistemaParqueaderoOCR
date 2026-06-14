using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Parqueadero.Dtos;
using Parqueadero.Models;
using Microsoft.AspNetCore.Authorization;
using Parqueadero.Services.Interfaces;

namespace Parqueadero.Controllers.Api;

[Authorize(Roles = "SuperUsuario,Administrador")]
[Route("api/Parqueaderos")]
[ApiController]
public class ParqueaderosApiController : ControllerBase
{
    private readonly IParqueaderoServicio _parqueaderoServicio;
    private readonly IUsuarioServicio _usuarioServicio;
    private readonly ApplicationDbContext _context;

    public ParqueaderosApiController(IParqueaderoServicio parqueaderoServicio, IUsuarioServicio usuarioServicio, ApplicationDbContext context)
    {
        _parqueaderoServicio = parqueaderoServicio;
        _usuarioServicio = usuarioServicio;
        _context = context;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<Models.Parqueadero>>> ObtenerTodos()
    {
        var user = User;
        if (user.IsInRole("SuperUsuario"))
        {
            var parqueaderos = await _parqueaderoServicio.ObtenerTodo();
            return Ok(parqueaderos);
        }

        // Try to get EmpresaId from claim first
        var empresaClaim = user.FindFirst("EmpresaId")?.Value;
        if (!string.IsNullOrEmpty(empresaClaim) && int.TryParse(empresaClaim, out var empresaIdFromClaim))
        {
            var parqueaderos = await _parqueaderoServicio.ObtenerTodoPorEmpresa(empresaIdFromClaim);
            return Ok(parqueaderos);
        }

        // Fallback: try to obtain user's email and lookup in DB
        var email = user.FindFirst(System.Security.Claims.ClaimTypes.Email)?.Value
                    ?? user.FindFirst("email")?.Value
                    ?? user.FindFirst("Correo")?.Value;

        if (string.IsNullOrEmpty(email))
            return BadRequest(new { mensaje = "No se pudo determinar la empresa asociada al usuario." });

        var usuario = await _usuarioServicio.ObtenerPorEmail(email);
        if (usuario == null || usuario.EmpresaId == null)
            return BadRequest(new { mensaje = "No se pudo determinar la empresa asociada al usuario." });

        var parqueaderosPorEmpresa = await _parqueaderoServicio.ObtenerTodoPorEmpresa(usuario.EmpresaId.Value);
        return Ok(parqueaderosPorEmpresa);
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<Models.Parqueadero>> ObtenerPorId(int id)
    {
        var parqueadero = await _parqueaderoServicio.ObtenerPorId(id);
        if (parqueadero == null)
            return NotFound();

        return Ok(parqueadero);
    }

    [HttpPost]
    public async Task<ActionResult<Models.Parqueadero>> Crear([FromBody] Parqueadero.Dtos.ParqueaderoCreateDto dto)
    {
        if (dto == null || dto.EmpresaId <= 0)
        {
            return BadRequest(new { mensaje = "El campo EmpresaId es obligatorio y debe ser válido." });
        }

        var parqueadero = new Models.Parqueadero
        {
            Nombre = dto.Nombre,
            Direccion = dto.Direccion,
            Latitud = dto.Latitud,
            Longitud = dto.Longitud,
            EmpresaId = dto.EmpresaId
        };

        try
        {
            var parqueaderoCreado = await _parqueaderoServicio.Insertar(parqueadero);
            // Return minimal payload to avoid JSON cycles (navigation properties)
            return CreatedAtAction(nameof(ObtenerPorId), new { id = parqueaderoCreado.Id }, new { id = parqueaderoCreado.Id });
        }
        catch (Exception ex)
        {
            return BadRequest(new { mensaje = ex.Message });
        }
    }

    [HttpPut("{id}")]
    public IActionResult Actualizar(int id, Models.Parqueadero parqueadero)
    {
        if (id != parqueadero.Id)
            return BadRequest();

        try
        {
            _parqueaderoServicio.Actualizar(parqueadero);
            return NoContent();
        }
        catch (Exception ex)
        {
            return BadRequest(new { mensaje = ex.Message });
        }
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Eliminar(int id)
    {
        try
        {
            if (await _parqueaderoServicio.Eliminar(id))
                return NoContent();
            return NotFound(new { mensaje = "No se encontró el parqueadero." });
        }
        catch (Exception ex)
        {
            return BadRequest(new { mensaje = ex.Message });
        }
    }

    [HttpGet("{id}/disponibilidad")]
    public async Task<ActionResult<Parqueadero.Dtos.DisponibilidadDto>> ObtenerDisponibilidad(int id)
    {
        var disponibilidad = await _parqueaderoServicio.ObtenerDisponibilidad(id);
        if (disponibilidad == null)
            return NotFound(new { mensaje = "No se encontró el parqueadero." });

        return Ok(disponibilidad);
    }

    [HttpGet("{parqueaderoId}/ocupacion")]
    public async Task<ActionResult<ParqueaderoOcupacionDto>> GetOcupacion(int parqueaderoId)
    {
        // Load zones for parqueadero
        var zonas = await _context.Zonas
            .Include(z => z.Piso)
            .Where(z => z.Piso != null && z.Piso.ParqueaderoId == parqueaderoId)
            .ToListAsync();

        if (zonas == null || zonas.Count == 0)
            return NotFound();

        // Also load active reservas for zones in this parqueadero
        var reservasActivas = await _context.Reservas
            .Include(r => r.Zona)
                .ThenInclude(z => z!.Piso)
            .Where(r => r.Estado == Models.EstadoReserva.Activa && r.Zona != null && r.Zona.Piso != null && r.Zona.Piso.ParqueaderoId == parqueaderoId)
            .ToListAsync();

        var zonasConReserva = reservasActivas.Select(r => r.ZonaId).Distinct().ToHashSet();

        int ocupados = zonas.Count(z => z.Estado == EstadoPlaza.Ocupada || zonasConReserva.Contains(z.Id));
        int reservados = zonas.Count(z => z.Estado == EstadoPlaza.Reservada);
        int disponibles = zonas.Count - ocupados - reservados;

        var dto = new ParqueaderoOcupacionDto
        {
            ParqueaderoId = parqueaderoId,
            Ocupados = ocupados,
            Reservados = reservados,
            Disponibles = Math.Max(0, disponibles),
            Zonas = zonas.Select(z => new ZonaEstadoDto
            {
                Id = z.Id,
                Nombre = z.Nombre,
                Latitud = z.Latitud,
                Longitud = z.Longitud,
                Estado = zonasConReserva.Contains(z.Id) ? EstadoPlaza.Ocupada : z.Estado,
                PisoId = z.PisoId
            }).ToList()
        };

        return Ok(dto);
    }

    [HttpGet("{parqueaderoId}/zonas")]
    public async Task<ActionResult<List<ZonaEstadoDto>>> GetZonas(int parqueaderoId, [FromQuery] string? estado)
    {
        var query = _context.Zonas
            .Include(z => z.Piso)
            .Where(z => z.Piso != null && z.Piso.ParqueaderoId == parqueaderoId)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(estado) && Enum.TryParse<EstadoPlaza>(estado, true, out var e))
        {
            query = query.Where(z => z.Estado == e);
        }

        var zonas = await query.ToListAsync();

        var result = zonas.Select(z => new ZonaEstadoDto
        {
            Id = z.Id,
            Nombre = z.Nombre,
            Latitud = z.Latitud,
            Longitud = z.Longitud,
            Estado = z.Estado,
            PisoId = z.PisoId
        }).ToList();

        return Ok(result);
    }
}