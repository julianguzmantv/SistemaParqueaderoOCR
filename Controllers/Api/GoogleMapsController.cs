using Microsoft.AspNetCore.Mvc;
using Parqueadero.Services.Interfaces;

namespace Parqueadero.Controllers.Api;

/// <summary>
/// API controller for Google Maps integration
/// Provides real-time geospatial data for parking zones and vehicles
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class GoogleMapsController : ControllerBase
{
    private readonly IGoogleMapsService _googleMapsService;
    private readonly ILogger<GoogleMapsController> _logger;

    public GoogleMapsController(IGoogleMapsService googleMapsService, ILogger<GoogleMapsController> logger)
    {
        _googleMapsService = googleMapsService;
        _logger = logger;
    }

    /// <summary>
    /// Get all parking zones for a facility with real-time occupancy status
    /// </summary>
    /// <param name="parqueaderoId">Parking facility ID</param>
    /// <returns>Collection of zone markers for Google Maps</returns>
    [HttpGet("zonas/{parqueaderoId}")]
    public async Task<IActionResult> ObtenerZonas(int parqueaderoId)
    {
        try
        {
            var zonas = await _googleMapsService.ObtenerZonasParaMapaAsync(parqueaderoId);
            _logger.LogInformation("Retrieved {Count} zones for parking {ParqueaderoId}", zonas.Count(), parqueaderoId);
            return Ok(zonas);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving zones for parking {ParqueaderoId}", parqueaderoId);
            return BadRequest(ex.Message);
        }
    }

    /// <summary>
    /// Get all currently parked vehicles with their exact locations
    /// </summary>
    /// <param name="parqueaderoId">Parking facility ID</param>
    /// <returns>Collection of vehicle location markers</returns>
    [HttpGet("vehiculos/{parqueaderoId}")]
    public async Task<IActionResult> ObtenerVehiculos(int parqueaderoId)
    {
        try
        {
            var vehiculos = await _googleMapsService.ObtenerVehiculosEstacionadosAsync(parqueaderoId);
            _logger.LogInformation("Retrieved {Count} parked vehicles for parking {ParqueaderoId}", vehiculos.Count(), parqueaderoId);
            return Ok(vehiculos);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving vehicles for parking {ParqueaderoId}", parqueaderoId);
            return BadRequest(ex.Message);
        }
    }

    /// <summary>
    /// Get vehicles currently in a specific zone
    /// </summary>
    /// <param name="zonaId">Zone ID</param>
    /// <returns>Collection of vehicles in the zone</returns>
    [HttpGet("vehiculos-zona/{zonaId}")]
    public async Task<IActionResult> ObtenerVehiculosPorZona(int zonaId)
    {
        try
        {
            var vehiculos = await _googleMapsService.ObtenerVehiculosPorZonaAsync(zonaId);
            _logger.LogInformation("Retrieved {Count} vehicles in zone {ZonaId}", vehiculos.Count(), zonaId);
            return Ok(vehiculos);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving vehicles for zone {ZonaId}", zonaId);
            return BadRequest(ex.Message);
        }
    }

    /// <summary>
    /// Get heatmap data ordered by occupancy percentage
    /// </summary>
    /// <param name="parqueaderoId">Parking facility ID</param>
    /// <returns>Zones ordered by occupancy for heatmap visualization</returns>
    [HttpGet("heatmap/{parqueaderoId}")]
    public async Task<IActionResult> ObtenerHeatmap(int parqueaderoId)
    {
        try
        {
            var datos = await _googleMapsService.ObtenerDatosCalorMapaAsync(parqueaderoId);
            _logger.LogInformation("Retrieved heatmap data for parking {ParqueaderoId}", parqueaderoId);
            return Ok(datos);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving heatmap data for parking {ParqueaderoId}", parqueaderoId);
            return BadRequest(ex.Message);
        }
    }

    /// <summary>
    /// Get parking facility coordinates for map center
    /// </summary>
    /// <param name="parqueaderoId">Parking facility ID</param>
    /// <returns>Coordinates and name</returns>
    [HttpGet("ubicacion/{parqueaderoId}")]
    public async Task<IActionResult> ObtenerUbicacion(int parqueaderoId)
    {
        try
        {
            var (latitud, longitud, nombre) = await _googleMapsService.ObtenerUbicacionParqueaderoAsync(parqueaderoId);
            _logger.LogInformation("Retrieved location for parking {ParqueaderoId}: {Lat},{Lng}", parqueaderoId, latitud, longitud);
            return Ok(new { latitud, longitud, nombre });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving location for parking {ParqueaderoId}", parqueaderoId);
            return BadRequest(ex.Message);
        }
    }

    /// <summary>
    /// Get real-time availability for a specific zone
    /// </summary>
    /// <param name="zonaId">Zone ID</param>
    /// <returns>Zone details with current occupancy</returns>
    [HttpGet("disponibilidad-zona/{zonaId}")]
    public async Task<IActionResult> ObtenerDisponibilidadZona(int zonaId)
    {
        try
        {
            var disponibilidad = await _googleMapsService.ObtenerDisponibilidadZonaAsync(zonaId);
            _logger.LogInformation("Retrieved availability for zone {ZonaId}", zonaId);
            return Ok(disponibilidad);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving availability for zone {ZonaId}", zonaId);
            return BadRequest(ex.Message);
        }
    }

    /// <summary>
    /// Get all parking facilities for a company with their coordinates
    /// </summary>
    /// <param name="empresaId">Company ID</param>
    /// <returns>Collection of parking facilities with coordinates</returns>
    [HttpGet("parqueaderos-empresa/{empresaId}")]
    public async Task<IActionResult> ObtenerParqueaderosEmpresa(int empresaId)
    {
        try
        {
            var parqueaderos = await _googleMapsService.ObtenerParqueaderosEmpresaAsync(empresaId);
            _logger.LogInformation("Retrieved {Count} parking facilities for company {EmpresaId}", parqueaderos.Count(), empresaId);
            return Ok(parqueaderos);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving parking facilities for company {EmpresaId}", empresaId);
            return BadRequest(ex.Message);
        }
    }
}
