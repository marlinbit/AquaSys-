using System;
using AquaSys.Aplication.DTOs;
using AquaSys.Domain.Entities;

namespace AquaSys.Aplication.Utilities.Mappers;

public static class AquaSysMapperExtensions
{
    public static EstanqueResumenDto ToResumenDto(this Estanque estanque, string? loteVigente = null, int? poblacion = null)
    {
        return new EstanqueResumenDto
        {
            Id = estanque.Id,
            Codigo = estanque.Codigo,
            Nombre = estanque.Nombre,
            TipoMaterial = estanque.TipoMaterial,
            TieneMallaAntipajaros = estanque.TieneMallaAntipajaros,
            CapacidadMaximaFisica = estanque.CapacidadMaximaFisica,
            DensidadRecomendada = estanque.DensidadRecomendada,
            Estado = estanque.Estado,
            MotivoMantenimiento = estanque.MotivoMantenimiento,
            FechaUltimoMantenimiento = estanque.FechaUltimoMantenimiento,
            AlertaOxigenacionActiva = estanque.AlertaOxigenacionActiva,
            CodigoLoteVigente = loteVigente,
            PoblacionActual = poblacion
        };
    }

    public static InsumoResumenStockDto ToResumenStockDto(this Insumo insumo)
    {
        return new InsumoResumenStockDto
        {
            Id = insumo.Id,
            Codigo = insumo.Codigo,
            NombreProducto = insumo.NombreProducto,
            Categoria = insumo.Categoria,
            EtapaAlimento = insumo.EtapaAlimento,
            StockActualQuintales = insumo.StockActualQuintales,
            StockActualLibras = insumo.StockActualLibras,
            UmbralMinimoQuintales = insumo.UmbralMinimoQuintales,
            UmbralMinimoLibras = insumo.UmbralMinimoLibras,
            AlertaStockCriticoActiva = insumo.AlertaStockCriticoActiva,
            CostoReferenciaQuintal = insumo.CostoReferenciaQuintal,
            CostoPromedioPorLibra = insumo.CostoPromedioPorLibra,
            Activo = insumo.Activo
        };
    }

    public static ChequeoOxigenacionListadoDto ToListadoDto(this RegistroOxigenacion reg)
    {
        return new ChequeoOxigenacionListadoDto
        {
            Id = reg.Id,
            FechaHoraChequeo = reg.FechaHoraChequeo,
            CodigoEstanque = reg.Estanque?.Codigo ?? string.Empty,
            NombreEstanque = reg.Estanque?.Nombre ?? string.Empty,
            EstadoOperativo = reg.EstadoOperativo,
            EquipoSupervisado = reg.EquipoSupervisado,
            FlujoAireContinuo = reg.FlujoAireContinuo,
            DestacarAlertaRoja = reg.DestacarAlertaRojaEnPanel,
            Observacion = reg.ObservacionIncidencia,
            NombreResponsable = reg.UsuarioResponsable?.NombreCompleto ?? "Supervisor"
        };
    }
}
