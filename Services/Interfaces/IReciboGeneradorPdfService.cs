using Parqueadero.Models;

namespace Parqueadero.Services.Interfaces;

/// <summary>
/// Interface for generating PDF receipts/invoices for parking charges
/// </summary>
public interface IReciboGeneradorPdfService
{
    /// <summary>
    /// Generate a detailed PDF receipt for a charge
    /// </summary>
    /// <param name="cobro">Charge record with all details</param>
    /// <returns>PDF file as byte array</returns>
    Task<byte[]> GenerarReciboAsync(Cobro cobro);

    /// <summary>
    /// Generate a PDF receipt with tariff breakdown (for debugging/reporting)
    /// </summary>
    /// <param name="cobro">Charge record</param>
    /// <param name="calculo">Detailed tariff calculation breakdown</param>
    /// <returns>PDF file as byte array</returns>
    Task<byte[]> GenerarReciboConDetallesAsync(Cobro cobro, CalculoTarifa calculo);

    /// <summary>
    /// Generate a collection of receipts as a single PDF (batch invoicing)
    /// </summary>
    /// <param name="cobros">Collection of charges to invoice</param>
    /// <returns>PDF file as byte array</returns>
    Task<byte[]> GenerarLoteRecibosAsync(IEnumerable<Cobro> cobros);
}
