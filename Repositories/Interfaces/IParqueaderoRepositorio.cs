using Parqueadero.Models;
using Parqueadero.Dtos;

namespace Parqueadero.Repositories.Interfaces;

public interface IParqueaderoRepositorio : IGenericoRepositorio<Models.Parqueadero>
{
    IQueryable<Models.Parqueadero> ObtenerTodoPorEmpresa(int empresaId);
    Task<DisponibilidadDto?> ObtenerDisponibilidadAsync(int parqueaderoId);
    IQueryable<Models.Parqueadero> ObtenerParqueaderosPorEmpresa(int empresaId);
}