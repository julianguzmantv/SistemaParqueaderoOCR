namespace Parqueadero.Dtos;

/// <summary>
/// DTO for revenue reports
/// Shows income aggregated by time periods
/// </summary>
public class ReporteIngresoDto
{
    public DateTime Fecha { get; set; }
    public string Periodo { get; set; } = string.Empty; // "Diario", "Semanal", "Mensual"
    public decimal TotalIngresos { get; set; }
    public int TotalTransacciones { get; set; }
    public decimal PromedioTransaccion { get; set; }
    public decimal IngresosPorHora { get; set; } // For hourly reports
    public int ParqueaderoId { get; set; }
    public string NombreParqueadero { get; set; } = string.Empty;
    public int EmpresaId { get; set; }
}
