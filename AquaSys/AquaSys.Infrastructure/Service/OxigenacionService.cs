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

public class OxigenacionService : IOxigenacionAppService
{
    private const string Optimo = "Óptimo / Flujo continuo";
    private const string Alerta = "Alerta / Anomalía";
    private const string LoteCerrado = "Cosechado / Cerrado";

    private static readonly string[] EquiposValidos =
    {
        "Soplador (Blower)",
        "Aireador / Paleta de difusión",
        "Flujo general"
    };

    private readonly AquaSysDbContext _context;

    public OxigenacionService(AquaSysDbContext context)
    {
        _context = context;
    }

    public async Task<List<EstanqueOxigenacionDto>> ObtenerResumenEstanquesAsync()
    {
        return await _context.Set<Estanque>()
            .OrderBy(e => e.Codigo)
            .Select(e => new EstanqueOxigenacionDto
            {
                Id = e.Id,
                Codigo = e.Codigo,
                Nombre = e.Nombre,
                Estado = e.Estado,
                AlertaActiva = e.AlertaOxigenacionActiva,
                UltimoChequeo = e.RegistrosOxigenacion
                    .OrderByDescending(r => r.FechaHoraChequeo)
                    .Select(r => (DateTime?)r.FechaHoraChequeo)
                    .FirstOrDefault(),
                UltimaObservacion = e.RegistrosOxigenacion
                    .OrderByDescending(r => r.FechaHoraChequeo)
                    .Select(r => r.ObservacionIncidencia)
                    .FirstOrDefault()
            })
            .ToListAsync();
    }

    public async Task<List<ChequeoOxigenacionListadoDto>> ObtenerHistorialAsync(FiltroHistorialOxigenacionDto filtro)
    {
        var query = _context.Set<RegistroOxigenacion>().AsQueryable();

        if (filtro.EstanqueId.HasValue)
            query = query.Where(r => r.EstanqueId == filtro.EstanqueId.Value);

        if (filtro.Desde.HasValue)
        {
            var desde = filtro.Desde.Value.Date;
            query = query.Where(r => r.FechaHoraChequeo >= desde);
        }

        if (filtro.Hasta.HasValue)
        {
            var hastaExclusivo = filtro.Hasta.Value.Date.AddDays(1);
            query = query.Where(r => r.FechaHoraChequeo < hastaExclusivo);
        }

        return await query
            .OrderByDescending(r => r.FechaHoraChequeo)
            .ThenByDescending(r => r.Id)
            .Select(r => new ChequeoOxigenacionListadoDto
            {
                Id = r.Id,
                FechaHoraChequeo = r.FechaHoraChequeo,
                CodigoEstanque = r.Estanque.Codigo,
                NombreEstanque = r.Estanque.Nombre,
                EstadoOperativo = r.EstadoOperativo,
                EquipoSupervisado = r.EquipoSupervisado,
                FlujoAireContinuo = r.FlujoAireContinuo,
                DestacarAlertaRoja = r.DestacarAlertaRojaEnPanel,
                Observacion = r.ObservacionIncidencia,
                NombreResponsable = r.UsuarioResponsable.NombreCompleto
            })
            .ToListAsync();
    }

    public async Task<(bool Exito, string Mensaje)> RegistrarChequeoAsync(RegistrarChequeoOxigenacionDto dto)
    {
        var estanque = await _context.Set<Estanque>().FirstOrDefaultAsync(e => e.Id == dto.EstanqueId);
        if (estanque == null)
            return (false, "El estanque indicado no existe.");

        var usuario = await _context.Set<Usuario>().FirstOrDefaultAsync(u => u.Id == dto.UsuarioId && u.Activo);
        if (usuario == null)
            return (false, "El usuario que realiza el chequeo no es válido.");

        if (dto.EstadoOperativo != Optimo && dto.EstadoOperativo != Alerta)
            return (false, "Seleccione el estado del chequeo: 'Óptimo / Flujo continuo' o 'Alerta / Anomalía'.");

        if (!EquiposValidos.Contains(dto.EquipoSupervisado))
            return (false, "Seleccione el equipo supervisado.");

        bool esOptimo = dto.EstadoOperativo == Optimo;
        var observacion = string.IsNullOrWhiteSpace(dto.Observacion) ? null : dto.Observacion.Trim();

        // Escenario 2: una anomalía exige observación
        if (!esOptimo && observacion == null)
            return (false, "Debe describir la anomalía (baja presión o falla) en la observación.");

        var loteVigenteId = await _context.Set<Lote>()
            .Where(l => l.EstanqueId == estanque.Id && l.EstadoLote != LoteCerrado)
            .OrderByDescending(l => l.FechaSiembra)
            .Select(l => (int?)l.Id)
            .FirstOrDefaultAsync();

        await using var transaction = await _context.Database.BeginTransactionAsync();
        try
        {
            var registro = new RegistroOxigenacion
            {
                EstanqueId = estanque.Id,
                LoteId = loteVigenteId,
                FechaHoraChequeo = DateTime.Now,
                EstadoOperativo = dto.EstadoOperativo,
                EquipoSupervisado = dto.EquipoSupervisado,
                FlujoAireContinuo = esOptimo,
                DestacarAlertaRojaEnPanel = !esOptimo,
                ObservacionIncidencia = observacion,
                UsuarioResponsableId = usuario.Id,
                FechaCreacion = DateTime.Now,
                Sincronizado = false
            };
            _context.Set<RegistroOxigenacion>().Add(registro);

            // La alerta del estanque refleja el último chequeo registrado
            var alertaAnterior = estanque.AlertaOxigenacionActiva;
            estanque.AlertaOxigenacionActiva = !esOptimo;
            estanque.FechaUltimaModificacion = DateTime.Now;
            estanque.Sincronizado = false;

            await _context.SaveChangesAsync();

            _context.Set<BitacoraAuditoria>().Add(new BitacoraAuditoria
            {
                FechaHoraEvento = DateTime.Now,
                UsuarioId = usuario.Id,
                RolUsuarioEnEvento = usuario.Rol,
                Modulo = "Oxigenación y Blowers",
                TipoOperacion = "ChequeoOxigenacion",
                EntidadAfectada = nameof(RegistroOxigenacion),
                RegistroAfectadoId = registro.Id,
                DescripcionOperacion = esOptimo
                    ? $"Chequeo óptimo de '{dto.EquipoSupervisado}' en {estanque.Codigo}."
                    : $"Anomalía en '{dto.EquipoSupervisado}' de {estanque.Codigo}: {observacion}",
                ValoresAnterioresJson = JsonSerializer.Serialize(new { AlertaOxigenacionActiva = alertaAnterior }),
                ValoresNuevosJson = JsonSerializer.Serialize(new { AlertaOxigenacionActiva = !esOptimo, dto.EstadoOperativo }),
                EsInalterable = true
            });
            await _context.SaveChangesAsync();

            await transaction.CommitAsync();

            return (true, esOptimo
                ? $"Chequeo de {estanque.Codigo} guardado: estado óptimo."
                : $"Anomalía registrada en {estanque.Codigo}. El estanque quedó marcado en rojo en el panel.");
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync();
            return (false, $"No se pudo guardar el chequeo: {ex.Message}");
        }
    }
}