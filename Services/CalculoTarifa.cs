namespace Parqueadero.Services;

/// <summary>
/// DTO for tariff calculation breakdown
/// Shows all components of the final charge
/// </summary>
public class CalculoTarifa
{
    /// <summary>
    /// Number of hours (or fractional hours) parked
    /// </summary>
    public decimal Horas { get; set; }

    /// <summary>
    /// Base charge before surcharges: horas * tariffPorHora * factorTipoVehiculo
    /// </summary>
    public decimal MontoBruto { get; set; }

    /// <summary>
    /// Surcharge multiplier applied (peak hours, late fees, etc)
    /// </summary>
    public decimal SobreCargaPorcentaje { get; set; }

    /// <summary>
    /// Amount added due to surcharge
    /// </summary>
    public decimal MontoSobreCarga { get; set; }

    /// <summary>
    /// Subtotal after surcharge: MontoBruto + MontoSobreCarga
    /// </summary>
    public decimal Subtotal { get; set; }

    /// <summary>
    /// Discount percentage applied (from coupon)
    /// </summary>
    public decimal PorcentajeDescuento { get; set; }

    /// <summary>
    /// Amount removed due to discount
    /// </summary>
    public decimal MontoDescuento { get; set; }

    /// <summary>
    /// Type of discount applied: "Codigo", "PlanEspecial", or "Ninguno"
    /// </summary>
    public string TipoDescuento { get; set; } = "Ninguno";

    /// <summary>
    /// Final amount to pay after all adjustments
    /// </summary>
    public decimal Total { get; set; }

    /// <summary>
    /// Vehicle type surcharge multiplier applied
    /// </summary>
    public decimal FactorTipoVehiculo { get; set; } = 1.0m;

    /// <summary>
    /// Detailed breakdown for logging/display
    /// </summary>
    public string Detalles { get; set; } = string.Empty;
}
