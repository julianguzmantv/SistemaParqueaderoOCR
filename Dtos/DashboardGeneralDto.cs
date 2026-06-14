namespace Parqueadero.Dtos;

/// <summary>
/// DTO for comprehensive dashboard overview
/// Aggregates key metrics for executive summary
/// </summary>
public class DashboardGeneralDto
{
    // Revenue metrics
    public decimal TotalIngresoHoy { get; set; }
    public decimal TotalIngresoMes { get; set; }
    public decimal TotalIngresoAño { get; set; }
    public decimal PromedioIngresiDiario { get; set; }
    
    // Occupancy metrics
    public int CapacidadTotalEmpresa { get; set; }
    public int VehiculosEstacionados { get; set; }
    public int EspaciosDisponibles { get; set; }
    public decimal PorcentajeOcupacionPromedio { get; set; }
    
    // Reservation metrics
    public int ReservasActivas { get; set; }
    public int ReservacionesHoy { get; set; }
    public decimal TasaReservacion { get; set; } // Percentage
    
    // Vehicle metrics
    public int TotalVehiculosUnicos { get; set; }
    public int VehiculosHoy { get; set; }
    public int MotosEstacionadas { get; set; }
    public int CarrosEstacionados { get; set; }
    public int Bicicletas { get; set; }
    
    // Performance metrics
    public int ParqueaderosActivos { get; set; }
    public decimal PromedioTiempoEstacionamiento { get; set; } // Minutes
    public int TransaccionesHoy { get; set; }
    
    // Temporal data
    public DateTime FechaGeneracion { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// DTO for company-level dashboard
/// Summarizes all parking facilities for an enterprise
/// </summary>
public class DashboardEmpresaDto
{
    public int EmpresaId { get; set; }
    public string NombreEmpresa { get; set; } = string.Empty;
    public DashboardGeneralDto MetricasGenerales { get; set; } = new();
    public List<DashboardParqueaderoDto> ParqueaderosPrincipales { get; set; } = new();
    public List<ReporteIngresoDto> IngresosPorParqueadero { get; set; } = new();
    public List<ReporteOcupacionDto> OcupacionPorParqueadero { get; set; } = new();
}

/// <summary>
/// DTO for parking facility dashboard
/// Detailed metrics for individual parking lot
/// </summary>
public class DashboardParqueaderoDto
{
    public int ParqueaderoId { get; set; }
    public string NombreParqueadero { get; set; } = string.Empty;
    public int CapacidadTotal { get; set; }
    public int VehiculosActuales { get; set; }
    public decimal PorcentajeOcupacion { get; set; }
    public decimal IngresoHoy { get; set; }
    public decimal IngresoPendiente { get; set; }
    public int ReservasActivas { get; set; }
    public int PisosActivos { get; set; }
    public decimal PromedioOcupacionHora { get; set; }
    public List<DashboardPisoDto> Pisos { get; set; } = new();
}

/// <summary>
/// DTO for floor-level dashboard
/// Breakdown by individual parking floor
/// </summary>
public class DashboardPisoDto
{
    public int PisoId { get; set; }
    public int NumeroPiso { get; set; }
    public int CapacidadPiso { get; set; }
    public int VehiculosPiso { get; set; }
    public decimal PorcentajeOcupacionPiso { get; set; }
    public List<DashboardZonaDto> Zonas { get; set; } = new();
}

/// <summary>
/// DTO for zone-level dashboard
/// Specific metrics for parking zones
/// </summary>
public class DashboardZonaDto
{
    public int ZonaId { get; set; }
    public string CodigoZona { get; set; } = string.Empty;
    public int CapacidadZona { get; set; }
    public int VehiculosZona { get; set; }
    public decimal PorcentajeOcupacionZona { get; set; }
    public string TipoVehiculo { get; set; } = string.Empty;
    public string Estado { get; set; } = string.Empty;
}
