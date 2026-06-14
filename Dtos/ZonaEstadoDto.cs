using Parqueadero.Models;

namespace Parqueadero.Dtos;

public class ZonaEstadoDto
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public double Latitud { get; set; }
    public double Longitud { get; set; }
    public EstadoPlaza Estado { get; set; }
    public int PisoId { get; set; }
}
