using System;
using System.Globalization;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Parqueadero.Dtos;
using Parqueadero.Models;
using Parqueadero.Services.Interfaces;

namespace Parqueadero.Services
{
    /// <summary>
    /// Minimal stub implementation of IReportingService to satisfy DI and allow build.
    /// This implementation returns default/empty values and should be replaced
    /// with real reporting logic when available.
    /// </summary>
    public class ReportingService : IReportingService
    {
        private readonly ApplicationDbContext _db;

        public ReportingService(ApplicationDbContext db)
        {
            _db = db;
        }

        private DateTime EnsureUtc(DateTime dt)
        {
            if (dt.Kind == DateTimeKind.Utc) return dt;
            if (dt.Kind == DateTimeKind.Local) return dt.ToUniversalTime();
            // If unspecified, assume UTC to satisfy PostgreSQL timestamp with time zone
            return DateTime.SpecifyKind(dt, DateTimeKind.Utc);
        }

        public async Task<IEnumerable<ReporteIngresoDto>> ObtenerReporteIngresosDiariosAsync(int parqueaderoId, DateTime fechaInicio, DateTime fechaFin)
        {
            fechaInicio = EnsureUtc(fechaInicio);
            fechaFin = EnsureUtc(fechaFin);
            var query = _db.Cobros
                .Include(c => c.Reserva)!.ThenInclude(r => r!.Zona)!.ThenInclude(z => z!.Piso)
                .Where(c => c.FechaCobro >= fechaInicio && c.FechaCobro <= fechaFin);

            if (parqueaderoId > 0)
            {
                query = query.Where(c => c.Reserva != null && c.Reserva.Zona != null && c.Reserva.Zona.Piso != null && c.Reserva.Zona.Piso.ParqueaderoId == parqueaderoId);
            }

            var items = await query.ToListAsync();
            var grouped = items
                .GroupBy(c => c.FechaCobro.Date)
                .Select(g => new ReporteIngresoDto
                {
                    Fecha = g.Key,
                    Periodo = "Diario",
                    TotalIngresos = g.Sum(x => x.Total),
                    TotalTransacciones = g.Count(),
                    PromedioTransaccion = g.Count() > 0 ? g.Sum(x => x.Total) / g.Count() : 0m,
                    ParqueaderoId = parqueaderoId
                })
                .OrderBy(r => r.Fecha)
                .ToList();

            return grouped;
        }

        public async Task<IEnumerable<ReporteIngresoDto>> ObtenerReporteIngresosSemanalesAsync(int parqueaderoId, DateTime fechaInicio, DateTime fechaFin)
        {
            fechaInicio = EnsureUtc(fechaInicio);
            fechaFin = EnsureUtc(fechaFin);
            // Group by ISO week start (Monday) approximation using Year and WeekOfYear
            var query = _db.Cobros
                .Include(c => c.Reserva)!.ThenInclude(r => r!.Zona)!.ThenInclude(z => z!.Piso)
                .Where(c => c.FechaCobro >= fechaInicio && c.FechaCobro <= fechaFin);

            if (parqueaderoId > 0)
            {
                query = query.Where(c => c.Reserva != null && c.Reserva.Zona != null && c.Reserva.Zona.Piso != null && c.Reserva.Zona.Piso.ParqueaderoId == parqueaderoId);
            }

            var items = await query.ToListAsync();
            var list = items
                .GroupBy(c => CultureInfo.CurrentCulture.Calendar.GetWeekOfYear(c.FechaCobro, CalendarWeekRule.FirstDay, DayOfWeek.Monday))
                .Select(g => new ReporteIngresoDto
                {
                    Fecha = g.Min(x => x.FechaCobro).Date,
                    Periodo = "Semanal",
                    TotalIngresos = g.Sum(x => x.Total),
                    TotalTransacciones = g.Count(),
                    PromedioTransaccion = g.Count() > 0 ? g.Sum(x => x.Total) / g.Count() : 0m
                })
                .OrderBy(r => r.Fecha)
                .ToList();

            return list;
        }

