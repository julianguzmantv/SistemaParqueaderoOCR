namespace Parqueadero.Dtos;

/// <summary>
/// DTO for vehicle location on Google Maps
/// </summary>
public class VehiculoUbicacionMapDto
{
    /// <summary>
    /// Vehicle ID
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// License plate
    /// </summary>
    public string Placa { get; set; } = string.Empty;

    /// <summary>
    /// Vehicle type: Moto, Auto, Camioneta, Camion
    /// </summary>
    public string TipoVehiculo { get; set; } = string.Empty;

    /// <summary>
    /// Owner name
    /// </summary>
    public string PropietarioNombre { get; set; } = string.Empty;

    /// <summary>
    /// Owner email
    /// </summary>
    public string PropietarioEmail { get; set; } = string.Empty;

    /// <summary>
    /// Parking name
    /// </summary>
    public string NombreParqueadero { get; set; } = string.Empty;

    /// <summary>
    /// Zone code (e.g., "A1")
    /// </summary>
    public string ZonaCodigo { get; set; } = string.Empty;

    /// <summary>
    /// Zone name
    /// </summary>
    public string ZonaNombre { get; set; } = string.Empty;

    /// <summary>
    /// Floor number
    /// </summary>
    public int Piso { get; set; }

    /// <summary>
    /// Parking latitude
    /// </summary>
    public decimal Latitud { get; set; }

    /// <summary>
    /// Parking longitude
    /// </summary>
    public decimal Longitud { get; set; }

    /// <summary>
    /// Entry time
    /// </summary>
    public DateTime HoraEntrada { get; set; }

    /// <summary>
    /// Exit time (null if still parked)
    /// </summary>
    public DateTime? HoraSalida { get; set; }

    /// <summary>
    /// Reservation status: "Activa", "Finalizada", "Cancelada"
    /// </summary>
    public string EstadoReserva { get; set; } = string.Empty;

    /// <summary>
    /// Icon color for map: #0000FF=active reservation, #808080=completed
    /// </summary>
    public string IconColor { get; set; } = "#0000FF";

    /// <summary>
    /// Time parked in minutes
    /// </summary>
    public int MinutosEstacionado { get; set; }
}
