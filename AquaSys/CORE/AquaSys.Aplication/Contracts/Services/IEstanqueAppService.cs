using AquaSys.Aplication.DTOs;

namespace AquaSys.Aplication.Contracts.Services;

public interface IEstanqueAppService
{
    Task<List<EstanqueResumenDto>> ObtenerEstanquesAsync();
    Task<(bool Exito, string Mensaje)> CambiarEstadoAsync(CambiarEstadoEstanqueDto dto);
}