        public async Task<IEnumerable<ReporteIngresoDto>> ObtenerReporteIngresosMensualesAsync(int empresaId, int? parqueaderoId = null)
        {
            var query = _db.Cobros.Include(c => c.Reserva)!.ThenInclude(r => r!.Zona)!.ThenInclude(z => z!.Piso)
                .Where(c => c.Reserva != null && c.Reserva.Zona != null && c.Reserva.Zona.Piso != null);

            if (parqueaderoId.HasValue)
            {
                query = query.Where(c => c.Reserva!.Zona!.Piso!.ParqueaderoId == parqueaderoId.Value);
            }

            var items = await query.ToListAsync();
            var list = items
                .GroupBy(c => new { c.FechaCobro.Year, c.FechaCobro.Month })
                .Select(g => new ReporteIngresoDto
                {
                    Fecha = new DateTime(g.Key.Year, g.Key.Month, 1),
                    Periodo = "Mensual",
                    TotalIngresos = g.Sum(x => x.Total),
                    TotalTransacciones = g.Count()
                })
                .OrderBy(r => r.Fecha)
                .ToList();

            return list;
        }

        public async Task<decimal> ObtenerTotalIngresosAsync(int parqueaderoId, DateTime fechaInicio, DateTime fechaFin)
        {
            fechaInicio = EnsureUtc(fechaInicio);
            fechaFin = EnsureUtc(fechaFin);
            var query = _db.Cobros.Where(c => c.FechaCobro >= fechaInicio && c.FechaCobro <= fechaFin);
            if (parqueaderoId > 0)
            {
                query = query.Where(c => c.Reserva != null && c.Reserva.Zona != null && c.Reserva.Zona.Piso != null && c.Reserva.Zona.Piso.ParqueaderoId == parqueaderoId);
            }

            return await query.SumAsync(c => (decimal?)c.Total) ?? 0m;
        }

        public async Task<IEnumerable<ReporteOcupacionDto>> ObtenerReporteOcupacionAsync(int parqueaderoId, DateTime fecha)
        {
            // For now returns a single snapshot for the requested date (current-state snapshot)
            fecha = EnsureUtc(fecha);
            var current = await ObtenerOcupacionActualAsync(parqueaderoId);
            current.Fecha = fecha;
            return new[] { current };
        }

        public async Task<ReporteOcupacionDto> ObtenerOcupacionActualAsync(int parqueaderoId)
        {
            var query = _db.Zonas.Include(z => z.Piso).Where(z => z.Piso != null && z.Piso.ParqueaderoId == parqueaderoId);
            var total = await query.CountAsync();
            var ocupadas = await query.CountAsync(z => z.Estado == EstadoPlaza.Ocupada);
            var reservadas = await query.CountAsync(z => z.Estado == EstadoPlaza.Reservada);

            var dto = new ReporteOcupacionDto
            {
                Fecha = DateTime.UtcNow,
                ParqueaderoId = parqueaderoId,
                CapacidadTotal = total,
                EspaciosOcupados = ocupadas,
                EspaciosReservados = reservadas,
                EspaciosDisponibles = Math.Max(0, total - ocupadas - reservadas),
                PorcentajeOcupacion = total > 0 ? Math.Round((decimal)ocupadas / total * 100m, 2) : 0m,
                PorcentajeReserva = total > 0 ? Math.Round((decimal)reservadas / total * 100m, 2) : 0m
            };

            return dto;
        }

        public async Task<IEnumerable<ReporteOcupacionDto>> ObtenerHistoricoOcupacionAsync(int parqueaderoId, int diasAnteriores = 30)
        {
            var list = new List<ReporteOcupacionDto>();
            for (int i = diasAnteriores - 1; i >= 0; i--)
            {
                var date = DateTime.UtcNow.Date.AddDays(-i);
                var snapshot = await ObtenerOcupacionActualAsync(parqueaderoId);
                snapshot.Fecha = date;
                list.Add(snapshot);
            }

            return list;
        }

