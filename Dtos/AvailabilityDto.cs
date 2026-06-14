using System.Collections.Generic;

namespace Parqueadero.Dtos;

public class AvailabilityDto
{
    public int ParkingId { get; set; }
    public DateTime TimestampUtc { get; set; }
    public int TotalSpots { get; set; }
    public int AvailableSpots { get; set; }
    public List<FloorAvailabilityDto> Floors { get; set; } = new();
}

public class FloorAvailabilityDto
{
    public int FloorId { get; set; }
    public string Name { get; set; } = string.Empty;
    public int Total { get; set; }
    public int Available { get; set; }
    public List<ZoneAvailabilityDto> Zones { get; set; } = new();
}

public class ZoneAvailabilityDto
{
    public int ZoneId { get; set; }
    public string Name { get; set; } = string.Empty;
    public int Total { get; set; }
    public int Available { get; set; }
}
