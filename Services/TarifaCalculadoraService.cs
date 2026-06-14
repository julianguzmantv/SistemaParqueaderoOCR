using Parqueadero.Models;
using Parqueadero.Services.Interfaces;

namespace Parqueadero.Services;

/// <summary>
/// Service for calculating parking tariffs with support for:
/// - Time-based pricing (hourly rates by vehicle type)
/// - Peak hour surcharges (18-22 = +20%, 22-06 = +40%)
/// - Vehicle type multipliers (Moto 1.0, Auto 1.2, Camioneta 1.5, Camion 1.8)
/// - Discount coupons with percentage reduction
/// - Special plans with flat pricing
/// </summary>
public class TarifaCalculadoraService : ITarifaCalculadoraService
{
    private readonly ILogger<TarifaCalculadoraService> _logger;

    // Peak hour surcharge configuration
    private const decimal SobreCargaPorcentajeMañana = 0.20m; // +20% 06:00-09:00
    private const decimal SobreCargaPorcentajeTarde = 0.20m;  // +20% 17:00-22:00
    private const decimal SobreCargaPorcentajeNoche = 0.40m;  // +40% 22:00-06:00

    // Minimum charge
    private const decimal MontoMinimo = 3000m; // Minimum charge in currency units

    public TarifaCalculadoraService(ILogger<TarifaCalculadoraService> logger)
    {
        _logger = logger;
    }

    public async Task<CalculoTarifa> CalcularTarifaAsync(
        Reserva reserva,
        Tarifa tarifa,
        Descuento? descuento = null,
        PlanEspecial? planEspecial = null)
    {
        return await Task.Run(() =>
        {
            var calculo = new CalculoTarifa();

            try
            {
                // If Plan Especial applies, use fixed pricing
                if (planEspecial is { Costo: > 0 } pe)
                {
                    _logger.LogInformation("Applying Plan Especial pricing: {PlanNombre}", pe.Nombre);
                    calculo.MontoBruto = pe.Costo;
                    calculo.Subtotal = pe.Costo;
                    calculo.TipoDescuento = "PlanEspecial";
                    calculo.Total = pe.Costo;
                    calculo.Detalles = $"Plan Especial: {pe.Nombre} - {pe.Costo:C}";
                    return calculo;
                }

                // Calculate hours parked
                var horaSalida = reserva.HoraSalida ?? DateTime.UtcNow;
                var duracion = horaSalida - reserva.HoraEntrada;
                calculo.Horas = Convert.ToDecimal(duracion.TotalHours);

                // Ensure minimum of 0.5 hours
                if (calculo.Horas < 0.5m)
                    calculo.Horas = 0.5m;

                // Get vehicle type multiplier
                calculo.FactorTipoVehiculo = ObtenerFactorTipoVehiculo(reserva.Vehiculo?.TipoVehiculo ?? TipoVehiculo.Auto);

                // Calculate base charge
                calculo.MontoBruto = CalcularCargoPorTiempo(
                    calculo.Horas,
                    reserva.Vehiculo?.TipoVehiculo ?? TipoVehiculo.Auto,
                    tarifa.ValorPorHora);

                // Apply surcharge for peak hours
                var sobreCargaPct = CalcularSobreCargaPorHora(reserva.HoraEntrada, horaSalida);
                calculo.SobreCargaPorcentaje = sobreCargaPct;
                calculo.MontoSobreCarga = calculo.MontoBruto * sobreCargaPct;
                calculo.Subtotal = calculo.MontoBruto + calculo.MontoSobreCarga;

                // Apply minimum charge if applicable
                if (calculo.Subtotal < MontoMinimo)
                {
                    calculo.Subtotal = MontoMinimo;
                }

                // Apply discount
                calculo.PorcentajeDescuento = CalcularDescuento(descuento, calculo.Subtotal);
                if (calculo.PorcentajeDescuento > 0)
                {
                    calculo.MontoDescuento = calculo.Subtotal * (calculo.PorcentajeDescuento / 100);
                    calculo.TipoDescuento = "Codigo";
                }

                // Calculate final total
                calculo.Total = calculo.Subtotal - calculo.MontoDescuento;

                // Build details
                calculo.Detalles = BuildDetalles(reserva, calculo, tarifa);

                _logger.LogInformation(
                    "Tariff calculated: {Horas}h, Base={Base:C}, Surcharge={Surcharge:C}, Discount={Discount:C}, Total={Total:C}",
                    calculo.Horas, calculo.MontoBruto, calculo.MontoSobreCarga, calculo.MontoDescuento, calculo.Total);

                return calculo;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error calculating tariff for reservation {ReservaId}", reserva.Id);
                throw;
            }
        });
    }

