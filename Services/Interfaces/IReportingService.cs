using Parqueadero.Dtos;

namespace Parqueadero.Services.Interfaces;

/// <summary>
/// Service interface for generating reports and analytics
/// Provides aggregated data for business intelligence and dashboards
/// </summary>
public interface IReportingService
{
    // Revenue Reports
    Task<IEnumerable<ReporteIngresoDto>> ObtenerReporteIngresosDiariosAsync(int parqueaderoId, DateTime fechaInicio, DateTime fechaFin);
    Task<IEnumerable<ReporteIngresoDto>> ObtenerReporteIngresosSemanalesAsync(int parqueaderoId, DateTime fechaInicio, DateTime fechaFin);
    Task<IEnumerable<ReporteIngresoDto>> ObtenerReporteIngresosMensualesAsync(int empresaId, int? parqueaderoId = null);
    Task<decimal> ObtenerTotalIngresosAsync(int parqueaderoId, DateTime fechaInicio, DateTime fechaFin);
    
    // Occupancy Reports
    Task<IEnumerable<ReporteOcupacionDto>> ObtenerReporteOcupacionAsync(int parqueaderoId, DateTime fecha);
    Task<ReporteOcupacionDto> ObtenerOcupacionActualAsync(int parqueaderoId);
    Task<IEnumerable<ReporteOcupacionDto>> ObtenerHistoricoOcupacionAsync(int parqueaderoId, int diasAnteriores = 30);
    Task<decimal> ObtenerPromediOcupacionAsync(int parqueaderoId, DateTime fechaInicio, DateTime fechaFin);
    
    // Vehicle Distribution Reports
    Task<IEnumerable<ReporteDistribucionVehiculosDto>> ObtenerDistribucionVehiculosPorTipoAsync(int parqueaderoId, DateTime fecha);
    Task<IEnumerable<ReporteDistribucionPorZonaDto>> ObtenerDistribucionVehiculosPorZonaAsync(int parqueaderoId);
    Task<IEnumerable<ReporteDistribucionVehiculosDto>> ObtenerTendenciaDistribucionAsync(int parqueaderoId, int diasAnteriores = 7);
    
    // Dashboard Data
    Task<DashboardGeneralDto> ObtenerDashboardGeneralAsync(int empresaId);
    Task<DashboardEmpresaDto> ObtenerDashboardEmpresaAsync(int empresaId);
    Task<DashboardParqueaderoDto> ObtenerDashboardParqueaderoAsync(int parqueaderoId);
    
    // Peak hours analysis
    Task<(int Hora, int VehiculosPromedio)> ObtenerHoraPicoAsync(int parqueaderoId);
    Task<IEnumerable<(int Hora, int Vehiculos)>> ObtenerPatronOcupacionPorHoraAsync(int parqueaderoId, int diasAnteriores = 7);
}
