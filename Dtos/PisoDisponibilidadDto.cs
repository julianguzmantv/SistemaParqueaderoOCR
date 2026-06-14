namespace Parqueadero.Dtos;

public class PisoDisponibilidadDto
{
    public int PisoId { get; set; }
    public int Numero { get; set; }
    public int TotalZonas { get; set; }
    public int Libres { get; set; }
    public int Ocupadas { get; set; }
    public int Reservadas { get; set; }
}
