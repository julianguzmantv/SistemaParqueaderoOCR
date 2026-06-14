using Microsoft.EntityFrameworkCore;
using Parqueadero.Dtos;
using Parqueadero.Models;
using Parqueadero.Repositories.Interfaces;
using Parqueadero.Services.Interfaces;

namespace Parqueadero.Services;

/// <summary>
/// Service for Google Maps integration
/// Provides real-time geospatial data for parking zones and vehicles
/// </summary>
public class GoogleMapsService : IGoogleMapsService
{
    private readonly ILogger<GoogleMapsService> _logger;
    private readonly IParqueaderoRepositorio _parqueaderoRepo;
    private readonly IZonaRepositorio _zonaRepo;
    private readonly IReservaRepositorio _reservaRepo;
    private readonly IPisosRepositorio _pisosRepo;
    
    // Repeated literals extracted to constants
    private const string ParqueaderoNoEncontrado = "Parqueadero no encontrado";
    private const string ZonaNoEncontrada = "Zona no encontrada";

    private const string ColorGreen = "#00AA00";
    private const string ColorRed = "#FF0000";
    private const string ColorBlue = "#0000FF";
    private const string ColorGray = "#808080";

    public GoogleMapsService(
        ILogger<GoogleMapsService> logger,
        IParqueaderoRepositorio parqueaderoRepo,
        IZonaRepositorio zonaRepo,
        IReservaRepositorio reservaRepo,
        IPisosRepositorio pisosRepo)
    {
        _logger = logger;
        _parqueaderoRepo = parqueaderoRepo;
        _zonaRepo = zonaRepo;
        _reservaRepo = reservaRepo;
        _pisosRepo = pisosRepo;
    }

    public async Task<IEnumerable<ZonaMapDto>> ObtenerZonasParaMapaAsync(int parqueaderoId)
    {
        try
        {
            var parqueadero = await _parqueaderoRepo.ObtenerPorId(parqueaderoId)
                ?? throw new ArgumentException(ParqueaderoNoEncontrado);

            var pisos = await _pisosRepo.ObtenerPisosPorParqueadero(parqueaderoId).ToListAsync();
            var zonas = new List<ZonaMapDto>();

            foreach (var piso in pisos)
            {
                var zonasDelPiso = await _zonaRepo.ObtenerZonasPorPiso(piso.Id).ToListAsync();

                foreach (var zona in zonasDelPiso)
                {
                    // Get active reservations for this zone
                    var reservasActivas = await _reservaRepo
                        .ObtenerReservasActivasPorZona(zona.Id)
                        .CountAsync();

                    var capacidad = zonasDelPiso.Count;
                    var disponible = capacidad - reservasActivas;
                    var ocupacion = capacidad > 0 ? ((capacidad - disponible) * 100m) / capacidad : 0;

                    var zoneDto = new ZonaMapDto
                    {
                        Id = zona.Id,
                        Codigo = zona.Codigo,
                        Nombre = zona.Nombre,
                        NombreParqueadero = parqueadero.Nombre,
                        Piso = piso.Numero,
                        TipoVehiculo = zona.TipoVehiculo.ToString(),
                        Estado = zona.Estado.ToString(),
                        Latitud = parqueadero.Latitud,
                        Longitud = parqueadero.Longitud,
                        MarkerColor = zona.Estado switch
                        {
                            EstadoPlaza.Libre => ColorGreen,      // Green
                            EstadoPlaza.Ocupada => ColorRed,    // Red
                            EstadoPlaza.Reservada => ColorBlue,  // Blue
                            _ => ColorGray                        // Gray
                        },
                        DisponibleCount = disponible,
                        CapacidadTotal = capacidad,
                        PorcentajeOcupacion = ocupacion
                    };

                    zonas.Add(zoneDto);
                }
            }

            _logger.LogInformation("Retrieved {Count} zones for parking {ParqueaderoId}", zonas.Count, parqueaderoId);
            return zonas;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving zones for map for parking {ParqueaderoId}", parqueaderoId);
            throw new InvalidOperationException($"Error retrieving zones for map for parking {parqueaderoId}", ex);
        }
    }

