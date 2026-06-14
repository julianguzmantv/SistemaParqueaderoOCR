using System.Collections.Generic;

namespace Parqueadero.Dtos;

public class DisponibilidadDto
{
    public int ParqueaderoId { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public List<PisoDisponibilidadDto> Pisos { get; set; } = new List<PisoDisponibilidadDto>();
}
