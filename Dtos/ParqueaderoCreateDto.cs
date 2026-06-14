namespace Parqueadero.Dtos;

public class ParqueaderoCreateDto
{
    public string Nombre { get; set; } = string.Empty;
    public string Direccion { get; set; } = string.Empty;
    public decimal Latitud { get; set; }
    public decimal Longitud { get; set; }
    public int EmpresaId { get; set; }
}
