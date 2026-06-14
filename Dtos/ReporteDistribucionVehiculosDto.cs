namespace Parqueadero.Dtos;

/// <summary>
/// DTO for vehicle distribution reports
/// Shows breakdown of vehicles by type, zone, and status
/// </summary>
public class ReporteDistribucionVehiculosDto
{
    public string Tipo { get; set; } = string.Empty; // "Moto", "Carro", "Bicicleta"
    public int Cantidad { get; set; }
    public decimal PorcentajeTotal { get; set; }
    public int ParqueaderoId { get; set; }
    public DateTime Fecha { get; set; }
}

/// <summary>
/// DTO for zone-based distribution
/// Shows vehicle count per zone
/// </summary>
public class ReporteDistribucionPorZonaDto
{
    public int ZonaId { get; set; }
    public string NombreZona { get; set; } = string.Empty;
    public int Piso { get; set; }
    public int VehiculosActuales { get; set; }
    public int CapacidadZona { get; set; }
    public decimal PorcentajeOcupacion { get; set; }
    public int ParqueaderoId { get; set; }
    public DateTime Fecha { get; set; }
}
