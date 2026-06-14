using Parqueadero.Models;

namespace Parqueadero.Services.Interfaces;

/// <summary>
/// Interface for calculating parking tariffs with support for:
/// - Time-based pricing (hourly rates by vehicle type)
/// - Surcharges (peak hours, late fees)
/// - Discounts (Plan Especial, Código discount)
/// - Minimum charges
/// </summary>
public interface ITarifaCalculadoraService
{
    /// <summary>
    /// Calculate total charge for a parking reservation
    /// </summary>
    /// <param name="reserva">Parking reservation with entry/exit times</param>
    /// <param name="tarifa">Base tariff for the vehicle type</param>
    /// <param name="descuento">Optional discount coupon</param>
    /// <param name="planEspecial">Optional special plan with fixed pricing</param>
    /// <returns>CalculoTarifa with breakdown of charges</returns>
    Task<CalculoTarifa> CalcularTarifaAsync(
        Reserva reserva,
        Tarifa tarifa,
        Descuento? descuento = null,
        PlanEspecial? planEspecial = null);

    /// <summary>
    /// Calculate charge based on time duration and vehicle type
    /// </summary>
    /// <param name="horas">Number of hours parked</param>
    /// <param name="tipoVehiculo">Vehicle type for base rate</param>
    /// <param name="tarifaPorHora">Base hourly rate</param>
    /// <returns>Base charge amount</returns>
    decimal CalcularCargoPorTiempo(decimal horas, TipoVehiculo tipoVehiculo, decimal tarifaPorHora);

    /// <summary>
    /// Apply surcharge multiplier based on time of day
    /// </summary>
    /// <param name="horaEntrada">Entry time</param>
    /// <param name="horaSalida">Exit time</param>
    /// <returns>Surcharge multiplier (1.0 = no surcharge, 1.2 = 20% surcharge)</returns>
    decimal CalcularSobreCargaPorHora(DateTime horaEntrada, DateTime horaSalida);

    /// <summary>
    /// Calculate applicable discount percentage
    /// </summary>
    /// <param name="descuento">Discount object with percentage</param>
    /// <param name="montoBruto">Gross amount before discount</param>
    /// <returns>Discount percentage to apply (0-100)</returns>
    decimal CalcularDescuento(Descuento? descuento, decimal montoBruto);

    /// <summary>
    /// Get surcharge factor for vehicle type (larger vehicles cost more)
    /// </summary>
    /// <param name="tipoVehiculo">Vehicle type</param>
    /// <returns>Multiplier for vehicle type (1.0 for Moto, up to 1.8 for Camion)</returns>
    decimal ObtenerFactorTipoVehiculo(TipoVehiculo tipoVehiculo);

    /// <summary>
    /// Check if a discount coupon is valid and applicable
    /// </summary>
    /// <param name="descuento">Discount to validate</param>
    /// <returns>True if discount is valid (not expired and percentage > 0)</returns>
    bool EsDescuentoValido(Descuento? descuento);

    /// <summary>
    /// Check if a Plan Especial is active and applicable
    /// </summary>
    /// <param name="planEspecial">Plan to validate</param>
    /// <returns>True if plan is valid</returns>
    bool EsPlanEspecialValido(PlanEspecial? planEspecial);
}