    public async Task<IEnumerable<VehiculoUbicacionMapDto>> ObtenerVehiculosEstacionadosAsync(int parqueaderoId)
    {
        try
        {
            var parqueadero = await _parqueaderoRepo.ObtenerPorId(parqueaderoId)
                ?? throw new ArgumentException(ParqueaderoNoEncontrado);

            var reservasActivas = await _reservaRepo
                .ObtenerReservasActivasPorParqueadero(parqueaderoId)
                .ToListAsync();

            var vehiculos = new List<VehiculoUbicacionMapDto>();

            foreach (var reserva in reservasActivas)
            {
                if (reserva.Vehiculo == null || reserva.Usuario == null || reserva.Zona == null)
                    continue;

                var minutosEstacionado = (int)(DateTime.UtcNow - reserva.HoraEntrada).TotalMinutes;

                var vehiculoDto = new VehiculoUbicacionMapDto
                {
                    Id = reserva.Vehiculo.Id,
                    Placa = reserva.Vehiculo.Placa,
                    TipoVehiculo = reserva.Vehiculo.TipoVehiculo.ToString(),
                    PropietarioNombre = reserva.Usuario.Nombre,
                    PropietarioEmail = reserva.Usuario.Correo,
                    NombreParqueadero = parqueadero.Nombre,
                    ZonaCodigo = reserva.Zona.Codigo,
                    ZonaNombre = reserva.Zona.Nombre,
                    Piso = reserva.Zona.Piso?.Numero ?? 0,
                    Latitud = parqueadero.Latitud,
                    Longitud = parqueadero.Longitud,
                    HoraEntrada = reserva.HoraEntrada,
                    HoraSalida = reserva.HoraSalida,
                    EstadoReserva = reserva.Estado.ToString(),
                    IconColor = reserva.Estado == EstadoReserva.Activa ? ColorBlue : ColorGray,
                    MinutosEstacionado = minutosEstacionado
                };

                vehiculos.Add(vehiculoDto);
            }

            _logger.LogInformation("Retrieved {Count} parked vehicles for parking {ParqueaderoId}", vehiculos.Count, parqueaderoId);
            return vehiculos;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving parked vehicles for parking {ParqueaderoId}", parqueaderoId);
            throw new InvalidOperationException($"Error retrieving parked vehicles for parking {parqueaderoId}", ex);
        }
    }

    public async Task<IEnumerable<VehiculoUbicacionMapDto>> ObtenerVehiculosPorZonaAsync(int zonaId)
    {
        try
        {
            var zona = await _zonaRepo.ObtenerPorId(zonaId)
                ?? throw new ArgumentException(ZonaNoEncontrada);

            var reservas = await _reservaRepo
                .ObtenerReservasActivasPorZona(zonaId)
                .ToListAsync();

            var parqueadero = await _parqueaderoRepo.ObtenerPorId(zona.Piso!.ParqueaderoId)
                ?? throw new ArgumentException(ParqueaderoNoEncontrado);

            var vehiculos = new List<VehiculoUbicacionMapDto>();

            foreach (var reserva in reservas)
            {
                if (reserva.Vehiculo == null || reserva.Usuario == null)
                    continue;

                var minutosEstacionado = (int)(DateTime.UtcNow - reserva.HoraEntrada).TotalMinutes;

                var vehiculoDto = new VehiculoUbicacionMapDto
                {
                    Id = reserva.Vehiculo.Id,
                    Placa = reserva.Vehiculo.Placa,
                    TipoVehiculo = reserva.Vehiculo.TipoVehiculo.ToString(),
                    PropietarioNombre = reserva.Usuario.Nombre,
                    PropietarioEmail = reserva.Usuario.Correo,
                    NombreParqueadero = parqueadero.Nombre,
                    ZonaCodigo = zona.Codigo,
                    ZonaNombre = zona.Nombre,
                    Piso = zona.Piso?.Numero ?? 0,
                    Latitud = parqueadero.Latitud,
                    Longitud = parqueadero.Longitud,
                    HoraEntrada = reserva.HoraEntrada,
                    HoraSalida = reserva.HoraSalida,
                    EstadoReserva = reserva.Estado.ToString(),
                    IconColor = reserva.Estado == EstadoReserva.Activa ? ColorBlue : ColorGray,
                    MinutosEstacionado = minutosEstacionado
                };

                vehiculos.Add(vehiculoDto);
            }

            _logger.LogInformation("Retrieved {Count} vehicles in zone {ZonaId}", vehiculos.Count, zonaId);
            return vehiculos;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving vehicles for zone {ZonaId}", zonaId);
            throw new InvalidOperationException($"Error retrieving vehicles for zone {zonaId}", ex);
        }
    }

