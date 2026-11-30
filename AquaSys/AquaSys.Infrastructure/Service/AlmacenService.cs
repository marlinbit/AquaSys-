using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using AquaSys.Aplication.DTOs;
using AquaSys.Aplication.Contracts.Services;
using AquaSys.Domain.Entities;
using AquaSys.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace AquaSys.Infrastructure.Services;

public class AlmacenService : IAlmacenAppService, IAlmacenService
{
    private readonly AquaSysDbContext _context;

    private static readonly HashSet<string> EtapasValidas = new(StringComparer.OrdinalIgnoreCase)
    {
        "Iniciador",
        "Crecimiento",
        "Engorde"
    };

    public AlmacenService(AquaSysDbContext context)
    {
        _context = context;
    }

    public async Task<List<InsumoResumenStockDto>> ObtenerEstadoAlmacenAsync()
    {
        return await _context.Set<Insumo>()
            .Where(i => i.Activo)
            .OrderBy(i => i.Categoria)
            .ThenBy(i => i.Codigo)
            .Select(i => new InsumoResumenStockDto
            {
                Id = i.Id,
                Codigo = i.Codigo,
                NombreProducto = i.NombreProducto,
                Categoria = i.Categoria,
                EtapaAlimento = i.EtapaAlimento,
                StockActualQuintales = i.StockActualQuintales,
                StockActualLibras = i.StockActualLibras,
                UmbralMinimoLibras = i.UmbralMinimoLibras,
                AlertaStockCriticoActiva = i.StockActualLibras < i.UmbralMinimoLibras,
                CostoReferenciaQuintal = i.CostoReferenciaQuintal,
                CostoPromedioPorLibra = i.CostoPromedioPorLibra
            })
            .ToListAsync();
    }

    public async Task<List<EntradaAlmacenListadoDto>> ObtenerHistorialEntradasAsync()
    {
        return await _context.Set<EntradaAlmacen>()
            .Include(e => e.Insumo)
            .Include(e => e.UsuarioPropietario)
            .OrderByDescending(e => e.FechaEntrada)
            .ThenByDescending(e => e.Id)
            .Select(e => new EntradaAlmacenListadoDto
            {
                Id = e.Id,
                InsumoId = e.InsumoId,
                FechaEntrada = e.FechaEntrada,
                CodigoInsumo = e.Insumo.Codigo,
                NombreProducto = e.Insumo.NombreProducto,
                TipoEntrada = e.TipoEntrada,
                EtapaAlimento = e.EtapaAlimento,
                CantidadQuintales = e.CantidadQuintales,
                CantidadLibrasSumadas = e.CantidadLibrasSumadas,
                CostoUnitario = e.CostoUnitario,
                CostoTotalGasto = e.CostoTotalGasto,
                Proveedor = e.Proveedor,
                NumeroFacturaReferencia = e.NumeroFacturaReferencia,
                NombrePropietario = e.UsuarioPropietario.NombreCompleto
            })
            .ToListAsync();
    }

