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
        var errores = new List<string>();

        if (!dto.EstanqueId.HasValue || dto.EstanqueId.Value <= 0)
        {
            errores.Add("Debe seleccionar el estanque que fue supervisado.");
        }

        Estanque? estanque = null;
        if (dto.EstanqueId.HasValue && dto.EstanqueId.Value > 0)
        {
            estanque = await _context.Set<Estanque>().FirstOrDefaultAsync(e => e.Id == dto.EstanqueId.Value);
            if (estanque == null)
            {
                errores.Add("El estanque seleccionado no existe en el sistema.");
            }
        }

        var usuario = await _context.Set<Usuario>().FirstOrDefaultAsync(u => u.Id == dto.UsuarioId && u.Activo);
        if (usuario == null)
        {
            errores.Add("El usuario que realiza el chequeo no es válido o está inactivo.");
        }

        if (string.IsNullOrWhiteSpace(dto.EstadoOperativo) || (dto.EstadoOperativo != Optimo && dto.EstadoOperativo != Alerta))
        {
            errores.Add("Debe seleccionar el estado operativo ('Óptimo / Flujo continuo' o 'Alerta / Anomalía').");
        }

        if (string.IsNullOrWhiteSpace(dto.EquipoSupervisado) || !EquiposValidos.Contains(dto.EquipoSupervisado.Trim()))
        {
            errores.Add("Debe seleccionar un equipo supervisado válido ('Soplador (Blower)', 'Aireador / Paleta de difusión' o 'Flujo general').");
        }

        bool esOptimo = dto.EstadoOperativo == Optimo;
        var observacion = string.IsNullOrWhiteSpace(dto.Observacion) ? null : dto.Observacion.Trim();

        if (!esOptimo && observacion == null)
        {
            errores.Add("Debe describir detalladamente la anomalía (baja presión o falla) en el campo de observación.");
        }

        if (errores.Count > 0)
        {
            string mensajeConsolidado = errores.Count == 1
                ? errores[0]
                : $"Se encontraron {errores.Count} errores en el chequeo de oxigenación: {string.Join(" | ", errores)}";

            return (false, mensajeConsolidado);
        }

        var loteVigenteId = await _context.Set<Lote>()
            .Where(l => l.EstanqueId == estanque!.Id && l.EstadoLote != LoteCerrado)
            .OrderByDescending(l => l.FechaSiembra)
            .Select(l => (int?)l.Id)
            .FirstOrDefaultAsync();

        await using var transaction = await _context.Database.BeginTransactionAsync();
        try
        {
            var registro = new RegistroOxigenacion
            {
                EstanqueId = estanque!.Id,
                LoteId = loteVigenteId,
                FechaHoraChequeo = DateTime.Now,
                EstadoOperativo = dto.EstadoOperativo,
                EquipoSupervisado = dto.EquipoSupervisado,
                FlujoAireContinuo = esOptimo,
                DestacarAlertaRojaEnPanel = !esOptimo,
                ObservacionIncidencia = observacion,
                UsuarioResponsableId = usuario!.Id,
                FechaCreacion = DateTime.Now,
                Sincronizado = false
            };
            _context.Set<RegistroOxigenacion>().Add(registro);

            estanque.AlertaOxigenacionActiva = !esOptimo;
            estanque.FechaUltimaModificacion = DateTime.Now;
            estanque.Sincronizado = false;

            await _context.SaveChangesAsync();

            _context.Set<BitacoraAuditoria>().Add(new BitacoraAuditoria
            {
                FechaHoraEvento = DateTime.Now,
                UsuarioId = usuario.Id,
                RolUsuarioEnEvento = usuario.Rol,
                Modulo = "Oxigenación y Sopladores",
                TipoOperacion = "RegistroChequeo",
                EntidadAfectada = nameof(RegistroOxigenacion),
                RegistroAfectadoId = registro.Id,
                DescripcionOperacion = $"Chequeo en {estanque.Codigo} ({dto.EquipoSupervisado}): Estado {dto.EstadoOperativo}. {(esOptimo ? "Flujo continuo normal." : $"Alerta registrada: {observacion}.")}",
                EsInalterable = true
            });

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return (true, esOptimo
                ? $"Chequeo registrado con éxito. El estanque {estanque.Codigo} se mantiene en estado Óptimo."
                : $"Alerta registrada para el estanque {estanque.Codigo}. Se ha encendido la advertencia en el panel.");
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync();
            return (false, $"Error al guardar el chequeo de oxigenación: {ex.Message}");
        }
    }
}
