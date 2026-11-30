using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using AquaSys.Aplication.DTOs;
using AquaSys.Aplication.Result;
using AquaSys.Aplication.Contracts.Services;
using AquaSys.Domain.Entities;
using AquaSys.Domain.Exceptions;
using AquaSys.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace AquaSys.Infrastructure.Services;

/// <summary>
/// Implementación del servicio de aplicación para la clasificación de cosecha final,
/// biomasa comercial apta y cálculo de tasa de rechazo (HU-08 / RN-07).
/// Gestiona la separación entre pescado comercial (0.50 a 1.25 lb) y rechazo (< 0.50 lb),
/// la acreditación de stock vendible para el despacho (HU-11), el cálculo de mermas y la liberación del estanque.
/// </summary>
public class CosechaService : ICosechaService
{
    private const string ModuloCosecha = "Muestreo y Cosecha";
    private const string EstadoEnCria = "En cría";
    private const string EstadoCosechaParcial = "En cosecha parcial";
    private const string EstadoLoteCerrado = "Cosechado / Cerrado";
    private const string EstadoEstanqueMantenimiento = "Mantenimiento";
    private const string EstadoEstanqueDisponible = "Disponible";

    private readonly AquaSysDbContext _context;
    private readonly ILogger<CosechaService> _logger;

    public CosechaService(AquaSysDbContext context, ILogger<CosechaService> logger)
    {
        _context = context;
        _logger = logger;
    }