    public async Task<(bool Exito, string Mensaje, int? EntradaId)> RegistrarCompraInsumoAsync(CrearEntradaAlmacenDto dto)
    {
        if (!dto.InsumoId.HasValue || dto.InsumoId.Value <= 0)
            return (false, "Debe seleccionar un insumo o alimento válido.", null);

        if (!dto.FechaEntrada.HasValue || dto.FechaEntrada.Value == DateTime.MinValue)
            return (false, "Debe indicar una fecha de entrada válida.", null);

        if (string.IsNullOrWhiteSpace(dto.TipoEntrada) ||
            (dto.TipoEntrada != "Alimento por Quintales" && dto.TipoEntrada != "Insumo Sanitario / Desparasitante"))
        {
            return (false, "Debe seleccionar un tipo de entrada válido ('Alimento por Quintales' o 'Insumo Sanitario / Desparasitante').", null);
        }

        if (string.IsNullOrWhiteSpace(dto.EtapaAlimento) || !EtapasValidas.Contains(dto.EtapaAlimento.Trim()))
        {
            return (false, "Debe seleccionar una etapa de alimento válida (Iniciador, Crecimiento o Engorde). No se puede dejar vacía.", null);
        }

        if (!dto.CantidadQuintales.HasValue || dto.CantidadQuintales.Value <= 0)
            return (false, "Debe ingresar una cantidad válida en quintales o libras mayor a cero.", null);

        if (!dto.CostoUnitario.HasValue || dto.CostoUnitario.Value <= 0)
            return (false, "Debe ingresar un costo unitario válido mayor a cero.", null);

        if (string.IsNullOrWhiteSpace(dto.Proveedor))
            return (false, "Debe indicar el nombre del proveedor o suplidor.", null);

        decimal cantVal = dto.CantidadQuintales.Value;
        decimal costoVal = dto.CostoUnitario.Value;

        var usuario = await _context.Set<Usuario>().FindAsync(dto.UsuarioPropietarioId);
        if (usuario == null)
            return (false, "El usuario especificado no existe en el sistema.", null);

        if (!usuario.Rol.Contains("Propietario", StringComparison.OrdinalIgnoreCase) &&
            !usuario.Rol.Contains("Administrador", StringComparison.OrdinalIgnoreCase))
        {
            return (false, "Acceso denegado: Solo el Propietario o Administrador puede registrar compras en almacén.", null);
        }

        var insumo = await _context.Set<Insumo>().FindAsync(dto.InsumoId.Value);
        if (insumo == null || !insumo.Activo)
            return (false, "El insumo o alimento seleccionado no existe o está inactivo.", null);

        var config = await _context.Set<ConfiguracionGranja>().FirstOrDefaultAsync();
        decimal librasPorQuintal = config?.LibrasPorQuintal ?? 100.00m;

        using var transaction = await _context.Database.BeginTransactionAsync();
        try
        {
            decimal stockAnteriorLb = insumo.StockActualLibras;
            decimal stockAnteriorQq = insumo.StockActualQuintales;

            bool esInsumoSanitario = insumo.Categoria.Contains("Sanitario", StringComparison.OrdinalIgnoreCase) ||
                                     insumo.NombreProducto.Contains("Sanitario", StringComparison.OrdinalIgnoreCase) ||
                                     insumo.NombreProducto.Contains("Desparasitante", StringComparison.OrdinalIgnoreCase);

            bool esAlimentoPorQuintal = !esInsumoSanitario &&
                                        (insumo.Categoria == "Alimento Balanceado" || dto.TipoEntrada == "Alimento por Quintales");

            decimal librasSumadas = esAlimentoPorQuintal
                ? Math.Round(cantVal * librasPorQuintal, 2)
                : Math.Round(cantVal, 2);

            decimal costoTotal = Math.Round(cantVal * costoVal, 2);

            var nuevaEntrada = new EntradaAlmacen
            {
                InsumoId = insumo.Id,
                FechaEntrada = dto.FechaEntrada.Value,
                TipoEntrada = esAlimentoPorQuintal ? "Alimento por Quintales" : "Insumo Sanitario / Desparasitante",
                EtapaAlimento = dto.EtapaAlimento?.Trim(),
                CantidadQuintales = cantVal,
                CantidadLibrasSumadas = librasSumadas,
                CostoUnitario = costoVal,
                CostoTotalGasto = costoTotal,
                Proveedor = dto.Proveedor?.Trim(),
                NumeroFacturaReferencia = dto.NumeroFacturaReferencia?.Trim(),
                UsuarioPropietarioId = usuario.Id,
                FechaCreacion = DateTime.Now,
                Sincronizado = false
            };

            _context.Set<EntradaAlmacen>().Add(nuevaEntrada);

            insumo.StockActualLibras += librasSumadas;
            insumo.StockActualQuintales = Math.Round(insumo.StockActualLibras / librasPorQuintal, 2);

            if (esAlimentoPorQuintal)
            {
                insumo.CostoReferenciaQuintal = costoVal;
                insumo.CostoPromedioPorLibra = Math.Round(costoVal / librasPorQuintal, 2);
            }
            else
            {
                insumo.CostoPromedioPorLibra = costoVal;
            }

            insumo.AlertaStockCriticoActiva = insumo.StockActualLibras < insumo.UmbralMinimoLibras;
            insumo.FechaUltimaModificacion = DateTime.Now;

            await _context.SaveChangesAsync();

            var auditoria = new BitacoraAuditoria
            {
                FechaHoraEvento = DateTime.Now,
                UsuarioId = usuario.Id,
                RolUsuarioEnEvento = usuario.Rol,
                Modulo = "Almacén e Inventario",
                TipoOperacion = "CompraQuintales",
                EntidadAfectada = nameof(EntradaAlmacen),
                RegistroAfectadoId = nuevaEntrada.Id,
                DescripcionOperacion = $"Entrada de {cantVal:N2} {(esAlimentoPorQuintal ? "qq" : "lb")} ({librasSumadas:N2} lb) de '{insumo.NombreProducto}'. Costo total: RD${costoTotal:N2}.",
                ValoresAnterioresJson = JsonSerializer.Serialize(new { StockAnteriorLb = stockAnteriorLb, StockAnteriorQq = stockAnteriorQq }),
                ValoresNuevosJson = JsonSerializer.Serialize(new { StockNuevoLb = insumo.StockActualLibras, StockNuevoQq = insumo.StockActualQuintales, GastoRD = costoTotal }),
                EsInalterable = true
            };

            _context.Set<BitacoraAuditoria>().Add(auditoria);
            await _context.SaveChangesAsync();

            await transaction.CommitAsync();

            return (true, $"Entrada registrada con éxito. Se sumaron {librasSumadas:N2} lb a '{insumo.NombreProducto}' y se imputó un gasto de RD${costoTotal:N2}.", nuevaEntrada.Id);
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync();
            return (false, $"Error al registrar la entrada en almacén: {ex.Message}", null);
        }
    }

