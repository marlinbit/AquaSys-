using System.Collections.Generic;
using System.Threading.Tasks;
using AquaSys.Aplication.DTOs;

namespace AquaSys.Aplication.Interfaces;

public interface IAlmacenAppService
{
    Task<List<InsumoResumenStockDto>> ObtenerEstadoAlmacenAsync();
    Task<List<EntradaAlmacenListadoDto>> ObtenerHistorialEntradasAsync();
    Task<(bool Exito, string Mensaje, int? EntradaId)> RegistrarCompraInsumoAsync(CrearEntradaAlmacenDto dto);
}

public interface IAlmacenService : IAlmacenAppService
{
}