    /// <summary>
    /// HU-08: Registra la cosecha de un lote (parcial o total), evalúa los rendimientos comerciales,
    /// calcula merma frente a la siembra inicial, acredita biomasa para venta y gestiona el ciclo del estanque.
    /// </summary>
    public async Task<Resultado<CosechaDetalleDto>> RegistrarCosechaAsync(RegistrarCosechaDto dto)
    {
        try
        {
            var errores = new List<string>();

            // 1. Control de autorización por roles (RN-10 / RNF-03)
            var usuario = await _context.Usuarios.FindAsync(dto.UsuarioId);
            if (usuario == null || !usuario.Activo)
            {
                errores.Add("El usuario especificado no existe o está inactivo en el sistema.");
                return Resultado<CosechaDetalleDto>.NoAutorizado("Usuario no autorizado para registrar cosechas.");
            }

            bool esRolAutorizado = usuario.Rol.Contains("Crianza", StringComparison.OrdinalIgnoreCase) ||
                                   usuario.Rol.Contains("Producción", StringComparison.OrdinalIgnoreCase) ||
                                   usuario.Rol.Contains("Propietario", StringComparison.OrdinalIgnoreCase) ||
                                   usuario.Rol.Contains("Administrador", StringComparison.OrdinalIgnoreCase);

            if (!esRolAutorizado)
            {
                errores.Add($"El usuario '{usuario.NombreCompleto}' con rol '{usuario.Rol}' no tiene permisos para registrar cosechas.");
                return Resultado<CosechaDetalleDto>.NoAutorizado("Acceso denegado: solo el Encargado de Crianza o Administrador pueden registrar cosechas.");
            }

            // 2. Validación de estanque existente
            var estanque = await _context.Estanques.FindAsync(dto.EstanqueId);
            if (estanque == null)
            {
                return Resultado<CosechaDetalleDto>.NoEncontrado(MensajesDominio.EstanqueNoEncontrado(dto.EstanqueId));
            }

            // 3. Validación de lote en cría o cosecha parcial
            Lote? lote = null;
            if (dto.LoteId.HasValue && dto.LoteId.Value > 0)
            {
                lote = await _context.Lotes
                    .Include(l => l.Cosechas)
                    .FirstOrDefaultAsync(l => l.Id == dto.LoteId.Value && l.EstanqueId == dto.EstanqueId);

                if (lote == null)
                {
                    return Resultado<CosechaDetalleDto>.NoEncontrado($"El lote #{dto.LoteId.Value} no existe o no pertenece al estanque {estanque.Codigo}.");
                }
            }
            else
            {
                lote = await _context.Lotes
                    .Include(l => l.Cosechas)
                    .Where(l => l.EstanqueId == dto.EstanqueId && l.EstadoLote != EstadoLoteCerrado)
                    .OrderByDescending(l => l.FechaSiembra)
                    .FirstOrDefaultAsync();
            }

            if (lote == null)
            {
                bool existenLotesCerrados = await _context.Lotes.AnyAsync(l => l.EstanqueId == dto.EstanqueId);
                string mensajeSinLote = existenLotesCerrados
                    ? MensajesDominio.LoteYaCerradoParaCosecha(estanque.Codigo)
                    : MensajesDominio.EstanqueSinLoteParaCosecha(estanque.Codigo);

                errores.Add(mensajeSinLote);
                return Resultado<CosechaDetalleDto>.Falla(mensajeSinLote, errores, 400, "RN-07");
            }

            if (lote.EstadoLote.Equals(EstadoLoteCerrado, StringComparison.OrdinalIgnoreCase))
            {
                string mensajeCerrado = MensajesDominio.LoteYaCerradoParaCosecha(lote.CodigoLote);
                errores.Add(mensajeCerrado);
                return Resultado<CosechaDetalleDto>.Falla(mensajeCerrado, errores, 400, "RN-07");
            }

            // 4. Validación de tipo de cosecha
            string tipoCosechaNormalizado = dto.TipoCosecha?.Trim().ToLowerInvariant() switch
            {
                "parcial" => "Parcial",
                "total" => "Total",
                _ => string.Empty
            };

            if (string.IsNullOrEmpty(tipoCosechaNormalizado))
            {
                errores.Add(MensajesDominio.TipoCosechaInvalido);
                return Resultado<CosechaDetalleDto>.Falla(MensajesDominio.TipoCosechaInvalido, errores, 400, "RN-07");
            }

            // 5. Validación de ejemplares y biomasas (RN-07)
            int totalEjemplaresCosecha = dto.EjemplaresComercialesAptos + dto.EjemplaresRechazo;
            if (totalEjemplaresCosecha <= 0)
            {
                errores.Add(MensajesDominio.EjemplaresAptosORechazoRequeridos);
                return Resultado<CosechaDetalleDto>.Falla(MensajesDominio.EjemplaresAptosORechazoRequeridos, errores, 400, "RN-07");
            }

            // Población viva disponible en el lote
            int poblacionDisponibleLote = lote.PoblacionActualEstimada > 0 ? lote.PoblacionActualEstimada : lote.CantidadAlevinesSembrados;
            if (totalEjemplaresCosecha > poblacionDisponibleLote)
            {
                string mensajeExceso = MensajesDominio.EjemplaresCosechaExcedenPoblacion(totalEjemplaresCosecha, poblacionDisponibleLote);
                errores.Add(mensajeExceso);
                return Resultado<CosechaDetalleDto>.Falla(mensajeExceso, errores, 400, "RN-07");
            }

            if (dto.EjemplaresComercialesAptos > 0 && dto.LibrasBiomasaComercialApta <= 0)
            {
                errores.Add(MensajesDominio.LibrasBiomasaAptaInvalidas);
                return Resultado<CosechaDetalleDto>.Falla(MensajesDominio.LibrasBiomasaAptaInvalidas, errores, 400, "RN-07");
            }

            if (dto.EjemplaresRechazo > 0 && dto.LibrasBiomasaRechazo < 0)
            {
                errores.Add(MensajesDominio.LibrasBiomasaRechazoInvalidas);
                return Resultado<CosechaDetalleDto>.Falla(MensajesDominio.LibrasBiomasaRechazoInvalidas, errores, 400, "RN-07");
            }

            // Validación de nuevo estado de estanque al cerrar ciclo
            bool confirmaCierreCiclo = tipoCosechaNormalizado == "Total" || dto.ConfirmaCierreCiclo;
            string? nuevoEstadoEstanqueNormalizado = null;

            if (confirmaCierreCiclo)
            {
                nuevoEstadoEstanqueNormalizado = dto.NuevoEstadoEstanque?.Trim().ToLowerInvariant() switch
                {
                    "disponible" => EstadoEstanqueDisponible,
                    "mantenimiento" => EstadoEstanqueMantenimiento,
                    _ => EstadoEstanqueMantenimiento // Por defecto a mantenimiento para limpieza
                };
            }

            // 6. Cálculos matemáticos y métricas de rendimiento comercial (HU-08 / RN-07)
            decimal totalLibrasCosechadas = Math.Round(dto.LibrasBiomasaComercialApta + dto.LibrasBiomasaRechazo, 2);
            decimal pesoPromedioApto = dto.EjemplaresComercialesAptos > 0
                ? Math.Round(dto.LibrasBiomasaComercialApta / dto.EjemplaresComercialesAptos, 2)
                : 0.00m;

            decimal pesoPromedioRechazo = dto.EjemplaresRechazo > 0
                ? Math.Round(dto.LibrasBiomasaRechazo / dto.EjemplaresRechazo, 2)
                : 0.00m;

            decimal porcentajeBiomasaComercial = totalLibrasCosechadas > 0
                ? Math.Round((dto.LibrasBiomasaComercialApta / totalLibrasCosechadas) * 100m, 2)
                : 0.00m;

            decimal tasaRechazoPorcentaje = totalLibrasCosechadas > 0
                ? Math.Round((dto.LibrasBiomasaRechazo / totalLibrasCosechadas) * 100m, 2)
                : 0.00m;

            int poblacionInicialRef = lote.CantidadAlevinesSembrados > 0 ? lote.CantidadAlevinesSembrados : 3000;

            // Histórico previo de ejemplares cosechados en este lote
            int ejemplaresPreviamenteCosechados = lote.Cosechas.Sum(c => c.TotalEjemplaresCosechados);
            int totalEjemplaresAcumulados = ejemplaresPreviamenteCosechados + totalEjemplaresCosecha;

            // Cálculo de merma: diferencia frente a los alevines sembrados
            int mermaEjemplares = 0;
            decimal porcentajeMerma = 0.00m;

            if (confirmaCierreCiclo)
            {
                mermaEjemplares = Math.Max(0, poblacionInicialRef - totalEjemplaresAcumulados);
                porcentajeMerma = poblacionInicialRef > 0
                    ? Math.Round((mermaEjemplares / (decimal)poblacionInicialRef) * 100m, 2)
                    : 0.00m;
            }
            else
            {
                // En cosecha parcial se proyecta la merma parcial no cosechada si se redujo la población
                mermaEjemplares = Math.Max(0, poblacionDisponibleLote - totalEjemplaresCosecha);
            }

            // 7. Transacción atómica de persistencia (RNF-05)
            using var transaction = await _context.Database.BeginTransactionAsync();

            var cosecha = new Cosecha
            {
                EstanqueId = estanque.Id,
                LoteId = lote.Id,
                FechaCosecha = dto.FechaCosecha,
                TipoCosecha = tipoCosechaNormalizado,
                PoblacionInicialReferencia = poblacionInicialRef,
                EjemplaresComercialesAptos = dto.EjemplaresComercialesAptos,
                LibrasBiomasaComercialApta = dto.LibrasBiomasaComercialApta,
                EjemplaresRechazo = dto.EjemplaresRechazo,
                LibrasBiomasaRechazo = dto.LibrasBiomasaRechazo,
                TotalEjemplaresCosechados = totalEjemplaresCosecha,
                TotalLibrasCosechadas = totalLibrasCosechadas,
                PorcentajeBiomasaComercial = porcentajeBiomasaComercial,
                TasaRechazoPorcentaje = tasaRechazoPorcentaje,
                MermaEjemplares = mermaEjemplares,
                PorcentajeMerma = porcentajeMerma,
                LibrasHabilitadasParaVenta = dto.LibrasBiomasaComercialApta,
                LibrasDisponiblesActuales = dto.LibrasBiomasaComercialApta,
                ConfirmaCierreCiclo = confirmaCierreCiclo,
                NuevoEstadoEstanque = nuevoEstadoEstanqueNormalizado,
                Observaciones = dto.Observaciones?.Trim(),
                UsuarioResponsableId = usuario.Id,
                FechaCreacion = DateTime.Now
            };

            _context.Cosechas.Add(cosecha);

            // Acreditación de biomasa disponible para venta al lote (HU-08 Escenario 2 / HU-11)
            lote.BiomasaComercialDisponibleLibras = Math.Round(lote.BiomasaComercialDisponibleLibras + dto.LibrasBiomasaComercialApta, 2);

            // Actualización de población y estado de lote y estanque (HU-08 Escenario 3)
            if (confirmaCierreCiclo)
            {
                lote.EstadoLote = EstadoLoteCerrado;
                lote.FechaCierreCiclo = dto.FechaCosecha;
                lote.PoblacionActualEstimada = 0;

                if (nuevoEstadoEstanqueNormalizado == EstadoEstanqueMantenimiento)
                {
                    estanque.Estado = EstadoEstanqueMantenimiento;
                    estanque.MotivoMantenimiento = $"Cierre de cosecha de lote {lote.CodigoLote}. Limpieza y desinfección de geomembrana previa a nueva siembra.";
                    estanque.FechaUltimoMantenimiento = DateTime.Now;
                }
                else
                {
                    estanque.Estado = EstadoEstanqueDisponible;
                    estanque.MotivoMantenimiento = null;
                }
            }
            else
            {
                lote.EstadoLote = EstadoCosechaParcial;
                lote.PoblacionActualEstimada = Math.Max(0, poblacionDisponibleLote - totalEjemplaresCosecha);
                estanque.Estado = EstadoEnCria;
            }

            lote.FechaUltimaModificacion = DateTime.Now;
            estanque.FechaUltimaModificacion = DateTime.Now;

            // Registro inmutable en bitácora de auditoría (RNF-06)
            var auditoria = new BitacoraAuditoria
            {
                FechaHoraEvento = DateTime.Now,
                UsuarioId = usuario.Id,
                RolUsuarioEnEvento = usuario.Rol,
                Modulo = ModuloCosecha,
                TipoOperacion = "RegistroCosecha",
                EntidadAfectada = nameof(Cosecha),
                DescripcionOperacion = $"Cosecha {tipoCosechaNormalizado} en estanque {estanque.Codigo} (Lote: {lote.CodigoLote}): {dto.EjemplaresComercialesAptos} ejemplares aptos ({dto.LibrasBiomasaComercialApta:N2} lb) y {dto.EjemplaresRechazo} rechazo ({dto.LibrasBiomasaRechazo:N2} lb). Tasa rechazo: {tasaRechazoPorcentaje:N2}%. Libras acreditadas a venta: {dto.LibrasBiomasaComercialApta:N2} lb. Estanque: {estanque.Estado}.",
                ValoresNuevosJson = JsonSerializer.Serialize(new
                {
                    CosechaTipo = tipoCosechaNormalizado,
                    Estanque = estanque.Codigo,
                    Lote = lote.CodigoLote,
                    AptosEjemplares = dto.EjemplaresComercialesAptos,
                    AptosLibras = dto.LibrasBiomasaComercialApta,
                    RechazoEjemplares = dto.EjemplaresRechazo,
                    RechazoLibras = dto.LibrasBiomasaRechazo,
                    LibrasHabilitadasVenta = dto.LibrasBiomasaComercialApta,
                    ConfirmaCierreCiclo = confirmaCierreCiclo,
                    NuevoEstadoEstanque = estanque.Estado,
                    NuevoEstadoLote = lote.EstadoLote
                }),
                EsInalterable = true
            };

            _context.BitacorasAuditoria.Add(auditoria);

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            int diasCultivo = lote.CalcularDiasEdad(dto.FechaCosecha);
            string mensajeEvaluacion = ConstruirMensajeEvaluacion(tipoCosechaNormalizado, dto.EjemplaresComercialesAptos, dto.LibrasBiomasaComercialApta, dto.EjemplaresRechazo, tasaRechazoPorcentaje, mermaEjemplares, porcentajeMerma, confirmaCierreCiclo, estanque.Estado);

            var detalleDto = new CosechaDetalleDto
            {
                Id = cosecha.Id,
                FechaCosecha = cosecha.FechaCosecha,
                EstanqueId = estanque.Id,
                CodigoEstanque = estanque.Codigo,
                NombreEstanque = estanque.Nombre,
                LoteId = lote.Id,
                CodigoLote = lote.CodigoLote,
                DiasCultivoCiclo = diasCultivo,
                TipoCosecha = cosecha.TipoCosecha,
                PoblacionInicialReferencia = cosecha.PoblacionInicialReferencia,
                PoblacionRestanteLote = lote.PoblacionActualEstimada,
                EjemplaresComercialesAptos = cosecha.EjemplaresComercialesAptos,
                LibrasBiomasaComercialApta = cosecha.LibrasBiomasaComercialApta,
                PesoPromedioAptoLibras = pesoPromedioApto,
                EjemplaresRechazo = cosecha.EjemplaresRechazo,
                LibrasBiomasaRechazo = cosecha.LibrasBiomasaRechazo,
                PesoPromedioRechazoLibras = pesoPromedioRechazo,
                TotalEjemplaresCosechados = cosecha.TotalEjemplaresCosechados,
                TotalLibrasCosechadas = cosecha.TotalLibrasCosechadas,
                PorcentajeBiomasaComercial = cosecha.PorcentajeBiomasaComercial,
                TasaRechazoPorcentaje = cosecha.TasaRechazoPorcentaje,
                MermaEjemplares = cosecha.MermaEjemplares,
                PorcentajeMerma = cosecha.PorcentajeMerma,
                LibrasHabilitadasParaVenta = cosecha.LibrasHabilitadasParaVenta,
                LibrasDisponiblesActuales = cosecha.LibrasDisponiblesActuales,
                BiomasaComercialAcumuladaLote = lote.BiomasaComercialDisponibleLibras,
                ConfirmaCierreCiclo = cosecha.ConfirmaCierreCiclo,
                NuevoEstadoEstanque = cosecha.NuevoEstadoEstanque,
                EstadoLoteResultante = lote.EstadoLote,
                EstadoEstanqueResultante = estanque.Estado,
                Observaciones = cosecha.Observaciones,
                UsuarioResponsableId = usuario.Id,
                NombreUsuarioResponsable = usuario.NombreCompleto,
                MensajeEvaluacion = mensajeEvaluacion
            };

            return Resultado<CosechaDetalleDto>.Ok(detalleDto, "Cosecha registrada y clasificada con éxito. Biomasa comercial acreditada para despacho (HU-08, RN-07).");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al procesar el registro de cosecha en el estanque #{EstanqueId}", dto.EstanqueId);
            return Resultado<CosechaDetalleDto>.Falla("Error interno al procesar la cosecha.", new() { ex.Message }, 500);
        }
    }

