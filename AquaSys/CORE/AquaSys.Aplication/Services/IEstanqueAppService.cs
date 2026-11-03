using AquaSys.Aplication.DTOs;

namespace AquaSys.Aplication.Interfaces;

public interface IEstanqueAppService
{
    Task<List<EstanqueResumenDto>> ObtenerEstanquesAsync();
    Task<(bool Exito, string Mensaje)> CambiarEstadoAsync(CambiarEstadoEstanqueDto dto);
}