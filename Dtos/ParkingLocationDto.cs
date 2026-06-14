namespace Parqueadero.Dtos;

public class ParkingLocationDto
{
    public int ParkingId { get; set; }
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public string MapLink { get; set; } = string.Empty;
}