    /// <summary>
    /// HU-08: Obtiene el historial cronológico de cosechas con filtros opcionales.
    /// </summary>
    public async Task<Resultado<List<CosechaDetalleDto>>> ObtenerHistorialAsync(
        int? estanqueId = null, int? loteId = null, DateTime? fechaInicio = null, DateTime? fechaFin = null)
    {
        try
        {
            var query = _context.Cosechas
                .AsNoTracking()
                .Include(c => c.Estanque)
                .Include(c => c.Lote)
                .Include(c => c.UsuarioResponsable)
                .AsQueryable();

            if (estanqueId.HasValue && estanqueId.Value > 0)
            {
                query = query.Where(c => c.EstanqueId == estanqueId.Value);
            }

            if (loteId.HasValue && loteId.Value > 0)
            {
                query = query.Where(c => c.LoteId == loteId.Value);
            }

            if (fechaInicio.HasValue)
            {
                query = query.Where(c => c.FechaCosecha >= fechaInicio.Value);
            }

            if (fechaFin.HasValue)
            {
                query = query.Where(c => c.FechaCosecha <= fechaFin.Value);
            }

            var lista = await query
                .OrderByDescending(c => c.FechaCosecha)
                .Select(c => new CosechaDetalleDto
                {
                    Id = c.Id,
                    FechaCosecha = c.FechaCosecha,
                    EstanqueId = c.EstanqueId,
                    CodigoEstanque = c.Estanque.Codigo,
                    NombreEstanque = c.Estanque.Nombre,
                    LoteId = c.LoteId,
                    CodigoLote = c.Lote.CodigoLote,
                    DiasCultivoCiclo = c.Lote.CalcularDiasEdad(c.FechaCosecha),
                    TipoCosecha = c.TipoCosecha,
                    PoblacionInicialReferencia = c.PoblacionInicialReferencia,
                    PoblacionRestanteLote = c.Lote.PoblacionActualEstimada,
                    EjemplaresComercialesAptos = c.EjemplaresComercialesAptos,
                    LibrasBiomasaComercialApta = c.LibrasBiomasaComercialApta,
                    PesoPromedioAptoLibras = c.EjemplaresComercialesAptos > 0 ? Math.Round(c.LibrasBiomasaComercialApta / c.EjemplaresComercialesAptos, 2) : 0.00m,
                    EjemplaresRechazo = c.EjemplaresRechazo,
                    LibrasBiomasaRechazo = c.LibrasBiomasaRechazo,
                    PesoPromedioRechazoLibras = c.EjemplaresRechazo > 0 ? Math.Round(c.LibrasBiomasaRechazo / c.EjemplaresRechazo, 2) : 0.00m,
                    TotalEjemplaresCosechados = c.TotalEjemplaresCosechados,
                    TotalLibrasCosechadas = c.TotalLibrasCosechadas,
                    PorcentajeBiomasaComercial = c.PorcentajeBiomasaComercial,
                    TasaRechazoPorcentaje = c.TasaRechazoPorcentaje,
                    MermaEjemplares = c.MermaEjemplares,
                    PorcentajeMerma = c.PorcentajeMerma,
                    LibrasHabilitadasParaVenta = c.LibrasHabilitadasParaVenta,
                    LibrasDisponiblesActuales = c.LibrasDisponiblesActuales,
                    BiomasaComercialAcumuladaLote = c.Lote.BiomasaComercialDisponibleLibras,
                    ConfirmaCierreCiclo = c.ConfirmaCierreCiclo,
                    NuevoEstadoEstanque = c.NuevoEstadoEstanque,
                    EstadoLoteResultante = c.Lote.EstadoLote,
                    EstadoEstanqueResultante = c.Estanque.Estado,
                    Observaciones = c.Observaciones,
                    UsuarioResponsableId = c.UsuarioResponsableId,
                    NombreUsuarioResponsable = c.UsuarioResponsable.NombreCompleto,
                    MensajeEvaluacion = $"Cosecha {c.TipoCosecha}: {c.LibrasBiomasaComercialApta:N2} lb aptas ({c.PorcentajeBiomasaComercial:N1}%) | Rechazo: {c.LibrasBiomasaRechazo:N2} lb ({c.TasaRechazoPorcentaje:N1}%)"
                })
                .ToListAsync();

            return Resultado<List<CosechaDetalleDto>>.Ok(lista, $"Se encontraron {lista.Count} registros de cosecha.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al consultar historial de cosechas");
            return Resultado<List<CosechaDetalleDto>>.Falla("Error al consultar el historial de cosechas.", new() { ex.Message }, 500);
        }
    }

