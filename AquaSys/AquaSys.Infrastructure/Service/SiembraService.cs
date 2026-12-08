using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using AquaSys.Aplication.DTOs;
using AquaSys.Aplication.Result;
using AquaSys.Aplication.Contracts.Services;
using AquaSys.Domain.Entities;
using AquaSys.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace AquaSys.Infrastructure.Services;

public class SiembraService : ISiembraService
{
    private const string EstadoDisponible = "Disponible";
    private const string EstadoEnCria = "En cría";
    private const string EstadoMantenimiento = "Mantenimiento";
    private const string EstadoLoteCerrado = "Cosechado / Cerrado";

    private const int CapacidadMaximaEstanque = 10000;
    private const int DensidadRecomendadaEstanque = 3000;
    private const decimal CostoMinimoAlevin = 5.00m;
    private const decimal CostoMaximoAlevin = 8.00m;

    private readonly AquaSysDbContext _context;
    private readonly ILogger<SiembraService> _logger;

    public SiembraService(AquaSysDbContext context, ILogger<SiembraService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<Resultado<SiembraDetalleDto>> RegistrarSiembraAsync(CrearSiembraDto dto)
    {
        var errores = new List<string>();

        // 1. Validación de Estanque (RN-02 / Dependencia HU-01)
        if (dto.EstanqueId <= 0)
        {
            errores.Add("Debe seleccionar un identificador de estanque válido.");
            return Resultado<SiembraDetalleDto>.Falla("Identificador de estanque no válido.", errores);
        }

        var estanque = await _context.Estanques.FirstOrDefaultAsync(e => e.Id == dto.EstanqueId);
        if (estanque == null)
        {
            errores.Add($"El estanque con identificador #{dto.EstanqueId} no existe en la base de datos.");
            return Resultado<SiembraDetalleDto>.Falla("El estanque seleccionado no existe en el sistema.", errores);
        }

        if (!estanque.Estado.Equals(EstadoDisponible, StringComparison.OrdinalIgnoreCase))
        {
            errores.Add($"El estanque {estanque.Nombre} ({estanque.Codigo}) está en estado '{estanque.Estado}'. Solo se admiten siembras en estanques con estado '{EstadoDisponible}'.");
            return Resultado<SiembraDetalleDto>.Falla($"El estanque {estanque.Nombre} ({estanque.Codigo}) no está disponible para una nueva siembra.", errores);
        }

        bool tieneLoteVigente = await _context.Lotes
            .AnyAsync(l => l.EstanqueId == estanque.Id && l.EstadoLote != EstadoLoteCerrado);

        if (tieneLoteVigente)
        {
            errores.Add($"El estanque {estanque.Codigo} ya contiene un lote activo en cría. Debe cerrarse la cosecha antes de sembrar uno nuevo.");
            return Resultado<SiembraDetalleDto>.Falla($"El estanque {estanque.Codigo} ya tiene un lote en cría activo.", errores);
        }

        // 2. Verificación Previa Obligatoria de Agua y Oxígeno (RN-02 / Escenario 3)
        if (!dto.VerificacionLlenadoAgua)
        {
            errores.Add("Debe verificar y confirmar el llenado adecuado de agua antes de la siembra (verificacionLlenadoAgua = true).");
        }

        if (!dto.VerificacionOxigenacion)
        {
            errores.Add("Debe verificar y confirmar el funcionamiento continuo del sistema de oxigenación antes de la siembra (verificacionOxigenacion = true).");
        }

        if (errores.Count > 0)
        {
            return Resultado<SiembraDetalleDto>.Falla("Faltan verificaciones previas obligatorias antes de proceder con la siembra.", errores);
        }

        // 3. Control de Densidad y Capacidad Física Máxima (RN-01 / Escenario 2)
        if (dto.CantidadSembrada <= 0)
        {
            errores.Add("La cantidad de alevines sembrados debe ser un número entero mayor a cero.");
            return Resultado<SiembraDetalleDto>.Falla("Cantidad sembrada inválida.", errores);
        }

        if (dto.CantidadSembrada > CapacidadMaximaEstanque)
        {
            errores.Add($"Bloqueo por seguridad: La capacidad física máxima instalada es de {CapacidadMaximaEstanque:N0} tilapias por estanque. Cantidad enviada: {dto.CantidadSembrada:N0}.");
            return Resultado<SiembraDetalleDto>.Falla($"La cantidad ingresada supera la capacidad física máxima instalada de {CapacidadMaximaEstanque:N0} tilapias por estanque.", errores);
        }

        if (dto.CantidadSembrada > DensidadRecomendadaEstanque && !dto.ConfirmarAlertaDensidad)
        {
            errores.Add($"La densidad solicitada ({dto.CantidadSembrada:N0}) supera la recomendación técnica estándar de {DensidadRecomendadaEstanque:N0} alevines por estanque.");
            return Resultado<SiembraDetalleDto>.Falla("La cantidad ingresada supera la densidad estándar recomendada de 3,000 alevines. Debe confirmar explícitamente la alerta de densidad (confirmarAlertaDensidad = true) para continuar.", errores);
        }

        // 4. Rango de Costo Unitario e Imputación de Costo Inicial (RN-03 / Escenario 1)
        if (dto.CostoUnitario < CostoMinimoAlevin || dto.CostoUnitario > CostoMaximoAlevin)
        {
            errores.Add($"El costo unitario ingresado (RD${dto.CostoUnitario:N2}) se encuentra fuera del rango permitido de RD${CostoMinimoAlevin:N2} a RD${CostoMaximoAlevin:N2}.");
            return Resultado<SiembraDetalleDto>.Falla("El costo unitario por alevín debe estar estrictamente entre RD$5.00 y RD$8.00.", errores);
        }

        decimal costoTotalInicial = Math.Round(dto.CantidadSembrada * dto.CostoUnitario, 2);
        DateTime fechaEstimadaCosecha = dto.FechaInicio.AddMonths(6);

        // 5. Usuario responsable
        var usuario = await _context.Usuarios.FindAsync(dto.UsuarioId)
                      ?? await _context.Usuarios.FirstOrDefaultAsync(u => u.Rol.Contains("Crianza"))
                      ?? await _context.Usuarios.FirstOrDefaultAsync();

        int usuarioId = usuario?.Id ?? 2;
        string usuarioRol = usuario?.Rol ?? "Encargado de Crianza";
        string usuarioNombre = usuario?.NombreCompleto ?? "Encargado de Crianza";

        // 6. Generación de Código Único de Lote (ej. LOT-EST01-202611)
        string prefijoCodigo = $"LOT-{estanque.Codigo.Replace("-", "")}-{dto.FechaInicio:yyyyMM}";
        string codigoLote = prefijoCodigo;
        int secuencial = 1;

        while (await _context.Lotes.AnyAsync(l => l.CodigoLote == codigoLote))
        {
            secuencial++;
            codigoLote = $"{prefijoCodigo}-{secuencial:D2}";
        }

        // 7. Transacción Atómica con Reversión Automática (RNF-04, RNF-05, RNF-06)
        await using var transaction = await _context.Database.BeginTransactionAsync();
        try
        {
            var nuevoLote = new Lote
            {
                CodigoLote = codigoLote,
                EstanqueId = estanque.Id,
                Especie = "Tilapia Roja",
                FechaSiembra = dto.FechaInicio,
                FechaEstimadaCosecha = fechaEstimadaCosecha,
                CantidadAlevinesSembrados = dto.CantidadSembrada,
                PoblacionActualEstimada = dto.CantidadSembrada,
                ConfirmacionAlertaDensidad = dto.ConfirmarAlertaDensidad,
                CostoUnitarioAlevin = dto.CostoUnitario,
                CostoTotalInicialAlevines = costoTotalInicial,
                VerificacionLlenadoAgua = true,
                VerificacionOxigenacionPrevia = true,
                EstadoLote = EstadoEnCria,
                UsuarioSiembraId = usuarioId,
                FechaCreacion = DateTime.Now,
                Sincronizado = false
            };

            _context.Lotes.Add(nuevoLote);

            // Cambiar estado del estanque a "En cría"
            estanque.Estado = EstadoEnCria;
            estanque.FechaUltimaModificacion = DateTime.Now;
            estanque.Sincronizado = false;

            await _context.SaveChangesAsync();

            // Registro obligatorio en Bitácora de Auditoría
            var auditoria = new BitacoraAuditoria
            {
                FechaHoraEvento = DateTime.Now,
                UsuarioId = usuarioId,
                RolUsuarioEnEvento = usuarioRol,
                Modulo = "Siembra y Lotes",
                TipoOperacion = "RegistroSiembraLote",
                EntidadAfectada = nameof(Lote),
                RegistroAfectadoId = nuevoLote.Id,
                DescripcionOperacion = $"Registro de siembra de lote '{nuevoLote.CodigoLote}' en {estanque.Codigo}: {dto.CantidadSembrada:N0} alevines a RD${dto.CostoUnitario:N2}/ud. Costo total imputado: RD${costoTotalInicial:N2}.",
                ValoresNuevosJson = JsonSerializer.Serialize(new
                {
                    LoteId = nuevoLote.Id,
                    CodigoLote = nuevoLote.CodigoLote,
                    Estanque = estanque.Codigo,
                    Cantidad = dto.CantidadSembrada,
                    CostoTotalRD = costoTotalInicial,
                    Observaciones = dto.Observaciones
                }),
                EsInalterable = true
            };

            _context.BitacorasAuditoria.Add(auditoria);
            await _context.SaveChangesAsync();

            await transaction.CommitAsync();

            var detalleDto = MapearADetalle(nuevoLote, estanque, usuarioNombre);
            return Resultado<SiembraDetalleDto>.Ok(detalleDto, $"Siembra registrada con éxito. Se inició el lote '{nuevoLote.CodigoLote}' en el estanque {estanque.Codigo} con {dto.CantidadSembrada:N0} alevines e imputación inicial de RD${costoTotalInicial:N2}.");
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync();
            _logger.LogError(ex, "Error crítico en base de datos al registrar la siembra del lote en el estanque #{EstanqueId}", dto.EstanqueId);
            return Resultado<SiembraDetalleDto>.Falla("No se pudo procesar el registro de siembra. Verifique los datos ingresados.", new() { "Ocurrió un error interno al registrar la siembra en la base de datos." });
        }
    }

    public async Task<Resultado<List<SiembraDetalleDto>>> ObtenerSiembrasAsync()
    {
        try
        {
            var siembras = await _context.Lotes
                .Include(l => l.Estanque)
                .Include(l => l.UsuarioSiembra)
                .OrderByDescending(l => l.FechaSiembra)
                .ThenByDescending(l => l.Id)
                .Select(l => new SiembraDetalleDto
                {
                    Id = l.Id,
                    CodigoLote = l.CodigoLote,
                    EstanqueId = l.EstanqueId,
                    CodigoEstanque = l.Estanque.Codigo,
                    NombreEstanque = l.Estanque.Nombre,
                    Especie = l.Especie,
                    FechaSiembra = l.FechaSiembra,
                    FechaEstimadaCosecha = l.FechaEstimadaCosecha ?? l.FechaSiembra.AddMonths(6),
                    CantidadSembrada = l.CantidadAlevinesSembrados,
                    PoblacionActual = l.PoblacionActualEstimada,
                    CostoUnitarioAlevin = l.CostoUnitarioAlevin,
                    CostoTotalInicial = l.CostoTotalInicialAlevines,
                    VerificacionLlenadoAgua = l.VerificacionLlenadoAgua,
                    VerificacionOxigenacion = l.VerificacionOxigenacionPrevia,
                    ConfirmacionAlertaDensidad = l.ConfirmacionAlertaDensidad,
                    EstadoLote = l.EstadoLote,
                    DiasTranscurridos = (int)(DateTime.Now - l.FechaSiembra).TotalDays,
                    NombreResponsable = l.UsuarioSiembra.NombreCompleto
                })
                .ToListAsync();

            return Resultado<List<SiembraDetalleDto>>.Ok(siembras, "Listado de siembras obtenido correctamente.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al consultar el listado de siembras.");
            return Resultado<List<SiembraDetalleDto>>.Falla("No se pudo obtener el historial de siembras.", new() { "Error interno al consultar la base de datos." });
        }
    }

    public async Task<Resultado<SiembraDetalleDto>> ObtenerSiembraPorIdAsync(int id)
    {
        if (id <= 0)
        {
            return Resultado<SiembraDetalleDto>.Falla("El identificador del lote de siembra no es válido.");
        }

        try
        {
            var lote = await _context.Lotes
                .Include(l => l.Estanque)
                .Include(l => l.UsuarioSiembra)
                .FirstOrDefaultAsync(l => l.Id == id);

            if (lote == null)
            {
                return Resultado<SiembraDetalleDto>.Falla($"No se encontró la siembra con identificador #{id}.", new() { "Registro no encontrado en el sistema." });
            }

            var detalle = MapearADetalle(lote, lote.Estanque, lote.UsuarioSiembra?.NombreCompleto ?? "Encargado de Crianza");
            return Resultado<SiembraDetalleDto>.Ok(detalle, "Detalle de siembra obtenido correctamente.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al consultar la siembra con ID {Id}", id);
            return Resultado<SiembraDetalleDto>.Falla("No se pudo obtener el detalle de la siembra.", new() { "Error interno al consultar la base de datos." });
        }
    }

    public async Task<Resultado<SiembraDetalleDto>> ObtenerSiembraActivaPorEstanqueAsync(int estanqueId)
    {
        if (estanqueId <= 0)
        {
            return Resultado<SiembraDetalleDto>.Falla("El identificador del estanque no es válido.");
        }

        try
        {
            var lote = await _context.Lotes
                .Include(l => l.Estanque)
                .Include(l => l.UsuarioSiembra)
                .Where(l => l.EstanqueId == estanqueId && l.EstadoLote != EstadoLoteCerrado)
                .OrderByDescending(l => l.FechaSiembra)
                .FirstOrDefaultAsync();

            if (lote == null)
            {
                return Resultado<SiembraDetalleDto>.Falla($"No hay ningún lote de siembra activo en el estanque #{estanqueId}.", new() { "El estanque no tiene peces en cría actualmente." });
            }

            var detalle = MapearADetalle(lote, lote.Estanque, lote.UsuarioSiembra?.NombreCompleto ?? "Encargado de Crianza");
            return Resultado<SiembraDetalleDto>.Ok(detalle, $"Lote activo del estanque {lote.Estanque?.Codigo} obtenido correctamente.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al consultar la siembra activa del estanque {EstanqueId}", estanqueId);
            return Resultado<SiembraDetalleDto>.Falla("No se pudo consultar el lote activo del estanque.", new() { "Error interno al consultar la base de datos." });
        }
    }

    public async Task<Resultado<SiembraDetalleDto>> ActualizarSiembraAsync(ActualizarSiembraDto dto)
    {
        if (dto.Id <= 0)
        {
            return Resultado<SiembraDetalleDto>.Falla("El identificador del lote de siembra no es válido.");
        }

        try
        {
            var lote = await _context.Lotes
                .Include(l => l.Estanque)
                .Include(l => l.UsuarioSiembra)
                .FirstOrDefaultAsync(l => l.Id == dto.Id);

            if (lote == null)
            {
                return Resultado<SiembraDetalleDto>.Falla($"No se encontró el lote con identificador #{dto.Id}.");
            }

            if (string.Equals(lote.EstadoLote, EstadoLoteCerrado, StringComparison.OrdinalIgnoreCase))
            {
                return Resultado<SiembraDetalleDto>.Falla($"No se puede modificar el lote '{lote.CodigoLote}' porque su ciclo ya se encuentra cerrado ('{EstadoLoteCerrado}').");
            }

            if (dto.PoblacionActual.HasValue)
            {
                if (dto.PoblacionActual.Value < 0 || dto.PoblacionActual.Value > CapacidadMaximaEstanque)
                {
                    return Resultado<SiembraDetalleDto>.Falla($"La población debe estar entre 0 y {CapacidadMaximaEstanque:N0} alevines.");
                }
                lote.PoblacionActualEstimada = dto.PoblacionActual.Value;
            }

            lote.FechaUltimaModificacion = DateTime.Now;
            await _context.SaveChangesAsync();

            var detalle = MapearADetalle(lote, lote.Estanque, lote.UsuarioSiembra?.NombreCompleto ?? "Encargado de Crianza");
            return Resultado<SiembraDetalleDto>.Ok(detalle, $"Lote '{lote.CodigoLote}' actualizado correctamente.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al actualizar la siembra #{Id}", dto.Id);
            return Resultado<SiembraDetalleDto>.Falla("No se pudo actualizar el registro de siembra.", new() { "Error interno al guardar los cambios en la base de datos." });
        }
    }

    private static SiembraDetalleDto MapearADetalle(Lote lote, Estanque estanque, string nombreResponsable)
    {
        return new SiembraDetalleDto
        {
            Id = lote.Id,
            CodigoLote = lote.CodigoLote,
            EstanqueId = estanque.Id,
            CodigoEstanque = estanque.Codigo,
            NombreEstanque = estanque.Nombre,
            Especie = lote.Especie,
            FechaSiembra = lote.FechaSiembra,
            FechaEstimadaCosecha = lote.FechaEstimadaCosecha ?? lote.FechaSiembra.AddMonths(6),
            CantidadSembrada = lote.CantidadAlevinesSembrados,
            PoblacionActual = lote.PoblacionActualEstimada,
            CostoUnitarioAlevin = lote.CostoUnitarioAlevin,
            CostoTotalInicial = lote.CostoTotalInicialAlevines,
            VerificacionLlenadoAgua = lote.VerificacionLlenadoAgua,
            VerificacionOxigenacion = lote.VerificacionOxigenacionPrevia,
            ConfirmacionAlertaDensidad = lote.ConfirmacionAlertaDensidad,
            EstadoLote = lote.EstadoLote,
            DiasTranscurridos = Math.Max(0, (int)(DateTime.Now - lote.FechaSiembra).TotalDays),
            NombreResponsable = nombreResponsable
        };
    }
}

