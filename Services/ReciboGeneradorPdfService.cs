using System;
using System.Net.Http;
using System.Threading.Tasks;
using QuestPDF.Fluent;
using QuestPDF.Infrastructure;
using Parqueadero.Models;
using Parqueadero.Services.Interfaces;

namespace Parqueadero.Services;

/// <summary>
/// Service for generating PDF receipts/invoices using QuestPDF
/// Creates professional, detailed parking charge receipts
/// </summary>
public class ReciboGeneradorPdfService : IReciboGeneradorPdfService
{
    private readonly ILogger<ReciboGeneradorPdfService> _logger;

    // Receipt styling constants
    private const string CompanyName = "Sistema de Parqueaderos Parking Unillanos";
    private const string CompanyPhone = "+57 (1) 1234-5678";
    private const string CompanyEmail = "facturacion@estacionamiento.com";
    private const string CompanyAddress = "Villavicencio, Colombia";
    private const string CompanyLogoUrl = "https://siau.unillanos.edu.co:8443/ORION/Login/img/logoUnillanos.png";
    private static readonly HttpClient _httpClient = new HttpClient();

    public ReciboGeneradorPdfService(ILogger<ReciboGeneradorPdfService> logger)
    {
        _logger = logger;
    }

    // Enable QuestPDF debugging when developer sets environment variable QUESTPDF_DEBUG=1
    static ReciboGeneradorPdfService()
    {
        try
        {
            var dbg = Environment.GetEnvironmentVariable("QUESTPDF_DEBUG");
            if (!string.IsNullOrEmpty(dbg) && dbg == "1")
            {
                QuestPDF.Settings.EnableDebugging = true;
            }
        }
        catch
        {
            // ignore in case environment access is restricted
        }
    }

    public async Task<byte[]> GenerarReciboAsync(Cobro cobro)
    {
        // Download logo (best-effort) before creating the document
        byte[]? logoBytes = null;
        try
        {
            logoBytes = await _httpClient.GetByteArrayAsync(CompanyLogoUrl);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "No se pudo descargar el logo desde {LogoUrl}", CompanyLogoUrl);
        }