    /// <summary>
    /// HU-08: Obtiene el detalle de una cosecha específica.
    /// </summary>
    public async Task<Resultado<CosechaDetalleDto>> ObtenerPorIdAsync(int id)
    {
        try
        {
            var c = await _context.Cosechas
                .AsNoTracking()
                .Include(c => c.Estanque)
                .Include(c => c.Lote)
                .Include(c => c.UsuarioResponsable)
                .FirstOrDefaultAsync(c => c.Id == id);

            if (c == null)
            {
                return Resultado<CosechaDetalleDto>.NoEncontrado($"No se encontró el registro de cosecha #{id}.");
            }

            var detalle = new CosechaDetalleDto
            {
                Id = c.Id,
                FechaCosecha = c.FechaCosecha,
                EstanqueId = c.EstanqueId,
                CodigoEstanque = c.Estanque.Codigo,
                NombreEstanque = c.Estanque.Nombre,
                LoteId = c.LoteId,
                CodigoLote = c.Lote.CodigoLote,
                DiasCultivoCiclo = c.Lote.CalcularDiasEdad(c.FechaCosecha),
                TipoCosecha = c.TipoCosecha,
                PoblacionInicialReferencia = c.PoblacionInicialReferencia,
                PoblacionRestanteLote = c.Lote.PoblacionActualEstimada,
                EjemplaresComercialesAptos = c.EjemplaresComercialesAptos,
                LibrasBiomasaComercialApta = c.LibrasBiomasaComercialApta,
                PesoPromedioAptoLibras = c.EjemplaresComercialesAptos > 0 ? Math.Round(c.LibrasBiomasaComercialApta / c.EjemplaresComercialesAptos, 2) : 0.00m,
                EjemplaresRechazo = c.EjemplaresRechazo,
                LibrasBiomasaRechazo = c.LibrasBiomasaRechazo,
                PesoPromedioRechazoLibras = c.EjemplaresRechazo > 0 ? Math.Round(c.LibrasBiomasaRechazo / c.EjemplaresRechazo, 2) : 0.00m,
                TotalEjemplaresCosechados = c.TotalEjemplaresCosechados,
                TotalLibrasCosechadas = c.TotalLibrasCosechadas,
                PorcentajeBiomasaComercial = c.PorcentajeBiomasaComercial,
                TasaRechazoPorcentaje = c.TasaRechazoPorcentaje,
                MermaEjemplares = c.MermaEjemplares,
                PorcentajeMerma = c.PorcentajeMerma,
                LibrasHabilitadasParaVenta = c.LibrasHabilitadasParaVenta,
                LibrasDisponiblesActuales = c.LibrasDisponiblesActuales,
                BiomasaComercialAcumuladaLote = c.Lote.BiomasaComercialDisponibleLibras,
                ConfirmaCierreCiclo = c.ConfirmaCierreCiclo,
                NuevoEstadoEstanque = c.NuevoEstadoEstanque,
                EstadoLoteResultante = c.Lote.EstadoLote,
                EstadoEstanqueResultante = c.Estanque.Estado,
                Observaciones = c.Observaciones,
                UsuarioResponsableId = c.UsuarioResponsableId,
                NombreUsuarioResponsable = c.UsuarioResponsable.NombreCompleto,
                MensajeEvaluacion = $"Cosecha #{c.Id} ({c.TipoCosecha}): {c.LibrasBiomasaComercialApta:N2} lb de biomasa apta comercial (0.50 a 1.25 lb/pez) y {c.LibrasBiomasaRechazo:N2} lb de rechazo."
            };

            return Resultado<CosechaDetalleDto>.Ok(detalle);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al obtener cosecha #{Id}", id);
            return Resultado<CosechaDetalleDto>.Falla("Error al obtener el detalle de la cosecha.", new() { ex.Message }, 500);
        }
    }