        public Task<decimal> ObtenerPromediOcupacionAsync(int parqueaderoId, DateTime fechaInicio, DateTime fechaFin)
        {
            // Approximate by taking average of current snapshot (placeholder)
            return Task.FromResult(0m);
        }

        // The rest of the interface methods are left as placeholders for completeness
        public Task<IEnumerable<ReporteDistribucionVehiculosDto>> ObtenerDistribucionVehiculosPorTipoAsync(int parqueaderoId, DateTime fecha)
        {
            // Vehicles present by reservations active on the given date
            fecha = EnsureUtc(fecha);
            var reservas = _db.Reservas
                .Include(r => r.Vehiculo)
                .Include(r => r.Zona!).ThenInclude(z => z!.Piso)
                .Where(r => r.Estado == EstadoReserva.Activa || (r.HoraEntrada.Date == fecha.Date) );

            if (parqueaderoId > 0)
                reservas = reservas.Where(r => r.Zona != null && r.Zona.Piso != null && r.Zona.Piso.ParqueaderoId == parqueaderoId);

            var list = reservas.AsEnumerable()
                .GroupBy(r => r.Vehiculo!.TipoVehiculo.ToString())
                .Select(g => new ReporteDistribucionVehiculosDto
                {
                    Tipo = g.Key,
                    Cantidad = g.Count(),
                    PorcentajeTotal = 0m,
                    ParqueaderoId = parqueaderoId,
                    Fecha = fecha.Date
                }).ToList();

            var total = list.Sum(x => x.Cantidad);
            if (total > 0)
            {
                foreach (var item in list)
                    item.PorcentajeTotal = Math.Round((decimal)item.Cantidad / total * 100m, 2);
            }

            return Task.FromResult<IEnumerable<ReporteDistribucionVehiculosDto>>(list);
        }

        public Task<IEnumerable<ReporteDistribucionPorZonaDto>> ObtenerDistribucionVehiculosPorZonaAsync(int parqueaderoId)
        {
            var zonas = _db.Zonas.Include(z => z.Piso).Where(z => z.Piso != null && z.Piso.ParqueaderoId == parqueaderoId);
            var list = zonas.AsEnumerable().Select(z => new ReporteDistribucionPorZonaDto
            {
                ZonaId = z.Id,
                NombreZona = z.Nombre,
                Piso = z.Piso!.Numero,
                VehiculosActuales = z.Estado == EstadoPlaza.Ocupada ? 1 : 0,
                CapacidadZona = 1,
                PorcentajeOcupacion = z.Estado == EstadoPlaza.Ocupada ? 100m : 0m,
                ParqueaderoId = parqueaderoId,
                Fecha = DateTime.UtcNow.Date
            }).ToList();

            return Task.FromResult<IEnumerable<ReporteDistribucionPorZonaDto>>(list);
        }

        public Task<IEnumerable<ReporteDistribucionVehiculosDto>> ObtenerTendenciaDistribucionAsync(int parqueaderoId, int diasAnteriores = 7)
        {
            var result = new List<ReporteDistribucionVehiculosDto>();
            for (int i = diasAnteriores - 1; i >= 0; i--)
            {
                var date = DateTime.UtcNow.Date.AddDays(-i);
                var daily = ObtenerDistribucionVehiculosPorTipoAsync(parqueaderoId, date).Result;
                result.AddRange(daily.Select(d => new ReporteDistribucionVehiculosDto
                {
                    Tipo = d.Tipo,
                    Cantidad = d.Cantidad,
                    PorcentajeTotal = d.PorcentajeTotal,
                    ParqueaderoId = d.ParqueaderoId,
                    Fecha = date
                }));
            }

            return Task.FromResult<IEnumerable<ReporteDistribucionVehiculosDto>>(result);
        }

        public Task<DashboardGeneralDto> ObtenerDashboardGeneralAsync(int empresaId)
            => Task.FromResult(new DashboardGeneralDto());

