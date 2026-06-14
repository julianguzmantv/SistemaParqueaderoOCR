namespace Parqueadero.Dtos;

/// <summary>
/// DTO for occupancy reports
/// Shows parking utilization metrics
/// </summary>
public class ReporteOcupacionDto
{
    public DateTime Fecha { get; set; }
    public int ParqueaderoId { get; set; }
    public string NombreParqueadero { get; set; } = string.Empty;
    public int CapacidadTotal { get; set; }
    public int EspaciosOcupados { get; set; }
    public int EspaciosDisponibles { get; set; }
    public int EspaciosReservados { get; set; }
    public decimal PorcentajeOcupacion { get; set; }
    public decimal PorcentajeReserva { get; set; }
    public int PromedioVehiculosPorHora { get; set; }
    public int PicoMaximoVehiculos { get; set; }
    public DateTime HoraPico { get; set; }
}