    /// <summary>
    /// HU-08: Obtiene el resumen consolidado de cosechas para un lote (aptos, rechazo, merma, saldo venta).
    /// </summary>
    public async Task<Resultado<ResumenCosechasLoteDto>> ObtenerResumenPorLoteAsync(int loteId)
    {
        try
        {
            var lote = await _context.Lotes
                .AsNoTracking()
                .Include(l => l.Estanque)
                .Include(l => l.Cosechas)
                    .ThenInclude(c => c.UsuarioResponsable)
                .FirstOrDefaultAsync(l => l.Id == loteId);

            if (lote == null)
            {
                return Resultado<ResumenCosechasLoteDto>.NoEncontrado($"No se encontró el lote #{loteId}.");
            }

            var cosechas = lote.Cosechas
                .OrderByDescending(c => c.FechaCosecha)
                .Select(c => new CosechaDetalleDto
                {
                    Id = c.Id,
                    FechaCosecha = c.FechaCosecha,
                    EstanqueId = lote.EstanqueId,
                    CodigoEstanque = lote.Estanque.Codigo,
                    NombreEstanque = lote.Estanque.Nombre,
                    LoteId = lote.Id,
                    CodigoLote = lote.CodigoLote,
                    DiasCultivoCiclo = lote.CalcularDiasEdad(c.FechaCosecha),
                    TipoCosecha = c.TipoCosecha,
                    PoblacionInicialReferencia = c.PoblacionInicialReferencia,
                    PoblacionRestanteLote = lote.PoblacionActualEstimada,
                    EjemplaresComercialesAptos = c.EjemplaresComercialesAptos,
                    LibrasBiomasaComercialApta = c.LibrasBiomasaComercialApta,
                    PesoPromedioAptoLibras = c.EjemplaresComercialesAptos > 0 ? Math.Round(c.LibrasBiomasaComercialApta / c.EjemplaresComercialesAptos, 2) : 0.00m,
                    EjemplaresRechazo = c.EjemplaresRechazo,
                    LibrasBiomasaRechazo = c.LibrasBiomasaRechazo,
                    PesoPromedioRechazoLibras = c.EjemplaresRechazo > 0 ? Math.Round(c.LibrasBiomasaRechazo / c.EjemplaresRechazo, 2) : 0.00m,
                    TotalEjemplaresCosechados = c.TotalEjemplaresCosechados,
                    TotalLibrasCosechadas = c.TotalLibrasCosechadas,
                    PorcentajeBiomasaComercial = c.PorcentajeBiomasaComercial,
                    TasaRechazoPorcentaje = c.TasaRechazoPorcentaje,
                    MermaEjemplares = c.MermaEjemplares,
                    PorcentajeMerma = c.PorcentajeMerma,
                    LibrasHabilitadasParaVenta = c.LibrasHabilitadasParaVenta,
                    LibrasDisponiblesActuales = c.LibrasDisponiblesActuales,
                    BiomasaComercialAcumuladaLote = lote.BiomasaComercialDisponibleLibras,
                    ConfirmaCierreCiclo = c.ConfirmaCierreCiclo,
                    NuevoEstadoEstanque = c.NuevoEstadoEstanque,
                    EstadoLoteResultante = lote.EstadoLote,
                    EstadoEstanqueResultante = lote.Estanque.Estado,
                    Observaciones = c.Observaciones,
                    UsuarioResponsableId = c.UsuarioResponsableId,
                    NombreUsuarioResponsable = c.UsuarioResponsable.NombreCompleto,
                    MensajeEvaluacion = $"Cosecha: {c.LibrasBiomasaComercialApta:N2} lb aptas comercial"
                })
                .ToList();

            int totalAptos = lote.Cosechas.Sum(c => c.EjemplaresComercialesAptos);
            decimal totalLibrasAptas = lote.Cosechas.Sum(c => c.LibrasBiomasaComercialApta);
            int totalRechazo = lote.Cosechas.Sum(c => c.EjemplaresRechazo);
            decimal totalLibrasRechazo = lote.Cosechas.Sum(c => c.LibrasBiomasaRechazo);
            int totalCosechados = totalAptos + totalRechazo;
            decimal totalLibrasGlobal = Math.Round(totalLibrasAptas + totalLibrasRechazo, 2);

            decimal pctBiomasaGlobal = totalLibrasGlobal > 0 ? Math.Round((totalLibrasAptas / totalLibrasGlobal) * 100m, 2) : 0.00m;
            decimal pctRechazoGlobal = totalLibrasGlobal > 0 ? Math.Round((totalLibrasRechazo / totalLibrasGlobal) * 100m, 2) : 0.00m;

            int poblacionInicial = lote.CantidadAlevinesSembrados > 0 ? lote.CantidadAlevinesSembrados : 3000;
            int mermaTotal = Math.Max(0, poblacionInicial - totalCosechados);
            decimal pctMermaGlobal = poblacionInicial > 0 ? Math.Round((mermaTotal / (decimal)poblacionInicial) * 100m, 2) : 0.00m;
            decimal tasaSupervivencia = poblacionInicial > 0 ? Math.Round((totalCosechados / (decimal)poblacionInicial) * 100m, 2) : 0.00m;

            decimal saldoVentaDisponible = lote.Cosechas.Sum(c => c.LibrasDisponiblesActuales);
            DateTime fechaReferencia = lote.FechaCierreCiclo ?? DateTime.Now;
            int diasCultivoTotal = lote.CalcularDiasEdad(fechaReferencia);

            var resumen = new ResumenCosechasLoteDto
            {
                LoteId = lote.Id,
                CodigoLote = lote.CodigoLote,
                EstanqueId = lote.EstanqueId,
                CodigoEstanque = lote.Estanque.Codigo,
                NombreEstanque = lote.Estanque.Nombre,
                FechaSiembra = lote.FechaSiembra,
                FechaCierreCiclo = lote.FechaCierreCiclo,
                DiasCultivoCiclo = diasCultivoTotal,
                PoblacionInicial = poblacionInicial,
                PoblacionVivaActual = lote.PoblacionActualEstimada,
                TotalCosechasRealizadas = lote.Cosechas.Count,
                TotalEjemplaresCosechados = totalCosechados,
                TotalLibrasAptasCosechadas = totalLibrasAptas,
                TotalLibrasRechazoCosechadas = totalLibrasRechazo,
                TotalLibrasCosechadas = totalLibrasGlobal,
                PorcentajeBiomasaComercialGlobal = pctBiomasaGlobal,
                TasaRechazoGlobalPorcentaje = pctRechazoGlobal,
                MermaTotalEjemplares = mermaTotal,
                PorcentajeMermaGlobal = pctMermaGlobal,
                TasaSupervivenciaGlobalPorcentaje = tasaSupervivencia,
                SaldoLibrasDisponiblesVenta = saldoVentaDisponible,
                EstadoLote = lote.EstadoLote,
                Cosechas = cosechas
            };

            return Resultado<ResumenCosechasLoteDto>.Ok(resumen);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al obtener resumen de cosechas para lote #{LoteId}", loteId);
            return Resultado<ResumenCosechasLoteDto>.Falla("Error al obtener el resumen de cosechas del lote.", new() { ex.Message }, 500);
        }
    }

