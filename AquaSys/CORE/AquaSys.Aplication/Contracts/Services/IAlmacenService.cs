using System.Collections.Generic;
using System.Threading.Tasks;
using AquaSys.Aplication.DTOs;

namespace AquaSys.Aplication.Contracts.Services;

public interface IAlmacenAppService
{
    Task<List<InsumoResumenStockDto>> ObtenerEstadoAlmacenAsync();
    Task<List<EntradaAlmacenListadoDto>> ObtenerHistorialEntradasAsync();
    Task<(bool Exito, string Mensaje, int? EntradaId)> RegistrarCompraInsumoAsync(CrearEntradaAlmacenDto dto);
    Task<(bool Exito, string Mensaje)> ModificarEntradaAlmacenAsync(EditarEntradaAlmacenDto dto);
    Task<(bool Exito, string Mensaje)> EliminarEntradaAlmacenAsync(int id, int usuarioId);
}

public interface IAlmacenService : IAlmacenAppService
{
}
