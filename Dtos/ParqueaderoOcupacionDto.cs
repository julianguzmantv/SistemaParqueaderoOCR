using System.Collections.Generic;

namespace Parqueadero.Dtos;

public class ParqueaderoOcupacionDto
{
    public int ParqueaderoId { get; set; }
    public int Ocupados { get; set; }
    public int Reservados { get; set; }
    public int Disponibles { get; set; }
    public List<ZonaEstadoDto> Zonas { get; set; } = new List<ZonaEstadoDto>();
}
