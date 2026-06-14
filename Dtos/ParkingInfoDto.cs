namespace Parqueadero.Dtos;

public class ParkingInfoDto
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string Direccion { get; set; } = string.Empty;
    public string Telefono { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Horario { get; set; } = string.Empty;
    public string PricingSummary { get; set; } = string.Empty;
    public int TotalSpots { get; set; }
    public bool SupportsReservations { get; set; }
}