    public async Task<(bool Exito, string Mensaje)> ModificarEntradaAlmacenAsync(EditarEntradaAlmacenDto dto)
    {
        if (!dto.Id.HasValue || dto.Id.Value <= 0)
            return (false, "El identificador (id) de la entrada es obligatorio y debe ser un número válido mayor a cero.");

        if (!dto.InsumoId.HasValue || dto.InsumoId.Value <= 0)
            return (false, "Debe seleccionar un insumo o alimento válido.");

        if (!dto.FechaEntrada.HasValue || dto.FechaEntrada.Value == DateTime.MinValue)
            return (false, "Debe indicar una fecha de entrada válida.");

        if (string.IsNullOrWhiteSpace(dto.TipoEntrada) ||
            (dto.TipoEntrada != "Alimento por Quintales" && dto.TipoEntrada != "Insumo Sanitario / Desparasitante"))
        {
            return (false, "Debe seleccionar un tipo de entrada válido ('Alimento por Quintales' o 'Insumo Sanitario / Desparasitante').");
        }

        if (string.IsNullOrWhiteSpace(dto.EtapaAlimento) || !EtapasValidas.Contains(dto.EtapaAlimento.Trim()))
        {
            return (false, "Debe seleccionar una etapa de alimento válida (Iniciador, Crecimiento o Engorde). No puede dejar este campo vacío.");
        }

        if (!dto.CantidadQuintales.HasValue || dto.CantidadQuintales.Value <= 0)
            return (false, "La cantidad de quintales debe ser mayor a 0 y un número válido.");

        if (!dto.CostoUnitario.HasValue || dto.CostoUnitario.Value <= 0)
            return (false, "El costo unitario debe ser mayor a 0 y un valor monetario válido.");

        if (string.IsNullOrWhiteSpace(dto.Proveedor))
            return (false, "Debe indicar el nombre del proveedor o suplidor.");

        decimal cantVal = dto.CantidadQuintales.Value;
        decimal costoVal = dto.CostoUnitario.Value;

        var entrada = await _context.Set<EntradaAlmacen>().FindAsync(dto.Id.Value);
        if (entrada == null)
            return (false, $"No se encontró la entrada #{dto.Id.Value} en el sistema o ya fue eliminada.");

        var usuario = await _context.Set<Usuario>().FindAsync(dto.UsuarioPropietarioId)
                      ?? await _context.Set<Usuario>().FirstOrDefaultAsync();

        var config = await _context.Set<ConfiguracionGranja>().FirstOrDefaultAsync();
        decimal librasPorQuintal = config?.LibrasPorQuintal ?? 100.00m;

        using var transaction = await _context.Database.BeginTransactionAsync();
        try
        {
            var insumoAnterior = await _context.Set<Insumo>().FindAsync(entrada.InsumoId);
            var nuevoInsumo = await _context.Set<Insumo>().FindAsync(dto.InsumoId.Value);

            if (insumoAnterior == null || nuevoInsumo == null)
                return (false, "Uno de los insumos seleccionados no existe en el sistema.");

            // 1. Revertir el stock previo del insumo anterior
            insumoAnterior.StockActualLibras = Math.Max(0, insumoAnterior.StockActualLibras - entrada.CantidadLibrasSumadas);
            insumoAnterior.StockActualQuintales = Math.Round(insumoAnterior.StockActualLibras / librasPorQuintal, 2);
            insumoAnterior.AlertaStockCriticoActiva = insumoAnterior.StockActualLibras < insumoAnterior.UmbralMinimoLibras;

            // 2. Calcular los nuevos valores según insumo
            bool esInsumoSanitario = nuevoInsumo.Categoria.Contains("Sanitario", StringComparison.OrdinalIgnoreCase) ||
                                     nuevoInsumo.NombreProducto.Contains("Sanitario", StringComparison.OrdinalIgnoreCase) ||
                                     nuevoInsumo.NombreProducto.Contains("Desparasitante", StringComparison.OrdinalIgnoreCase);

            bool esAlimentoPorQuintal = !esInsumoSanitario &&
                                        (nuevoInsumo.Categoria == "Alimento Balanceado" || dto.TipoEntrada == "Alimento por Quintales");

            decimal nuevasLibrasSumadas = esAlimentoPorQuintal
                ? Math.Round(cantVal * librasPorQuintal, 2)
                : Math.Round(cantVal, 2);

            decimal nuevoCostoTotal = Math.Round(cantVal * costoVal, 2);

            // 3. Aplicar el nuevo stock al nuevo insumo
            nuevoInsumo.StockActualLibras += nuevasLibrasSumadas;
            nuevoInsumo.StockActualQuintales = Math.Round(nuevoInsumo.StockActualLibras / librasPorQuintal, 2);
            nuevoInsumo.AlertaStockCriticoActiva = nuevoInsumo.StockActualLibras < nuevoInsumo.UmbralMinimoLibras;
            nuevoInsumo.FechaUltimaModificacion = DateTime.Now;

            // 4. Actualizar la entrada
            entrada.InsumoId = nuevoInsumo.Id;
            entrada.FechaEntrada = dto.FechaEntrada.Value;
            entrada.TipoEntrada = esAlimentoPorQuintal ? "Alimento por Quintales" : "Insumo Sanitario / Desparasitante";
            entrada.EtapaAlimento = dto.EtapaAlimento?.Trim();
            entrada.CantidadQuintales = cantVal;
            entrada.CantidadLibrasSumadas = nuevasLibrasSumadas;
            entrada.CostoUnitario = costoVal;
            entrada.CostoTotalGasto = nuevoCostoTotal;
            entrada.Proveedor = dto.Proveedor?.Trim();
            entrada.NumeroFacturaReferencia = dto.NumeroFacturaReferencia?.Trim();

            await _context.SaveChangesAsync();

            // 5. Auditoría
            var auditoria = new BitacoraAuditoria
            {
                FechaHoraEvento = DateTime.Now,
                UsuarioId = usuario?.Id ?? 1,
                RolUsuarioEnEvento = usuario?.Rol ?? "Propietario",
                Modulo = "Almacén e Inventario",
                TipoOperacion = "ModificacionEntradaAlmacen",
                EntidadAfectada = nameof(EntradaAlmacen),
                RegistroAfectadoId = entrada.Id,
                DescripcionOperacion = $"Corrección de entrada #{entrada.Id}: Actualizada a {cantVal:N2} {(esAlimentoPorQuintal ? "qq" : "lb")} ({nuevasLibrasSumadas:N2} lb) de '{nuevoInsumo.NombreProducto}'. Gasto: RD${nuevoCostoTotal:N2}.",
                ValoresNuevosJson = JsonSerializer.Serialize(new { EntradaId = entrada.Id, NuevoInsumo = nuevoInsumo.NombreProducto, GastoRD = nuevoCostoTotal }),
                EsInalterable = true
            };

            _context.Set<BitacoraAuditoria>().Add(auditoria);
            await _context.SaveChangesAsync();

            await transaction.CommitAsync();

            return (true, $"Entrada #{entrada.Id} modificada correctamente. Stock recalculado.");
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync();
            return (false, $"Error al modificar la entrada: {ex.Message}");
        }
    }

