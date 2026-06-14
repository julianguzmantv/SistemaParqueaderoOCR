using Parqueadero.Factories.FacturaFactory;
using Parqueadero.Models;
using Parqueadero.Repositories.Interfaces;
using Parqueadero.Services.Interfaces;
using Parqueadero.Strategies.Descuento;
using Parqueadero.Strategies.Tarifa;

namespace Parqueadero.Services;

public class CobroServicio : ICobroServicio
{
    private readonly ILogger<CobroServicio> _logger;
    private readonly IReservaServicio _reservaServicio;
    private readonly IDescuentoServicio _descuentoServicio;
    private readonly ITarifaServicio _tarifaServicio;
    private readonly ITarifaCalculadoraService _tarifaCalculadora;
    private readonly ICobroRepositorio _cobroRepositorio;

    public CobroServicio(
        ILogger<CobroServicio> logger,
        IReservaServicio reservaServicio,
        IDescuentoServicio descuentoServicio,
        ITarifaServicio tarifaServicio,
        ITarifaCalculadoraService tarifaCalculadora,
        ICobroRepositorio cobroRepositorio)
    {
        _logger = logger;
        _reservaServicio = reservaServicio;
        _descuentoServicio = descuentoServicio;
        _tarifaServicio = tarifaServicio;
        _tarifaCalculadora = tarifaCalculadora;
        _cobroRepositorio = cobroRepositorio;
    }

    public async Task<Cobro> GenerarCobro(int idReserva, string? codigoDescuento)
    {
        _logger.LogInformation("Generating charge for reservation {ReservaId}", idReserva);

        var reserva = await _reservaServicio.ObtenerPorId(idReserva)
            ?? throw new ArgumentException("Reserva no encontrada");

        // Ensure exit time is set
        if (!reserva.HoraSalida.HasValue)
        {
            await _reservaServicio.ActualizarHoraSalida(idReserva);
            reserva.HoraSalida = DateTime.UtcNow;
        }

        var tarifa = await _tarifaServicio.ObtenerPorTipoDeVehiculo(reserva.Vehiculo?.TipoVehiculo ?? TipoVehiculo.Auto)
            ?? throw new ArgumentException("Tarifa no encontrada");

        PlanEspecial? planEspecial = null;
        Descuento? descuento = null;

        // Check for Plan Especial
        if (reserva.Usuario?.PlanEspecial is not null)
        {
            planEspecial = reserva.Usuario.PlanEspecial;
            _logger.LogInformation("Plan Especial found: {PlanNombre}", planEspecial.Nombre);
        }

        // Check for discount coupon
        if (!string.IsNullOrWhiteSpace(codigoDescuento))
        {
            descuento = await _descuentoServicio.BuscarPorCodigo(codigoDescuento);
            if (descuento != null && !_tarifaCalculadora.EsDescuentoValido(descuento))
            {
                _logger.LogWarning("Discount code {Codigo} is invalid or expired", codigoDescuento);
                descuento = null;
            }
            else if (descuento != null)
            {
                _logger.LogInformation("Discount applied: {Codigo} ({Porcentaje}%)", descuento.Codigo, descuento.Porcentaje);
            }
        }

        // Calculate tariff
        var calculo = await _tarifaCalculadora.CalcularTarifaAsync(reserva, tarifa, descuento, planEspecial);

        // Create Cobro record
        var cobro = new Cobro
        {
            ReservaId = idReserva,
            TarifaId = tarifa.Id,
            DescuentoId = descuento?.Id,
            Total = calculo.Total,
            FechaCobro = DateTime.UtcNow
        };

        _logger.LogInformation(
            "Charge generated: Base={Base:C}, Surcharge={Surcharge:C}, Discount={Discount:C}, Total={Total:C}",
            calculo.MontoBruto, calculo.MontoSobreCarga, calculo.MontoDescuento, calculo.Total);

        var cobroCreado = await _cobroRepositorio.Insertar(cobro);
        await _reservaServicio.FinalizarReserva(idReserva);

        return cobroCreado;
    }
}
