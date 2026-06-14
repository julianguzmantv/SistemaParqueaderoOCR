using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Parqueadero.Dtos;
using Parqueadero.Models;

namespace Parqueadero.Controllers.Api;

[ApiController]
[Route("api/parking")]
public class ParkingPublicApiController : ControllerBase
{
    private readonly ApplicationDbContext _db;

    public ParkingPublicApiController(ApplicationDbContext db)
    {
        _db = db;
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<ParkingInfoDto>> GetInfo(int id)
    {
        var p = await _db.Parqueaderos
            .Include(x => x.Pisos)
            .FirstOrDefaultAsync(x => x.Id == id);

        if (p == null) return NotFound();

        var totalSpots = await _db.Zonas.CountAsync(z => z.Piso != null && z.Piso.ParqueaderoId == id);

        var dto = new ParkingInfoDto
        {
            Id = p.Id,
            Nombre = p.Nombre,
            Direccion = p.Direccion,
            Telefono = string.Empty,
            Email = string.Empty,
            Horario = string.Empty,
            PricingSummary = string.Empty,
            TotalSpots = totalSpots,
            SupportsReservations = true
        };

        return Ok(dto);
    }

    [HttpGet("{id}/location")]
    public async Task<ActionResult<ParkingLocationDto>> GetLocation(int id)
    {
        var p = await _db.Parqueaderos.FirstOrDefaultAsync(x => x.Id == id);
        if (p == null) return NotFound();

        var dto = new ParkingLocationDto
        {
            ParkingId = p.Id,
            Latitude = (double)p.Latitud,
            Longitude = (double)p.Longitud,
            MapLink = $"https://www.google.com/maps/search/?api=1&query={(double)p.Latitud},{(double)p.Longitud}"
        };

        return Ok(dto);
    }

    [HttpGet("{id}/availability")]
    public async Task<ActionResult<AvailabilityDto>> GetAvailability(int id)
    {
        var parking = await _db.Parqueaderos.Include(p => p.Pisos).ThenInclude(pi => pi.Zonas).FirstOrDefaultAsync(p => p.Id == id);
        if (parking == null) return NotFound();

        var dto = new AvailabilityDto
        {
            ParkingId = id,
            TimestampUtc = DateTime.UtcNow
        };

        // total/available counts
        var zones = await _db.Zonas.Where(z => z.Piso != null && z.Piso.ParqueaderoId == id).ToListAsync();
        dto.TotalSpots = zones.Count;
        dto.AvailableSpots = zones.Count(z => z.Estado == EstadoPlaza.Libre);

        var floors = await _db.Pisos.Where(pi => pi.ParqueaderoId == id).ToListAsync();
        foreach (var floor in floors)
        {
            var floorZones = zones.Where(z => z.PisoId == floor.Id).ToList();
            var f = new FloorAvailabilityDto
            {
                FloorId = floor.Id,
                Name = $"Piso {floor.Numero}",
                Total = floorZones.Count,
                Available = floorZones.Count(z => z.Estado == EstadoPlaza.Libre)
            };

            foreach (var zone in floorZones)
            {
                f.Zones.Add(new ZoneAvailabilityDto
                {
                    ZoneId = zone.Id,
                    Name = zone.Nombre,
                    Total = 1,
                    Available = zone.Estado == EstadoPlaza.Libre ? 1 : 0
                });
            }

            dto.Floors.Add(f);
        }

        return Ok(dto);
    }

    [HttpGet("{id}/vehicle/{plate}")]
    public async Task<ActionResult<VehicleLocationDto>> GetVehicleLocation(int id, string plate)
    {
        if (string.IsNullOrWhiteSpace(plate)) return BadRequest("Plate is required");

        var normalized = plate.Trim().ToUpperInvariant();

        var veh = await _db.Vehiculos.FirstOrDefaultAsync(v => v.Placa.ToUpper() == normalized);
        if (veh == null) return NotFound();

        var reserva = await _db.Reservas
            .Include(r => r.Zona)
            .ThenInclude(z => z!.Piso)
            .Where(r => r.VehiculoId == veh.Id && r.Estado == EstadoReserva.Activa)
            .OrderByDescending(r => r.HoraEntrada)
            .FirstOrDefaultAsync();

        if (reserva == null) return NotFound();

        var zona = reserva.Zona!;
        var piso = zona.Piso!;

        var dto = new VehicleLocationDto
        {
            Placa = veh.Placa,
            ParkingId = piso.ParqueaderoId,
            PisoId = piso.Id,
            PisoName = $"Piso {piso.Numero}",
            ZonaId = zona.Id,
            ZonaName = zona.Nombre,
            PositionTimestamp = reserva.HoraEntrada,
            SpotIdentifier = zona.Codigo
        };

        // ensure parkingId matches requested id
        if (dto.ParkingId != id) return NotFound();

        return Ok(dto);
    }
}