    public async Task<IEnumerable<ZonaMapDto>> ObtenerDatosCalorMapaAsync(int parqueaderoId)
    {
        var zonas = await ObtenerZonasParaMapaAsync(parqueaderoId);
        return zonas.OrderByDescending(z => z.PorcentajeOcupacion);
    }

    public async Task<(decimal Latitud, decimal Longitud, string Nombre)> ObtenerUbicacionParqueaderoAsync(int parqueaderoId)
    {
        try
        {
            var parqueadero = await _parqueaderoRepo.ObtenerPorId(parqueaderoId)
                ?? throw new ArgumentException(ParqueaderoNoEncontrado);

            _logger.LogInformation("Retrieved location for parking {ParqueaderoId}: {Lat},{Lng}", parqueaderoId, parqueadero.Latitud, parqueadero.Longitud);
            return (parqueadero.Latitud, parqueadero.Longitud, parqueadero.Nombre);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving location for parking {ParqueaderoId}", parqueaderoId);
            throw new InvalidOperationException($"Error retrieving location for parking {parqueaderoId}", ex);
        }
    }

    public async Task<ZonaMapDto> ObtenerDisponibilidadZonaAsync(int zonaId)
    {
        try
        {
            var zona = await _zonaRepo.ObtenerPorId(zonaId)
                ?? throw new ArgumentException(ZonaNoEncontrada);

            var reservasActivas = await _reservaRepo
                .ObtenerReservasActivasPorZona(zonaId)
                .CountAsync();

            var parqueadero = await _parqueaderoRepo.ObtenerPorId(zona.Piso!.ParqueaderoId)
                ?? throw new ArgumentException(ParqueaderoNoEncontrado);

            var pisos = await _pisosRepo.ObtenerPisosPorParqueadero(parqueadero.Id).ToListAsync();
            var zonasDelPiso = pisos.FirstOrDefault(p => p.Id == zona.PisoId)?
                .Zonas?.Count ?? 1;

            var capacidad = Math.Max(zonasDelPiso, 1);
            var disponible = capacidad - reservasActivas;
            var ocupacion = ((capacidad - disponible) * 100m) / capacidad;

            var zoneDto = new ZonaMapDto
            {
                Id = zona.Id,
                Codigo = zona.Codigo,
                Nombre = zona.Nombre,
                NombreParqueadero = parqueadero.Nombre,
                Piso = zona.Piso.Numero,
                TipoVehiculo = zona.TipoVehiculo.ToString(),
                Estado = zona.Estado.ToString(),
                Latitud = parqueadero.Latitud,
                Longitud = parqueadero.Longitud,
                MarkerColor = zona.Estado switch
                {
                    EstadoPlaza.Libre => ColorGreen,
                    EstadoPlaza.Ocupada => ColorRed,
                    EstadoPlaza.Reservada => ColorBlue,
                    _ => ColorGray
                },
                DisponibleCount = disponible,
                CapacidadTotal = capacidad,
                PorcentajeOcupacion = ocupacion
            };

            _logger.LogInformation("Zone {ZonaId} availability: {Available}/{Capacity} ({Occupancy}%)", zonaId, disponible, capacidad, ocupacion);
            return zoneDto;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving zone {ZonaId} availability", zonaId);
            throw new InvalidOperationException($"Error retrieving zone {zonaId} availability", ex);
        }
    }

    public async Task<IEnumerable<(decimal Latitud, decimal Longitud, string Nombre, int ParqueaderoId)>> ObtenerParqueaderosEmpresaAsync(int empresaId)
    {
        try
        {
            var parqueaderos = await _parqueaderoRepo
                .ObtenerParqueaderosPorEmpresa(empresaId)
                .ToListAsync();

            var resultado = parqueaderos
                .Select(p => (p.Latitud, p.Longitud, p.Nombre, p.Id))
                .ToList();

            _logger.LogInformation("Retrieved {Count} parking facilities for company {EmpresaId}", resultado.Count, empresaId);
            return resultado;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving parking facilities for company {EmpresaId}", empresaId);
            throw new InvalidOperationException($"Error retrieving parking facilities for company {empresaId}", ex);
        }
    }
}
