using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using AquaSys.Aplication.DTOs;
using AquaSys.Aplication.Interfaces;
using AquaSys.Domain.Entities;
using AquaSys.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace AquaSys.Infrastructure.Services;

public class AlmacenService : IAlmacenAppService, IAlmacenService
{
    private readonly AquaSysDbContext _context;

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
        if (dto.CantidadQuintales <= 0 || dto.CostoUnitario <= 0)
            return (false, "La cantidad comprada y el costo unitario deben ser mayores a cero.", null);

        // 1. Verificar usuario y rol Propietario / Administrador
        var usuario = await _context.Set<Usuario>().FindAsync(dto.UsuarioPropietarioId);
        if (usuario == null)
            return (false, "El usuario especificado no existe.", null);

        if (!usuario.Rol.Contains("Propietario", StringComparison.OrdinalIgnoreCase) &&
            !usuario.Rol.Contains("Administrador", StringComparison.OrdinalIgnoreCase))
        {
            return (false, "Acceso denegado: Solo el Propietario / Administrador puede registrar compras en almacén.", null);
        }

        // 2. Obtener el Insumo
        var insumo = await _context.Set<Insumo>().FindAsync(dto.InsumoId);
        if (insumo == null || !insumo.Activo)
            return (false, "El insumo o alimento seleccionado no existe o está inactivo.", null);

        // 3. Obtener factor de conversión desde ConfiguracionGranja (por defecto 100 lb = 1 qq)
        var config = await _context.Set<ConfiguracionGranja>().FirstOrDefaultAsync();
        decimal librasPorQuintal = config?.LibrasPorQuintal ?? 100.00m;

        using var transaction = await _context.Database.BeginTransactionAsync();
        try
        {
            decimal stockAnteriorLb = insumo.StockActualLibras;
            decimal stockAnteriorQq = insumo.StockActualQuintales;

            // 4. Conversión según tipo de entrada
            bool esAlimentoPorQuintal = insumo.Categoria == "Alimento Balanceado" ||
                                        dto.TipoEntrada == "Alimento por Quintales";

            decimal librasSumadas = esAlimentoPorQuintal
                ? Math.Round(dto.CantidadQuintales * librasPorQuintal, 2)
                : Math.Round(dto.CantidadQuintales, 2); // En insumos sanitarios se registra directo en libras

            decimal costoTotal = Math.Round(dto.CantidadQuintales * dto.CostoUnitario, 2);

            // 5. Crear el registro de EntradaAlmacen
            var nuevaEntrada = new EntradaAlmacen
            {
                InsumoId = insumo.Id,
                FechaEntrada = dto.FechaEntrada,
                TipoEntrada = esAlimentoPorQuintal ? "Alimento por Quintales" : "Insumo Sanitario / Desparasitante",
                EtapaAlimento = esAlimentoPorQuintal ? (insumo.EtapaAlimento ?? dto.EtapaAlimento) : null,
                CantidadQuintales = dto.CantidadQuintales,
                CantidadLibrasSumadas = librasSumadas,
                CostoUnitario = dto.CostoUnitario,
                CostoTotalGasto = costoTotal,
                Proveedor = dto.Proveedor,
                NumeroFacturaReferencia = dto.NumeroFacturaReferencia,
                UsuarioPropietarioId = usuario.Id,
                FechaCreacion = DateTime.Now,
                Sincronizado = false
            };

            _context.Set<EntradaAlmacen>().Add(nuevaEntrada);

            // 6. Actualizar existencias y costos en el Insumo
            insumo.StockActualLibras += librasSumadas;
            insumo.StockActualQuintales = Math.Round(insumo.StockActualLibras / librasPorQuintal, 2);

            if (esAlimentoPorQuintal)
            {
                insumo.CostoReferenciaQuintal = dto.CostoUnitario;
                insumo.CostoPromedioPorLibra = Math.Round(dto.CostoUnitario / librasPorQuintal, 2);
            }
            else
            {
                insumo.CostoPromedioPorLibra = dto.CostoUnitario;
            }

            // Verificar umbral de stock crítico
            insumo.AlertaStockCriticoActiva = insumo.StockActualLibras < insumo.UmbralMinimoLibras;
            insumo.FechaUltimaModificacion = DateTime.Now;

            await _context.SaveChangesAsync();

            // 7. Registrar en BitacoraAuditoria (Inalterable)
            var auditoria = new BitacoraAuditoria
            {
                FechaHoraEvento = DateTime.Now,
                UsuarioId = usuario.Id,
                RolUsuarioEnEvento = usuario.Rol,
                Modulo = "Almacén e Inventario",
                TipoOperacion = "CompraQuintales",
                EntidadAfectada = nameof(EntradaAlmacen),
                RegistroAfectadoId = nuevaEntrada.Id,
                DescripcionOperacion = $"Entrada de {dto.CantidadQuintales:N2} qq ({librasSumadas:N2} lb) de '{insumo.NombreProducto}'. Costo total imputado: RD${costoTotal:N2}.",
                ValoresAnterioresJson = JsonSerializer.Serialize(new { StockAnteriorLb = stockAnteriorLb, StockAnteriorQq = stockAnteriorQq }),
                ValoresNuevosJson = JsonSerializer.Serialize(new { StockNuevoLb = insumo.StockActualLibras, StockNuevoQq = insumo.StockActualQuintales, GastoRD = costoTotal }),
                EsInalterable = true
            };

            _context.Set<BitacoraAuditoria>().Add(auditoria);
            await _context.SaveChangesAsync();

            await transaction.CommitAsync();

            return (true, $"Compra registrada con éxito. Se sumaron {librasSumadas:N2} lb al almacén y se imputó un gasto de RD${costoTotal:N2}.", nuevaEntrada.Id);
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync();
            return (false, $"Error al registrar la entrada en almacén: {ex.Message}", null);
        }
    }
}
