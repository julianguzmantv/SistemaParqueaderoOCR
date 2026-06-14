using Parqueadero.Dtos;

namespace Parqueadero.Services.Interfaces;

/// <summary>
/// Interface for Google Maps integration
/// Provides geospatial data for parking zones and vehicles
/// </summary>
public interface IGoogleMapsService
{
    /// <summary>
    /// Get all parking zones as map markers with real-time occupancy status
    /// </summary>
    /// <param name="parqueaderoId">Parking facility ID</param>
    /// <returns>Collection of zone map DTOs for display on Google Maps</returns>
    Task<IEnumerable<ZonaMapDto>> ObtenerZonasParaMapaAsync(int parqueaderoId);

    /// <summary>
    /// Get all currently parked vehicles with their locations
    /// </summary>
    /// <param name="parqueaderoId">Parking facility ID</param>
    /// <returns>Collection of vehicle location DTOs for map markers</returns>
    Task<IEnumerable<VehiculoUbicacionMapDto>> ObtenerVehiculosEstacionadosAsync(int parqueaderoId);

    /// <summary>
    /// Get vehicles for a specific zone (real-time occupancy details)
    /// </summary>
    /// <param name="zonaId">Zone ID</param>
    /// <returns>Collection of vehicles currently in this zone</returns>
    Task<IEnumerable<VehiculoUbicacionMapDto>> ObtenerVehiculosPorZonaAsync(int zonaId);

    /// <summary>
    /// Get occupancy heatmap data - zones grouped by occupancy percentage
    /// </summary>
    /// <param name="parqueaderoId">Parking facility ID</param>
    /// <returns>Zones ordered by occupancy percentage for heatmap visualization</returns>
    Task<IEnumerable<ZonaMapDto>> ObtenerDatosCalorMapaAsync(int parqueaderoId);

    /// <summary>
    /// Get single parking facility location for map center
    /// </summary>
    /// <param name="parqueaderoId">Parking facility ID</param>
    /// <returns>Parking facility with coordinates</returns>
    Task<(decimal Latitud, decimal Longitud, string Nombre)> ObtenerUbicacionParqueaderoAsync(int parqueaderoId);

    /// <summary>
    /// Check real-time availability for a specific zone
    /// </summary>
    /// <param name="zonaId">Zone ID</param>
    /// <returns>Zone details with current occupancy</returns>
    Task<ZonaMapDto> ObtenerDisponibilidadZonaAsync(int zonaId);

    /// <summary>
    /// Get all parking facilities in a company with their coordinates
    /// </summary>
    /// <param name="empresaId">Company ID</param>
    /// <returns>Collection of parking facilities with map data</returns>
    Task<IEnumerable<(decimal Latitud, decimal Longitud, string Nombre, int ParqueaderoId)>> ObtenerParqueaderosEmpresaAsync(int empresaId);
}