        public Task<DashboardEmpresaDto> ObtenerDashboardEmpresaAsync(int empresaId)
            => Task.FromResult(new DashboardEmpresaDto());

        public Task<DashboardParqueaderoDto> ObtenerDashboardParqueaderoAsync(int parqueaderoId)
        {
            var dto = new DashboardParqueaderoDto();
            var parqueadero = _db.Parqueaderos.Include(p => p.Pisos).ThenInclude(pi => pi.Zonas).FirstOrDefault(p => p.Id == parqueaderoId);
            if (parqueadero == null) return Task.FromResult(dto);

            dto.ParqueaderoId = parqueadero.Id;
            dto.NombreParqueadero = parqueadero.Nombre;
            dto.PisosActivos = parqueadero.Pisos?.Count ?? 0;

            var zonas = _db.Zonas.Include(z => z.Piso).Where(z => z.Piso != null && z.Piso.ParqueaderoId == parqueaderoId);
            dto.CapacidadTotal = zonas.Count();
            dto.VehiculosActuales = zonas.Count(z => z.Estado == EstadoPlaza.Ocupada);
            dto.PorcentajeOcupacion = dto.CapacidadTotal > 0 ? Math.Round((decimal)dto.VehiculosActuales / dto.CapacidadTotal * 100m, 2) : 0m;

            // Ingresos hoy
            var today = DateTime.UtcNow.Date;
            dto.IngresoHoy = _db.Cobros.Where(c => c.FechaCobro.Date == today && c.Reserva != null && c.Reserva.Zona != null && c.Reserva.Zona.Piso != null && c.Reserva.Zona.Piso.ParqueaderoId == parqueaderoId).Sum(c => (decimal?)c.Total) ?? 0m;

            dto.ReservasActivas = _db.Reservas.Count(r => r.Estado == EstadoReserva.Activa && r.Zona != null && r.Zona.Piso != null && r.Zona.Piso.ParqueaderoId == parqueaderoId);

            // Floors breakdown
            var pisos = _db.Pisos.Where(pi => pi.ParqueaderoId == parqueaderoId).ToList();
            foreach (var piso in pisos)
            {
                var pDto = new DashboardPisoDto
                {
                    PisoId = piso.Id,
                    NumeroPiso = piso.Numero,
                    CapacidadPiso = piso.Zonas?.Count ?? _db.Zonas.Count(z => z.PisoId == piso.Id),
                    VehiculosPiso = _db.Zonas.Count(z => z.PisoId == piso.Id && z.Estado == EstadoPlaza.Ocupada),
                };
                pDto.PorcentajeOcupacionPiso = pDto.CapacidadPiso > 0 ? Math.Round((decimal)pDto.VehiculosPiso / pDto.CapacidadPiso * 100m, 2) : 0m;

                // zones
                var zonasPiso = _db.Zonas.Where(z => z.PisoId == piso.Id).ToList();
                foreach (var z in zonasPiso)
                {
                    pDto.Zonas.Add(new DashboardZonaDto
                    {
                        ZonaId = z.Id,
                        CodigoZona = z.Codigo,
                        CapacidadZona = 1,
                        VehiculosZona = z.Estado == EstadoPlaza.Ocupada ? 1 : 0,
                        PorcentajeOcupacionZona = z.Estado == EstadoPlaza.Ocupada ? 100m : 0m,
                        TipoVehiculo = z.TipoVehiculo.ToString(),
                        Estado = z.Estado.ToString()
                    });
                }

                dto.Pisos.Add(pDto);
            }

            return Task.FromResult(dto);
        }

        public Task<(int Hora, int VehiculosPromedio)> ObtenerHoraPicoAsync(int parqueaderoId)
            => Task.FromResult((0, 0));

        public Task<IEnumerable<(int Hora, int Vehiculos)>> ObtenerPatronOcupacionPorHoraAsync(int parqueaderoId, int diasAnteriores = 7)
            => Task.FromResult<IEnumerable<(int Hora, int Vehiculos)>>(Enumerable.Empty<(int, int)>());
    }
}