    /// <summary>
    /// HU-08 Escenario 2 / HU-11: Consulta el saldo total de biomasa comercial apta disponible para el punto de venta.
    /// </summary>
    public async Task<Resultado<decimal>> ObtenerBiomasaDisponibleParaVentaAsync(int? estanqueId = null)
    {
        try
        {
            var query = _context.Cosechas
                .AsNoTracking()
                .Where(c => c.LibrasDisponiblesActuales > 0);

            if (estanqueId.HasValue && estanqueId.Value > 0)
            {
                query = query.Where(c => c.EstanqueId == estanqueId.Value);
            }

            decimal totalLibras = await query.SumAsync(c => c.LibrasDisponiblesActuales);
            return Resultado<decimal>.Ok(totalLibras, $"Total biomasa comercial apta disponible para venta: {totalLibras:N2} lb.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al consultar biomasa disponible para venta");
            return Resultado<decimal>.Falla("Error al consultar la biomasa disponible para venta.", new() { ex.Message }, 500);
        }
    }

    private static string ConstruirMensajeEvaluacion(
        string tipoCosecha, int aptos, decimal librasAptas, int rechazo,
        decimal tasaRechazoPct, int merma, decimal pctMerma, bool cierreCiclo, string estadoEstanque)
    {
        string baseMsg = $"Cosecha {tipoCosecha} registrada: {aptos} ejemplares aptos ({librasAptas:N2} lb comercial) y {rechazo} rechazo (Tasa de rechazo: {tasaRechazoPct:N2}%).";

        if (cierreCiclo)
        {
            return $"{baseMsg} Ciclo de cultivo cerrado definitivamente. Merma total estimada: {merma} tilapias ({pctMerma:N2}%). El estanque pasa a estado '{estadoEstanque}'. Biomasa habilitada para venta en despacho (HU-08 / HU-11).";
        }

        return $"{baseMsg} Despesque parcial completado. {librasAptas:N2} lb de biomasa comercial acreditadas para venta. El lote continúa en cría activa.";
    }
}
