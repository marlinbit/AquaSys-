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

public class EstanqueService : IEstanqueAppService
{
    private const string Disponible = "Disponible";
    private const string EnCria = "En cría";
    private const string Mantenimiento = "Mantenimiento";
    private const string LoteCerrado = "Cosechado / Cerrado";

    private readonly AquaSysDbContext _context;

    public EstanqueService(AquaSysDbContext context)
    {
        _context = context;
    }

    public async Task<List<EstanqueResumenDto>> ObtenerEstanquesAsync()
    {
        return await _context.Set<Estanque>()
            .OrderBy(e => e.Codigo)
            .Select(e => new EstanqueResumenDto
            {
                Id = e.Id,
                Codigo = e.Codigo,
                Nombre = e.Nombre,
                TipoMaterial = e.TipoMaterial,
                TieneMallaAntipajaros = e.TieneMallaAntipajaros,
                CapacidadMaximaFisica = e.CapacidadMaximaFisica,
                DensidadRecomendada = e.DensidadRecomendada,
                Estado = e.Estado,
                MotivoMantenimiento = e.MotivoMantenimiento,
                FechaUltimoMantenimiento = e.FechaUltimoMantenimiento,
                AlertaOxigenacionActiva = e.AlertaOxigenacionActiva,
                CodigoLoteVigente = e.Lotes
                    .Where(l => l.EstadoLote != LoteCerrado)
                    .OrderByDescending(l => l.FechaSiembra)
                    .Select(l => l.CodigoLote)
                    .FirstOrDefault(),
                PoblacionActual = e.Lotes
                    .Where(l => l.EstadoLote != LoteCerrado)
                    .OrderByDescending(l => l.FechaSiembra)
                    .Select(l => (int?)l.PoblacionActualEstimada)
                    .FirstOrDefault()
            })
            .ToListAsync();
    }

    public async Task<(bool Exito, string Mensaje)> CambiarEstadoAsync(CambiarEstadoEstanqueDto dto)
    {
        var estanque = await _context.Set<Estanque>().FirstOrDefaultAsync(e => e.Id == dto.EstanqueId);
        if (estanque == null)
            return (false, "El estanque indicado no existe.");

        var usuario = await _context.Set<Usuario>().FirstOrDefaultAsync(u => u.Id == dto.UsuarioId && u.Activo);
        if (usuario == null)
            return (false, "El usuario que realiza la operación no es válido.");

        var nuevoEstado = dto.NuevoEstado?.Trim();

        if (nuevoEstado != Disponible && nuevoEstado != Mantenimiento)
            return (false, "Solo se puede cambiar manualmente a 'Disponible' o 'Mantenimiento'. El estado 'En cría' se asigna al registrar una siembra.");

        if (estanque.Estado == nuevoEstado)
            return (false, $"El estanque {estanque.Codigo} ya se encuentra en estado '{nuevoEstado}'.");

        bool tieneLoteVigente = await _context.Set<Lote>()
            .AnyAsync(l => l.EstanqueId == estanque.Id && l.EstadoLote != LoteCerrado);

        // Escenario 3: un estanque en cría no vuelve a Disponible hasta cerrar la cosecha del lote
        if (nuevoEstado == Disponible && (estanque.Estado == EnCria || tieneLoteVigente))
            return (false, $"El estanque {estanque.Codigo} tiene un lote vigente. No puede pasar a 'Disponible' hasta que se cierre la cosecha del lote.");

        if (nuevoEstado == Mantenimiento)
        {
            // Escenario 2: solo desde Disponible y sin peces
            if (estanque.Estado != Disponible || tieneLoteVigente)
                return (false, $"Solo un estanque 'Disponible' y sin peces puede pasar a 'Mantenimiento'. {estanque.Codigo} está en '{estanque.Estado}'.");

            if (string.IsNullOrWhiteSpace(dto.Motivo))
                return (false, "Debe indicar el motivo del mantenimiento.");
        }

        var anterior = new { estanque.Estado, estanque.MotivoMantenimiento };
        var estadoAnterior = estanque.Estado;

        estanque.Estado = nuevoEstado;
        if (nuevoEstado == Mantenimiento)
        {
            estanque.MotivoMantenimiento = dto.Motivo!.Trim();
        }
        else
        {
            estanque.MotivoMantenimiento = null;
            estanque.FechaUltimoMantenimiento = DateTime.Now;
        }
        estanque.FechaUltimaModificacion = DateTime.Now;
        estanque.Sincronizado = false;

        _context.Set<BitacoraAuditoria>().Add(new BitacoraAuditoria
        {
            FechaHoraEvento = DateTime.Now,
            UsuarioId = usuario.Id,
            RolUsuarioEnEvento = usuario.Rol,
            Modulo = "Estanques y Monitoreo",
            TipoOperacion = "CambioEstadoEstanque",
            EntidadAfectada = nameof(Estanque),
            RegistroAfectadoId = estanque.Id,
            DescripcionOperacion = nuevoEstado == Mantenimiento
                ? $"{estanque.Codigo} pasó de '{estadoAnterior}' a 'Mantenimiento'. Motivo: {estanque.MotivoMantenimiento}."
                : $"{estanque.Codigo} pasó de '{estadoAnterior}' a 'Disponible' tras el mantenimiento.",
            ValoresAnterioresJson = JsonSerializer.Serialize(anterior),
            ValoresNuevosJson = JsonSerializer.Serialize(new { estanque.Estado, estanque.MotivoMantenimiento }),
            EsInalterable = true
        });

        await _context.SaveChangesAsync();

        return (true, nuevoEstado == Mantenimiento
            ? $"{estanque.Codigo} pasó a Mantenimiento. Quedan bloqueadas las nuevas siembras en este estanque."
            : $"{estanque.Codigo} está nuevamente Disponible.");
    }
}