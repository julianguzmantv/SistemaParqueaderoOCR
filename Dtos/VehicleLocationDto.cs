namespace Parqueadero.Dtos;

public class VehicleLocationDto
{
    public string Placa { get; set; } = string.Empty;
    public int ParkingId { get; set; }
    public int PisoId { get; set; }
    public string PisoName { get; set; } = string.Empty;
    public int ZonaId { get; set; }
    public string ZonaName { get; set; } = string.Empty;
    public DateTime PositionTimestamp { get; set; }
    public string SpotIdentifier { get; set; } = string.Empty;
}