    public decimal CalcularCargoPorTiempo(decimal horas, TipoVehiculo tipoVehiculo, decimal tarifaPorHora)
    {
        var factor = ObtenerFactorTipoVehiculo(tipoVehiculo);
        return Math.Round(horas * tarifaPorHora * factor, 2);
    }

    public decimal CalcularSobreCargaPorHora(DateTime horaEntrada, DateTime horaSalida)
    {
        var sobreCarga = 0.0m;

        // Check each hour in the reservation period
        for (var actual = horaEntrada; actual < horaSalida; actual = actual.AddHours(1))
        {
            var hora = actual.Hour;

            // Peak hours: 06:00-09:00 (+20%), 17:00-22:00 (+20%), 22:00-06:00 (+40%)
            if ((hora >= 6 && hora < 9) || (hora >= 17 && hora < 22))
            {
                sobreCarga = Math.Max(sobreCarga, SobreCargaPorcentajeMañana);
            }
            else if (hora >= 22 || hora < 6)
            {
                sobreCarga = Math.Max(sobreCarga, SobreCargaPorcentajeNoche);
            }
        }

        return sobreCarga;
    }

    public decimal CalcularDescuento(Descuento? descuento, decimal montoBruto)
    {
        if (!EsDescuentoValido(descuento))
            return 0;

        // Cap discount percentage at 100
        return Math.Min(descuento!.Porcentaje, 100);
    }

    public decimal ObtenerFactorTipoVehiculo(TipoVehiculo tipoVehiculo)
    {
        return tipoVehiculo switch
        {
            TipoVehiculo.Moto => 1.0m,
            TipoVehiculo.Auto => 1.2m,
            TipoVehiculo.Camioneta => 1.5m,
            TipoVehiculo.Camion => 1.8m,
            _ => 1.0m
        };
    }

    public bool EsDescuentoValido(Descuento? descuento)
    {
        if (descuento == null)
            return false;

        // Check if not expired and has valid percentage
        return descuento.FechaExpiracion >= DateTime.UtcNow &&
               descuento.Porcentaje > 0 &&
               !string.IsNullOrWhiteSpace(descuento.Codigo);
    }

    public bool EsPlanEspecialValido(PlanEspecial? planEspecial)
    {
        return planEspecial != null && planEspecial.Costo > 0;
    }

    private static string BuildDetalles(Reserva reserva, CalculoTarifa calculo, Tarifa tarifa)
    {
        var lines = new List<string>
        {
            $"Entrada: {reserva.HoraEntrada:g}",
            $"Salida: {reserva.HoraSalida:g}",
            $"Duración: {calculo.Horas:F2} horas",
            $"Tipo vehículo: {reserva.Vehiculo?.TipoVehiculo} (factor {calculo.FactorTipoVehiculo}x)",
            $"Tarifa base: ${tarifa.ValorPorHora:F0}/hora",
            $"Cargo base: ${calculo.MontoBruto:F2}",
        };

        if (calculo.MontoSobreCarga > 0)
        {
            lines.Add($"Sobrecarga ({calculo.SobreCargaPorcentaje * 100:F0}%): ${calculo.MontoSobreCarga:F2}");
        }

        lines.Add($"Subtotal: ${calculo.Subtotal:F2}");

        if (calculo.MontoDescuento > 0)
        {
            lines.Add($"Descuento ({calculo.PorcentajeDescuento:F0}%): -${calculo.MontoDescuento:F2}");
        }

        lines.Add($"TOTAL: ${calculo.Total:F2}");

        return string.Join("\n", lines);
    }
}
