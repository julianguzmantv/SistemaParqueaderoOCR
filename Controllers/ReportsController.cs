using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Parqueadero.Services.Interfaces;
using Parqueadero.Models;
using Microsoft.EntityFrameworkCore;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace Parqueadero.Controllers
{
    [Authorize(Roles = "Administrador,SuperUsuario")]
    public class ReportsController : Controller
    {
        private readonly IReportingService _reporting;
        private readonly ApplicationDbContext _db;

        public ReportsController(IReportingService reporting, ApplicationDbContext db)
        {
            _reporting = reporting;
            _db = db;
        }

        public async Task<IActionResult> Index()
        {
            var parks = await _db.Parqueaderos.Select(p => new { p.Id, p.Nombre }).ToListAsync();
            ViewBag.Parqueaderos = parks;
            return View();
        }

        [HttpGet]
        public async Task<IActionResult> Revenue(int parqueaderoId, DateTime start, DateTime end, string granularity = "day")
        {
            if (start == default || end == default) return BadRequest("start and end required");

            IEnumerable<object> data;

            if (granularity == "month")
            {
                var list = await _reporting.ObtenerReporteIngresosMensualesAsync(0, parqueaderoId);
                data = list.Select(r => new { label = r.Fecha.ToString("yyyy-MM"), value = r.TotalIngresos });
            }
            else if (granularity == "week")
            {
                var list = await _reporting.ObtenerReporteIngresosSemanalesAsync(parqueaderoId, start, end);
                data = list.Select(r => new { label = r.Fecha.ToString("yyyy-MM-dd"), value = r.TotalIngresos });
            }
            else
            {
                var list = await _reporting.ObtenerReporteIngresosDiariosAsync(parqueaderoId, start, end);
                data = list.Select(r => new { label = r.Fecha.ToString("yyyy-MM-dd"), value = r.TotalIngresos });
            }

            return Ok(data);
        }

        [HttpGet]
        public async Task<IActionResult> Occupancy(int parqueaderoId)
        {
            var dto = await _reporting.ObtenerOcupacionActualAsync(parqueaderoId);
            return Ok(dto);
        }

        [HttpGet]
        public async Task<IActionResult> DistributionByType(int parqueaderoId, DateTime date)
        {
            var data = await _reporting.ObtenerDistribucionVehiculosPorTipoAsync(parqueaderoId, date);
            return Ok(data);
        }

        [HttpGet]
        public async Task<IActionResult> DistributionByZone(int parqueaderoId)
        {
            var data = await _reporting.ObtenerDistribucionVehiculosPorZonaAsync(parqueaderoId);
            return Ok(data);
        }

        [HttpGet]
        public async Task<IActionResult> TrendDistribution(int parqueaderoId, int days = 7)
        {
            var data = await _reporting.ObtenerTendenciaDistribucionAsync(parqueaderoId, days);
            return Ok(data);
        }

        [HttpGet]
        public async Task<IActionResult> Dashboard(int parqueaderoId)
        {
            var data = await _reporting.ObtenerDashboardParqueaderoAsync(parqueaderoId);
            return Ok(data);
        }

        [HttpGet]
        public async Task<IActionResult> ExportCsv(int parqueaderoId, DateTime start, DateTime end, string granularity = "day")
        {
            var list = new List<(string Label, decimal Value)>();

            if (granularity == "month")
            {
                var data = await _reporting.ObtenerReporteIngresosMensualesAsync(0, parqueaderoId);
                list.AddRange(data.Select(d => (d.Fecha.ToString("yyyy-MM"), d.TotalIngresos)));
            }
            else if (granularity == "week")
            {
                var data = await _reporting.ObtenerReporteIngresosSemanalesAsync(parqueaderoId, start, end);
                list.AddRange(data.Select(d => (d.Fecha.ToString("yyyy-MM-dd"), d.TotalIngresos)));
            }
            else
            {
                var data = await _reporting.ObtenerReporteIngresosDiariosAsync(parqueaderoId, start, end);
                list.AddRange(data.Select(d => (d.Fecha.ToString("yyyy-MM-dd"), d.TotalIngresos)));
            }

            var csv = "Periodo,Ingresos\n" + string.Join('\n', list.Select(l => $"{l.Label},{l.Value.ToString(System.Globalization.CultureInfo.InvariantCulture)}"));
            var bytes = System.Text.Encoding.UTF8.GetBytes(csv);
            return File(bytes, "text/csv", $"report_{DateTime.UtcNow:yyyyMMddHHmm}.csv");
        }

        [HttpGet]
        public async Task<IActionResult> ExportPdf(int parqueaderoId, DateTime start, DateTime end, string granularity = "day")
        {
            var data = await _reporting.ObtenerReporteIngresosDiariosAsync(parqueaderoId, start, end);

            var pdf = Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Margin(20);
                    page.Size(PageSizes.A4);
                    page.Header().Text($"Reporte de ingresos {DateTime.UtcNow:yyyy-MM-dd}").FontSize(14).SemiBold();
                    page.Content().Table(table =>
                    {
                        table.ColumnsDefinition(columns =>
                        {
                            columns.ConstantColumn(120);
                            columns.RelativeColumn();
                        });

                        table.Header(header =>
                        {
                            header.Cell().Element(CellStyle).Text("Fecha");
                            header.Cell().Element(CellStyle).Text("Ingresos");
                        });

                        foreach (var row in data)
                        {
                            table.Cell().Element(CellStyle).Text(row.Fecha.ToString("yyyy-MM-dd"));
                            table.Cell().Element(CellStyle).Text(row.TotalIngresos.ToString("C"));
                        }

                        static IContainer CellStyle(IContainer c) => c.Padding(5).BorderBottom(1).BorderColor(Colors.Grey.Lighten2);
                    });
                    page.Footer().AlignCenter().Text($"Generado con Parqueadero - {DateTime.UtcNow:yyyy-MM-dd HH:mm}").FontSize(8).FontColor(Colors.Grey.Medium);
                });
            }).GeneratePdf();

            return File(pdf, "application/pdf", $"report_{DateTime.UtcNow:yyyyMMddHHmm}.pdf");
        }

        [HttpGet]
        public async Task<IActionResult> ExportDistributionCsv(int parqueaderoId, DateTime date)
        {
            var data = await _reporting.ObtenerDistribucionVehiculosPorTipoAsync(parqueaderoId, date);
            var csv = "Tipo,Cantidad,Porcentaje,Fecha\n" + string.Join('\n', data.Select(d => $"{d.Tipo},{d.Cantidad},{d.PorcentajeTotal.ToString(System.Globalization.CultureInfo.InvariantCulture)},{d.Fecha:yyyy-MM-dd}"));
            var bytes = System.Text.Encoding.UTF8.GetBytes(csv);
            return File(bytes, "text/csv", $"distribution_{date:yyyyMMdd}.csv");
        }

        [HttpGet]
        public async Task<IActionResult> ExportDistributionPdf(int parqueaderoId, DateTime date)
        {
            var data = await _reporting.ObtenerDistribucionVehiculosPorTipoAsync(parqueaderoId, date);

            var pdf = Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Margin(20);
                    page.Size(PageSizes.A4);
                    page.Header().Text($"Distribución por tipo - {date:yyyy-MM-dd}").FontSize(14).SemiBold();
                    page.Content().Table(table =>
                    {
                        table.ColumnsDefinition(columns =>
                        {
                            columns.ConstantColumn(200);
                            columns.RelativeColumn();
                            columns.RelativeColumn();
                        });

                        table.Header(header =>
                        {
                            header.Cell().Element(CellStyle).Text("Tipo");
                            header.Cell().Element(CellStyle).Text("Cantidad");
                            header.Cell().Element(CellStyle).Text("Porcentaje");
                        });

                        foreach (var row in data)
                        {
                            table.Cell().Element(CellStyle).Text(row.Tipo);
                            table.Cell().Element(CellStyle).Text(row.Cantidad.ToString());
                            table.Cell().Element(CellStyle).Text(row.PorcentajeTotal.ToString("F2") + "%");
                        }

                        static IContainer CellStyle(IContainer c) => c.Padding(5).BorderBottom(1).BorderColor(Colors.Grey.Lighten2);
                    });
                    page.Footer().AlignCenter().Text($"Generado: {DateTime.UtcNow:yyyy-MM-dd HH:mm}").FontSize(8).FontColor(Colors.Grey.Medium);
                });
            }).GeneratePdf();

            return File(pdf, "application/pdf", $"distribution_{date:yyyyMMdd}.pdf");
        }

        [HttpGet]
        public async Task<IActionResult> ExportZoneCsv(int parqueaderoId)
        {
            var data = await _reporting.ObtenerDistribucionVehiculosPorZonaAsync(parqueaderoId);
            var csv = "ZonaId,Nombre,Piso,Vehiculos,Capacidad,Porcentaje,Fecha\n" + string.Join('\n', data.Select(z => $"{z.ZonaId},{z.NombreZona},{z.Piso},{z.VehiculosActuales},{z.CapacidadZona},{z.PorcentajeOcupacion.ToString(System.Globalization.CultureInfo.InvariantCulture)},{z.Fecha:yyyy-MM-dd}"));
            var bytes = System.Text.Encoding.UTF8.GetBytes(csv);
            return File(bytes, "text/csv", $"zones_{DateTime.UtcNow:yyyyMMdd}.csv");
        }

        [HttpGet]
        public async Task<IActionResult> ExportZonePdf(int parqueaderoId)
        {
            var data = await _reporting.ObtenerDistribucionVehiculosPorZonaAsync(parqueaderoId);

            var pdf = Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Margin(20);
                    page.Size(PageSizes.A4);
                    page.Header().Text($"Distribución por zona - {DateTime.UtcNow:yyyy-MM-dd}").FontSize(14).SemiBold();
                    page.Content().Table(table =>
                    {
                        table.ColumnsDefinition(columns =>
                        {
                            columns.ConstantColumn(60);
                            columns.RelativeColumn();
                            columns.ConstantColumn(60);
                            columns.ConstantColumn(60);
                        });

                        table.Header(header =>
                        {
                            header.Cell().Element(CellStyle).Text("Zona");
                            header.Cell().Element(CellStyle).Text("Nombre");
                            header.Cell().Element(CellStyle).Text("Vehiculos");
                            header.Cell().Element(CellStyle).Text("% Ocup");
                        });

                        foreach (var row in data)
                        {
                            table.Cell().Element(CellStyle).Text(row.ZonaId.ToString());
                            table.Cell().Element(CellStyle).Text(row.NombreZona);
                            table.Cell().Element(CellStyle).Text(row.VehiculosActuales.ToString());
                            table.Cell().Element(CellStyle).Text(row.PorcentajeOcupacion.ToString("F2") + "%");
                        }

                        static IContainer CellStyle(IContainer c) => c.Padding(5).BorderBottom(1).BorderColor(Colors.Grey.Lighten2);
                    });
                    page.Footer().AlignCenter().Text($"Generado: {DateTime.UtcNow:yyyy-MM-dd HH:mm}").FontSize(8).FontColor(Colors.Grey.Medium);
                });
            }).GeneratePdf();

            return File(pdf, "application/pdf", $"zones_{DateTime.UtcNow:yyyyMMdd}.pdf");
        }

        [HttpGet]
        public async Task<IActionResult> ExportDashboardCsv(int parqueaderoId)
        {
            var d = await _reporting.ObtenerDashboardParqueaderoAsync(parqueaderoId);
            var entries = new List<string>
            {
                $"CapacidadTotal,{d.CapacidadTotal}",
                $"VehiculosActuales,{d.VehiculosActuales}",
                $"PorcentajeOcupacion,{d.PorcentajeOcupacion.ToString(System.Globalization.CultureInfo.InvariantCulture)}",
                $"IngresoHoy,{d.IngresoHoy.ToString(System.Globalization.CultureInfo.InvariantCulture)}",
                $"ReservasActivas,{d.ReservasActivas}"
            };
            var csv = "Key,Value\n" + string.Join('\n', entries);
            var bytes = System.Text.Encoding.UTF8.GetBytes(csv);
            return File(bytes, "text/csv", $"dashboard_{DateTime.UtcNow:yyyyMMdd}.csv");
        }

        [HttpGet]
        public async Task<IActionResult> ExportDashboardPdf(int parqueaderoId)
        {
            var d = await _reporting.ObtenerDashboardParqueaderoAsync(parqueaderoId);

            var pdf = Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Margin(20);
                    page.Size(PageSizes.A4);
                    page.Header().Text($"Dashboard Parqueadero - {d.NombreParqueadero}").FontSize(14).SemiBold();
                    page.Content().Column(column =>
                    {
                        column.Item().Text($"Capacidad total: {d.CapacidadTotal}").FontSize(12);
                        column.Item().Text($"Vehículos actuales: {d.VehiculosActuales}").FontSize(12);
                        column.Item().Text($"% Ocupación: {d.PorcentajeOcupacion}%").FontSize(12);
                        column.Item().Text($"Ingreso hoy: {d.IngresoHoy:C}").FontSize(12);
                        column.Item().Text($"Reservas activas: {d.ReservasActivas}").FontSize(12);
                    });
                    page.Footer().AlignCenter().Text($"Generado: {DateTime.UtcNow:yyyy-MM-dd HH:mm}").FontSize(8).FontColor(Colors.Grey.Medium);
                });
            }).GeneratePdf();

            return File(pdf, "application/pdf", $"dashboard_{DateTime.UtcNow:yyyyMMdd}.pdf");
        }
    }
}