        return await Task.Run(() =>
        {
            try
            {
                var pdf = Document.Create(container =>
                {
                    container.Page(page =>
                    {
                        page.Margin(20);

                        page.Header().Element(c => BuildHeader(c, logoBytes));

                        page.Content().Column(column =>
                        {
                            column.Spacing(10);

                            // Invoice Number and Date
                            column.Item().Row(row =>
                            {
                                row.RelativeItem().Column(col =>
                                {
                                    col.Item().Text("RECIBO DE PAGO").FontSize(16).Bold().FontColor("000000");
                                    col.Item().Text($"Número: {cobro.Id:D6}").FontSize(10).FontColor("6B6B6B");
                                    col.Item().Text($"Fecha: {cobro.FechaCobro:dd/MM/yyyy HH:mm:ss}").FontSize(10).FontColor("6B6B6B");
                                });

                                row.RelativeItem().Column(col =>
                                {
                                    col.Item().AlignRight().Text($"Total: ${cobro.Total:F2}").FontSize(14).Bold().FontColor("0B5394");
                                });
                            });

                            column.Item().LineHorizontal(1);

                            // Customer Information
                            column.Item().Column(col =>
                            {
                                col.Item().Text("INFORMACIÓN DEL CLIENTE").FontSize(11).Bold().Underline();
                                col.Item().Text($"Nombre: {cobro.Reserva?.Usuario?.Nombre ?? "N/A"}").FontSize(10);
                                col.Item().Text($"Email: {cobro.Reserva?.Usuario?.Correo ?? "N/A"}").FontSize(10);
                            });

                            column.Item().LineHorizontal(1);

                            // Parking Details
                            column.Item().Column(col =>
                            {
                                col.Item().Text("DETALLES DEL ESTACIONAMIENTO").FontSize(11).Bold().Underline();
                                col.Item().Text($"Placa: {cobro.Reserva?.Vehiculo?.Placa ?? "N/A"}").FontSize(10);
                                col.Item().Text($"Tipo: {cobro.Reserva?.Vehiculo?.TipoVehiculo.ToString() ?? "N/A"}").FontSize(10);
                                col.Item().Text($"Zona: {cobro.Reserva?.Zona?.Nombre ?? "N/A"}").FontSize(10);
                                var entrada = cobro.Reserva?.HoraEntrada.ToString("dd/MM/yyyy HH:mm:ss") ?? "N/A";
                                var salida = cobro.Reserva?.HoraSalida?.ToString("dd/MM/yyyy HH:mm:ss") ?? "N/A";
                                col.Item().Text($"Entrada: {entrada}").FontSize(10);
                                col.Item().Text($"Salida: {salida}").FontSize(10);
                            });

                            column.Item().LineHorizontal(1);

                            // Charge Breakdown
                            column.Item().Column(col =>
                            {
                                col.Item().Text("DESGLOSE DEL COBRO").FontSize(11).Bold().Underline();

                                col.Item().Row(row =>
                                {
                                    row.RelativeItem(2).Text("Concepto").FontSize(9).Bold();
                                    row.RelativeItem(1).Text("Valor").FontSize(9).Bold().AlignRight();
                                });

                                col.Item().Row(row =>
                                {
                                    var tarifaText = $"Tarifa base ({cobro.Tarifa?.ValorPorHora:F0}/hora)";
                                    if (cobro.Descuento != null)
                                        tarifaText += $" - Desc {cobro.Descuento.Porcentaje}%";

                                    row.RelativeItem(2).Text(tarifaText).FontSize(9);
                                    row.RelativeItem(1).Text($"${cobro.Total:F2}").FontSize(9).AlignRight();
                                });

                                if (cobro.Descuento != null)
                                {
                                    col.Item().Row(row =>
                                    {
                                        row.RelativeItem(2).Text($"Descuento: {cobro.Descuento.Nombre} ({cobro.Descuento.Porcentaje}%)").FontSize(9);
                                        var descuentoMonto = cobro.Total * (cobro.Descuento.Porcentaje / 100);
                                        row.RelativeItem(1).Text($"-${descuentoMonto:F2}").FontSize(9).AlignRight().FontColor("C00000");
                                    });
                                }

                                col.Item().LineHorizontal(1);

                                col.Item().Row(row =>
                                {
                                    row.RelativeItem(2).Text("TOTAL A PAGAR").FontSize(10).Bold();
                                    row.RelativeItem(1).Text($"${cobro.Total:F2}").FontSize(11).Bold().AlignRight().FontColor("0B5394");
                                });
                            });

                            column.Item().LineHorizontal(1);

                            // Footer
                            column.Item().Column(col =>
                            {
                                col.Item().Text("Gracias por utilizar nuestro servicio Parking Unillanos").FontSize(9).AlignCenter().Italic().FontColor("6B6B6B");
                                col.Item().Text("Este recibo es válido como comprobante de pago").FontSize(8).AlignCenter().FontColor("6B6B6B");
                            });
                        });

                        page.Footer().AlignCenter().Column(col =>
                        {
                            col.Item().Text($"Recibo #{cobro.Id:D6} - {DateTime.Now:dd/MM/yyyy HH:mm}").FontSize(8).FontColor("6B6B6B");
                        });
                    });
                }).GeneratePdf();

                _logger.LogInformation("PDF receipt generated for charge {CobroId}", cobro.Id);
                return pdf;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error generating PDF receipt for charge {CobroId}", cobro.Id);
                throw;
            }
        });
    }

    public async Task<byte[]> GenerarReciboConDetallesAsync(Cobro cobro, CalculoTarifa calculo)
    {
        // Download logo (best-effort)
        byte[]? logoBytes = null;
        try
        {
            logoBytes = await _httpClient.GetByteArrayAsync(CompanyLogoUrl);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "No se pudo descargar el logo desde {LogoUrl}", CompanyLogoUrl);
        }

        return await Task.Run(() =>
        {
            try
            {
                var pdf = Document.Create(container =>
                {
                    container.Page(page =>
                    {
                        page.Margin(20);

                        page.Header().Element(c => BuildHeader(c, logoBytes));

                        page.Content().Column(column =>
                        {
                            column.Spacing(10);

                            // Invoice Header
                            column.Item().Row(row =>
                            {
                                row.RelativeItem().Column(col =>
                                {
                                    col.Item().Text("RECIBO DETALLADO").FontSize(16).Bold().FontColor("000000");
                                    col.Item().Text($"Número: {cobro.Id:D6}").FontSize(10).FontColor("6B6B6B");
                                    col.Item().Text($"Fecha: {cobro.FechaCobro:dd/MM/yyyy HH:mm:ss}").FontSize(10).FontColor("6B6B6B");
                                });

                                row.RelativeItem().Column(col =>
                                {
                                    col.Item().AlignRight().Text($"Total: ${cobro.Total:F2}").FontSize(14).Bold().FontColor("0B5394");
                                });
                            });

                            column.Item().LineHorizontal(1);

                            // Customer Info
                            column.Item().Row(row =>
                            {
                                row.RelativeItem().Column(col =>
                                {
                                    col.Item().Text("CLIENTE").FontSize(10).Bold();
                                    col.Item().Text(cobro.Reserva?.Usuario?.Nombre ?? "N/A").FontSize(9);
                                    col.Item().Text(cobro.Reserva?.Usuario?.Correo ?? "N/A").FontSize(9).FontColor("6B6B6B");
                                });

                                row.RelativeItem().Column(col =>
                                {
                                    col.Item().Text("VEHÍCULO").FontSize(10).Bold();
                                    col.Item().Text($"Placa: {cobro.Reserva?.Vehiculo?.Placa ?? "N/A"}").FontSize(9);
                                    col.Item().Text($"Tipo: {cobro.Reserva?.Vehiculo?.TipoVehiculo.ToString() ?? "N/A"}").FontSize(9);
                                });
                            });

                            column.Item().LineHorizontal(1);

                            // Parking Session Details
                            column.Item().Column(col =>
                            {
                                col.Item().Text("SESIÓN DE ESTACIONAMIENTO").FontSize(11).Bold().Underline();

                                col.Item().Row(row =>
                                {
                                    row.RelativeItem().Text($"Entrada: {cobro.Reserva?.HoraEntrada:dd/MM/yyyy HH:mm:ss}").FontSize(9);
                                    row.RelativeItem().Text($"Salida: {cobro.Reserva?.HoraSalida:dd/MM/yyyy HH:mm:ss}").FontSize(9);
                                });

                                col.Item().Text($"Duración: {(cobro.Reserva?.HoraSalida.HasValue == true ? (cobro.Reserva.HoraSalida.Value - cobro.Reserva.HoraEntrada).TotalHours : 0):F2} horas").FontSize(9).Bold();
                            });

                            column.Item().LineHorizontal(1);

                            // Detailed Calculation
                            column.Item().Column(col =>
                            {
                                col.Item().Text("CÁLCULO DETALLADO").FontSize(11).Bold().Underline();

                                col.Item().Row(row =>
                                {
                                    row.RelativeItem(2).Text("Concepto").FontSize(9).Bold();
                                    row.RelativeItem(1).Text("Valor").FontSize(9).Bold().AlignRight();
                                });

                                col.Item().Row(row =>
                                {
                                    var tarifaLinea = $"Tarifa base ({calculo.Horas:F2}h × ${cobro.Tarifa?.ValorPorHora:F0}/h × {calculo.FactorTipoVehiculo}x)";
                                    if (calculo.PorcentajeDescuento > 0)
                                        tarifaLinea += $" - Desc {calculo.PorcentajeDescuento}%";

                                    row.RelativeItem(2).Text(tarifaLinea).FontSize(9);
                                    row.RelativeItem(1).Text($"${calculo.MontoBruto:F2}").FontSize(9).AlignRight();
                                });

                                if (calculo.MontoSobreCarga > 0)
                                {
                                    col.Item().Row(row =>
                                    {
                                        row.RelativeItem(2).Text($"Sobrecarga ({calculo.SobreCargaPorcentaje * 100:F0}% - Horas pico)").FontSize(9);
                                        row.RelativeItem(1).Text($"${calculo.MontoSobreCarga:F2}").FontSize(9).AlignRight();
                                    });
                                }

                                col.Item().Row(row =>
                                {
                                    row.RelativeItem(2).Text("Subtotal").FontSize(9).Bold();
                                    row.RelativeItem(1).Text($"${calculo.Subtotal:F2}").FontSize(9).Bold().AlignRight();
                                });

                                if (calculo.MontoDescuento > 0)
                                {
                                    col.Item().Row(row =>
                                    {
                                        row.RelativeItem(2).Text($"Descuento ({calculo.TipoDescuento} {calculo.PorcentajeDescuento}%)").FontSize(9);
                                        row.RelativeItem(1).Text($"-${calculo.MontoDescuento:F2}").FontSize(9).AlignRight().FontColor("C00000");
                                    });
                                }

                                col.Item().LineHorizontal(1);

                                col.Item().Row(row =>
                                {
                                    row.RelativeItem(2).Text("TOTAL A PAGAR").FontSize(11).Bold();
                                    row.RelativeItem(1).Text($"${cobro.Total:F2}").FontSize(12).Bold().AlignRight().FontColor("0B5394");
                                });
                            });

                            column.Item().LineHorizontal(1);

                            // Notes
                            column.Item().Text(calculo.Detalles).FontSize(8).FontColor("6B6B6B");

                            column.Item().Text("Gracias por usar nuestro servicio").FontSize(9).AlignCenter().Italic();
                        });

                        page.Footer().AlignCenter().Text($"Recibo #{cobro.Id:D6}").FontSize(8).FontColor("6B6B6B");
                    });
                }).GeneratePdf();

                _logger.LogInformation("Detailed PDF receipt generated for charge {CobroId}", cobro.Id);
                return pdf;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error generating detailed PDF receipt for charge {CobroId}", cobro.Id);
                throw;
            }
        });
    }

    public async Task<byte[]> GenerarLoteRecibosAsync(IEnumerable<Cobro> cobros)
    {
        // Download logo (best-effort)
        byte[]? logoBytes = null;
        try
        {
            logoBytes = await _httpClient.GetByteArrayAsync(CompanyLogoUrl);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "No se pudo descargar el logo desde {LogoUrl}", CompanyLogoUrl);
        }

        return await Task.Run(() =>
        {
            try
            {
                var cobroList = cobros.ToList();

                var pdf = Document.Create(container =>
                {
                    container.Page(page =>
                    {
                        page.Margin(20);
                        page.Header().Element(c => BuildHeader(c, logoBytes));

                        page.Content().Column(column =>
                        {
                            column.Spacing(5);

                            column.Item().Text($"LOTE DE RECIBOS - {DateTime.Now:dd/MM/yyyy}").FontSize(16).Bold().AlignCenter();
                            column.Item().Text($"Total de recibos: {cobroList.Count}").FontSize(11).AlignCenter();
                            column.Item().Text($"Monto total: ${cobroList.Sum(c => c.Total):F2}").FontSize(11).AlignCenter().Bold().FontColor("0B5394");

                            column.Item().LineHorizontal(1);

                            // Table header
                            column.Item().Row(row =>
                            {
                                row.RelativeItem().Text("Recibo #").FontSize(9).Bold();
                                row.RelativeItem().Text("Fecha").FontSize(9).Bold();
                                row.RelativeItem().Text("Placa").FontSize(9).Bold();
                                row.RelativeItem().Text("Cliente").FontSize(9).Bold();
                                row.RelativeItem().Text("Monto").FontSize(9).Bold().AlignRight();
                            });

                            column.Item().LineHorizontal(1);

                            // Rows
                            foreach (var cobro in cobroList)
                            {
                                column.Item().Row(row =>
                                {
                                    row.RelativeItem().Text($"{cobro.Id:D6}").FontSize(8);
                                    row.RelativeItem().Text(cobro.FechaCobro.ToString("dd/MM")).FontSize(8);
                                    row.RelativeItem().Text(cobro.Reserva?.Vehiculo?.Placa ?? "-").FontSize(8);
                                    row.RelativeItem().Text(cobro.Reserva?.Usuario?.Nombre ?? "-").FontSize(8);
                                    row.RelativeItem().Text($"${cobro.Total:F2}").FontSize(8).AlignRight();
                                });
                            }

                            column.Item().LineHorizontal(1);

                            column.Item().Row(row =>
                            {
                                row.RelativeItem(3).Text("TOTAL").FontSize(10).Bold();
                                row.RelativeItem().Text($"${cobroList.Sum(c => c.Total):F2}").FontSize(10).Bold().AlignRight().FontColor("0B5394");
                            });
                        });

                        page.Footer().AlignCenter().Text($"Generado: {DateTime.Now:dd/MM/yyyy HH:mm}").FontSize(8).FontColor("6B6B6B");
                    });
                }).GeneratePdf();

                _logger.LogInformation("Batch PDF receipts generated for {Count} charges", cobroList.Count);
                return pdf;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error generating batch PDF receipts");
                throw;
            }
        });
    }

    private void BuildHeader(IContainer container, byte[]? logoBytes)
    {
        // Use a fixed-size logo area and FitArea to avoid conflicting width/height constraints
        container.Row(row =>
        {
            if (logoBytes != null)
            {
                row.ConstantItem(120).Height(60).Element(e => e.Image(logoBytes).FitArea());
            }

            row.RelativeItem().Column(column =>
            {
                column.Item().Text(CompanyName).FontSize(14).Bold().FontColor("000000");
                column.Item().Text($"{CompanyAddress} | {CompanyPhone} | {CompanyEmail}").FontSize(9).FontColor("6B6B6B");
            });
        });
    }
}
