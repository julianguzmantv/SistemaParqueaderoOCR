namespace Parqueadero.Dtos;

/// <summary>
/// DTO for a parking zone on Google Maps
/// </summary>
public class ZonaMapDto
{
    /// <summary>
    /// Zone unique identifier
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Zone code (e.g., "A1", "B2")
    /// </summary>
    public string Codigo { get; set; } = string.Empty;

    /// <summary>
    /// Zone name
    /// </summary>
    public string Nombre { get; set; } = string.Empty;

    /// <summary>
    /// Parking name
    /// </summary>
    public string NombreParqueadero { get; set; } = string.Empty;

    /// <summary>
    /// Floor number
    /// </summary>
    public int Piso { get; set; }

    /// <summary>
    /// Vehicle type for this zone
    /// </summary>
    public string TipoVehiculo { get; set; } = string.Empty;

    /// <summary>
    /// Zone occupancy status: "Libre", "Ocupada", "Reservada"
    /// </summary>
    public string Estado { get; set; } = string.Empty;

    /// <summary>
    /// Parking latitude
    /// </summary>
    public decimal Latitud { get; set; }

    /// <summary>
    /// Parking longitude
    /// </summary>
    public decimal Longitud { get; set; }

    /// <summary>
    /// Map marker color based on status: #00AA00=free, #FF0000=occupied, #0000FF=reserved
    /// </summary>
    public string MarkerColor { get; set; } = "#00AA00";

    /// <summary>
    /// Number of available spaces in this zone
    /// </summary>
    public int DisponibleCount { get; set; }

    /// <summary>
    /// Total capacity of this zone
    /// </summary>
    public int CapacidadTotal { get; set; }

    /// <summary>
    /// Occupancy percentage (0-100)
    /// </summary>
    public decimal PorcentajeOcupacion { get; set; }
}
