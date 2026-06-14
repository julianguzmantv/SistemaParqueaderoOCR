namespace Parqueadero.Dtos;

public class UbicacionVehiculoDto
{
    public int VehiculoId { get; set; }
    public string Placa { get; set; } = string.Empty;
    public string TipoVehiculo { get; set; } = string.Empty;
    public int? ParqueaderoId { get; set; }
    public string? ParqueaderoNombre { get; set; }
    public string? Direccion { get; set; }
    public decimal? Latitud { get; set; }
    public decimal? Longitud { get; set; }
    public int? PisoNumero { get; set; }
    public int? ZonaId { get; set; }
    public string? ZonaCodigo { get; set; }
    public string? ZonaNombre { get; set; }
    public string? EstadoZona { get; set; }
    public DateTime? HoraEntrada { get; set; }
}
