using AquaSys.Aplication.DTOs;

namespace AquaSys.Aplication.Contracts.Services;

public interface IOxigenacionAppService
{
    Task<List<EstanqueOxigenacionDto>> ObtenerResumenEstanquesAsync();
    Task<List<ChequeoOxigenacionListadoDto>> ObtenerHistorialAsync(FiltroHistorialOxigenacionDto filtro);
    Task<(bool Exito, string Mensaje)> RegistrarChequeoAsync(RegistrarChequeoOxigenacionDto dto);
}