    public async Task<(bool Exito, string Mensaje)> EliminarEntradaAlmacenAsync(int id, int usuarioId)
    {
        if (id <= 0)
            return (false, "El número de entrada especificado no es válido.");

        var entrada = await _context.Set<EntradaAlmacen>().FindAsync(id);
        if (entrada == null)
            return (false, $"No se encontró la entrada #{id} en el almacén o ya ha sido eliminada previamente.");

        var usuario = await _context.Set<Usuario>().FindAsync(usuarioId);
        if (usuario == null)
            return (false, "El usuario especificado no existe en el sistema.");

        if (!usuario.Rol.Contains("Propietario", StringComparison.OrdinalIgnoreCase) &&
            !usuario.Rol.Contains("Administrador", StringComparison.OrdinalIgnoreCase))
        {
            return (false, "Acceso denegado: Solo el Propietario o Administrador tiene autorización para anular entradas del almacén.");
        }

        var config = await _context.Set<ConfiguracionGranja>().FirstOrDefaultAsync();
        decimal librasPorQuintal = config?.LibrasPorQuintal ?? 100.00m;

        using var transaction = await _context.Database.BeginTransactionAsync();
        try
        {
            var insumo = await _context.Set<Insumo>().FindAsync(entrada.InsumoId);
            if (insumo != null)
            {
                insumo.StockActualLibras = Math.Max(0, insumo.StockActualLibras - entrada.CantidadLibrasSumadas);
                insumo.StockActualQuintales = Math.Round(insumo.StockActualLibras / librasPorQuintal, 2);
                insumo.AlertaStockCriticoActiva = insumo.StockActualLibras < insumo.UmbralMinimoLibras;
                insumo.FechaUltimaModificacion = DateTime.Now;
            }

            _context.Set<EntradaAlmacen>().Remove(entrada);
            await _context.SaveChangesAsync();

            var auditoria = new BitacoraAuditoria
            {
                FechaHoraEvento = DateTime.Now,
                UsuarioId = usuario.Id,
                RolUsuarioEnEvento = usuario.Rol,
                Modulo = "Almacén e Inventario",
                TipoOperacion = "AnulacionEntradaAlmacen",
                EntidadAfectada = nameof(EntradaAlmacen),
                RegistroAfectadoId = id,
                DescripcionOperacion = $"Anulación de entrada #{id}. Se restaron {entrada.CantidadLibrasSumadas:N2} lb de stock en '{insumo?.NombreProducto}'.",
                EsInalterable = true
            };

            _context.Set<BitacoraAuditoria>().Add(auditoria);
            await _context.SaveChangesAsync();

            await transaction.CommitAsync();

            return (true, $"Entrada #{id} eliminada con éxito. Se revirtieron {entrada.CantidadLibrasSumadas:N2} lb del inventario.");
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync();
            return (false, $"Error al anular la entrada: {ex.Message}");
        }
    }
}
