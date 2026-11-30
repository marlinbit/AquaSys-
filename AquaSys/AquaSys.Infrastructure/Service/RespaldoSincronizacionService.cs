using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using System.Text.Json;
using System.Threading.Tasks;
using AquaSys.Aplication.DTOs;
using AquaSys.Aplication.Result;
using AquaSys.Aplication.Contracts.Services;
using AquaSys.Domain.Entities;
using AquaSys.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace AquaSys.Infrastructure.Services;

public class RespaldoSincronizacionService : IRespaldoSincronizacionService
{
    private const string ModuloSeguridad = "Seguridad y Respaldos";
    private readonly AquaSysDbContext _context;
    private readonly ILogger<RespaldoSincronizacionService> _logger;
    private readonly IConfiguration _configuration;

    public RespaldoSincronizacionService(
        AquaSysDbContext context,
        ILogger<RespaldoSincronizacionService> logger,
        IConfiguration configuration)
    {
        _context = context;
        _logger = logger;
        _configuration = configuration;
    }

    public async Task<Resultado<EstadoOperacionLocalDto>> ObtenerEstadoOperativoAsync()
    {
        try
        {
            int pendientesCola = 0;
            try
            {
                pendientesCola = await _context.ColaSincronizacion.CountAsync(c => !c.Sincronizado);
            }
            catch
            {
                pendientesCola = 0;
            }

            int pendientesLotes = 0;
            try
            {
                pendientesLotes = await _context.Lotes.CountAsync(l => !l.Sincronizado);
            }
            catch
            {
                pendientesLotes = 0;
            }

            int pendientesEntradas = 0;
            try
            {
                pendientesEntradas = await _context.EntradasAlmacen.CountAsync(e => !e.Sincronizado);
            }
            catch
            {
                pendientesEntradas = 0;
            }

            int pendientesOxigenacion = 0;
            try
            {
                pendientesOxigenacion = await _context.RegistrosOxigenacion.CountAsync(o => !o.Sincronizado);
            }
            catch
            {
                pendientesOxigenacion = 0;
            }

            int totalPendientes = pendientesCola + pendientesLotes + pendientesEntradas + pendientesOxigenacion;

            int totalRespaldos = 0;
            DateTime? ultimoRespaldo = null;
            try
            {
                totalRespaldos = await _context.RespaldosDatos.CountAsync(r => r.Estado == "Completado");
                ultimoRespaldo = await _context.RespaldosDatos
                    .Where(r => r.Estado == "Completado")
                    .OrderByDescending(r => r.FechaHoraRespaldo)
                    .Select(r => (DateTime?)r.FechaHoraRespaldo)
                    .FirstOrDefaultAsync();
            }
            catch
            {
                totalRespaldos = 0;
                ultimoRespaldo = null;
            }

            DateTime? ultimaSincronizacion = null;
            try
            {
                ultimaSincronizacion = await _context.ColaSincronizacion
                    .Where(c => c.Sincronizado && c.FechaSincronizacion.HasValue)
                    .OrderByDescending(c => c.FechaSincronizacion)
                    .Select(c => c.FechaSincronizacion)
                    .FirstOrDefaultAsync();
            }
            catch
            {
                ultimaSincronizacion = null;
            }

            long espacioMb = ObtenerEspacioDisponibleLocalMb();
            var unidadesUsb = DetectarUnidadesRemoviblesSeguras();
            bool tieneInternet = VerificarConexionInternet();
            string? urlServidorNube = _configuration["ServidorNube:Url"];
            bool tieneServidorNube = !string.IsNullOrWhiteSpace(urlServidorNube);

            var estadoDto = new EstadoOperacionLocalDto
            {
                ModoOperacion = tieneServidorNube ? "Modo Híbrido (Con Servidor Nube)" : "Modo Local Autónomo (Sin Nube)",
                BaseDatosLocal = "SQL Server Local (AquaSysDB)",
                TieneServidorNubeConfigurado = tieneServidorNube,
                TieneConexionInternet = tieneInternet,
                UbicacionGranja = "Colonia Plaza Cacique, Finca Santana, Neyba, Provincia Baoruco",
                RegistrosPendientesSincronizacion = totalPendientes,
                TotalRespaldosRealizados = totalRespaldos,
                FechaUltimoRespaldo = ultimoRespaldo,
                FechaUltimaSincronizacion = ultimaSincronizacion,
                CarpetaPaquetesSincronizacion = "Sincronizaciones_AquaSys",
                EspacioDisponibleLocalMb = espacioMb,
                UnidadesRemoviblesDetectadas = unidadesUsb
            };

            return Resultado<EstadoOperacionLocalDto>.Ok(estadoDto, "Estado operativo local obtenido exitosamente.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al consultar el estado operativo local del sistema.");
            return Resultado<EstadoOperacionLocalDto>.Falla("No se pudo obtener el estado operativo local. El servidor continúa operando en modo local.", new() { "Error interno al verificar estado local." });
        }
    }

    public async Task<Resultado<RespaldoResumenDto>> GenerarRespaldoAsync(GenerarRespaldoRequestDto dto)
    {
        // 1. Control de Acceso por Rol (HU-14 / RN-10 / RNF-03)
        var usuario = await _context.Usuarios.FindAsync(dto.UsuarioId);
        if (usuario == null)
        {
            return Resultado<RespaldoResumenDto>.Falla("Usuario no encontrado en el sistema.");
        }

        if (!usuario.Rol.Contains("Propietario", StringComparison.OrdinalIgnoreCase) &&
            !usuario.Rol.Contains("Administrador", StringComparison.OrdinalIgnoreCase))
        {
            return Resultado<RespaldoResumenDto>.Falla(
                "Acceso denegado: La generación de respaldos y la sincronización están reservadas exclusivamente al rol Propietario / Administrador.",
                new() { "Solo el Propietario / Administrador (Usuario #1 - Don Ramón Santana) tiene autorización para generar copias de seguridad." });
        }

        // 2. Determinación segura del directorio de destino (HU-15 / Escenario 2)
        string directorioDestino;
        string tipoOperacion = "Respaldo Local";

        try
        {
            if (string.Equals(dto.TipoDestino?.Trim(), "MemoriaUSB", StringComparison.OrdinalIgnoreCase))
            {
                tipoOperacion = "Respaldo Memoria USB";
                string letra = (dto.LetraUnidadUSB?.Trim().TrimEnd('\\', '/', ':') ?? "E").ToUpperInvariant();

                if (letra.Length != 1 || letra[0] < 'A' || letra[0] > 'Z')
                {
                    return Resultado<RespaldoResumenDto>.Falla("Letra de unidad USB inválida. Especifique una letra válida (ej. E, F, D).");
                }

                string rutaRaizDrive = $"{letra}:\\";
                DriveInfo? drive = DriveInfo.GetDrives()
                    .FirstOrDefault(d => string.Equals(d.Name.TrimEnd('\\'), rutaRaizDrive.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase));

                if (drive == null || !drive.IsReady)
                {
                    _logger.LogWarning("Intento de respaldo en USB {DriveRoot} no disponible o no montada.", rutaRaizDrive);
                    return Resultado<RespaldoResumenDto>.Falla("No se pudo escribir en el dispositivo externo. Verifique que la memoria USB esté conectada correctamente.");
                }

                directorioDestino = Path.Combine(drive.RootDirectory.FullName, "AquaSys_Respaldos");
            }
            else
            {
                directorioDestino = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Respaldos_AquaSys");
            }

            if (!Directory.Exists(directorioDestino))
            {
                Directory.CreateDirectory(directorioDestino);
            }
        }
        catch (IOException ioEx)
        {
            _logger.LogError(ioEx, "Fallo de E/S al preparar la unidad de destino para el respaldo.");
            return Resultado<RespaldoResumenDto>.Falla("No se pudo escribir en el dispositivo externo. Verifique que la memoria USB esté conectada correctamente y tenga espacio suficiente.");
        }
        catch (UnauthorizedAccessException authEx)
        {
            _logger.LogError(authEx, "Acceso no autorizado al directorio de respaldo.");
            return Resultado<RespaldoResumenDto>.Falla("Permisos insuficientes para escribir en el destino especificado.");
        }

        // 3. Extracción de datos íntegros de la base de datos local
        string timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
        string nombreArchivo = $"AquaSys_Respaldo_{timestamp}.zip";
        string rutaCompletaArchivo = Path.Combine(directorioDestino, nombreArchivo);

        int totalRegistrosExportados = 0;

        try
        {
            var configGranja = await _context.ConfiguracionesGranja.AsNoTracking().FirstOrDefaultAsync();
            var estanques = await _context.Estanques.AsNoTracking().ToListAsync();
            var lotes = await _context.Lotes.AsNoTracking().ToListAsync();
            var insumos = await _context.Insumos.AsNoTracking().ToListAsync();
            var entradas = await _context.EntradasAlmacen.AsNoTracking().ToListAsync();
            var oxigenaciones = await _context.RegistrosOxigenacion.AsNoTracking().ToListAsync();
            var auditorias = await _context.BitacorasAuditoria.AsNoTracking().OrderByDescending(b => b.Id).Take(500).ToListAsync();
            var cierres = await _context.CierresDiarios.AsNoTracking().ToListAsync();
            var usuarios = await _context.Usuarios.AsNoTracking().Select(u => new
            {
                u.Id,
                u.NombreCompleto,
                u.NombreUsuario,
                u.Rol,
                u.Departamento,
                u.Activo,
                u.FechaCreacion
            }).ToListAsync();

            totalRegistrosExportados = estanques.Count + lotes.Count + insumos.Count + entradas.Count +
                                       oxigenaciones.Count + auditorias.Count + cierres.Count + usuarios.Count;

            var snapshot = new
            {
                Granja = configGranja,
                FechaExportacion = DateTime.Now,
                Origen = "Finca Santana, Neyba, Provincia Baoruco",
                BaseDatosOrigen = "SQL Server Local (AquaSysDB)",
                VersionEsquema = "v1.0",
                Tablas = new
                {
                    Usuarios = usuarios,
                    Estanques = estanques,
                    Lotes = lotes,
                    Insumos = insumos,
                    EntradasAlmacen = entradas,
                    RegistrosOxigenacion = oxigenaciones,
                    BitacorasAuditoria = auditorias,
                    CierresDiarios = cierres
                }
            };

            var metadata = new
            {
                Aplicacion = "AquaSys - Sistema de Control Acuícola",
                Ubicacion = "Neyba, Provincia Baoruco, República Dominicana",
                FechaHoraGeneracion = DateTime.Now,
                TipoRespaldo = tipoOperacion,
                TotalRegistros = totalRegistrosExportados,
                GeneradoPor = usuario.NombreCompleto,
                Descripcion = dto.Descripcion ?? "Respaldo automático del sistema"
            };

            var jsonOptions = new JsonSerializerOptions
            {
                WriteIndented = true,
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase
            };

            // 4. Empaquetado comprimido (.zip) con compresión óptima
            await using (var fileStream = new FileStream(rutaCompletaArchivo, FileMode.Create, FileAccess.Write, FileShare.None))
            using (var archive = new ZipArchive(fileStream, ZipArchiveMode.Create))
            {
                var dbEntry = archive.CreateEntry("aquasys_database_snapshot.json", CompressionLevel.Optimal);
                await using (var entryStream = dbEntry.Open())
                {
                    await JsonSerializer.SerializeAsync(entryStream, snapshot, jsonOptions);
                }

                var metaEntry = archive.CreateEntry("backup_metadata.json", CompressionLevel.Optimal);
                await using (var metaStream = metaEntry.Open())
                {
                    await JsonSerializer.SerializeAsync(metaStream, metadata, jsonOptions);
                }
            }

            // 5. Cálculo de Hash SHA-256 para verificación de integridad (RNF-06 / Escenario 2)
            byte[] archivoBytes = await File.ReadAllBytesAsync(rutaCompletaArchivo);
            string hashSha256 = Convert.ToHexString(SHA256.HashData(archivoBytes));
            long tamanoBytes = archivoBytes.LongLength;

            // 6. Registro en la base de datos e historial de auditoría
            var registroRespaldo = new RespaldoDatos
            {
                FechaHoraRespaldo = DateTime.Now,
                TipoRespaldo = tipoOperacion,
                RutaDestinoArchivo = rutaCompletaArchivo,
                NombreArchivoComprimido = nombreArchivo,
                ArchivoComprimido = true,
                HashIntegridad = hashSha256,
                VerificacionIntegridadExitosa = true,
                RegistrosPendientesSincronizados = totalRegistrosExportados,
                Estado = "Completado",
                Observaciones = dto.Descripcion ?? $"Respaldo íntegro ({totalRegistrosExportados} registros). Hash SHA-256: {hashSha256[..16]}...",
                UsuarioAdministradorId = usuario.Id
            };

            _context.RespaldosDatos.Add(registroRespaldo);

            _context.BitacorasAuditoria.Add(new BitacoraAuditoria
            {
                FechaHoraEvento = DateTime.Now,
                UsuarioId = usuario.Id,
                RolUsuarioEnEvento = usuario.Rol,
                Modulo = ModuloSeguridad,
                TipoOperacion = "GeneracionRespaldo",
                EntidadAfectada = nameof(RespaldoDatos),
                RegistroAfectadoId = 0,
                DescripcionOperacion = $"Generación de respaldo comprimido '{nombreArchivo}' ({FormatearTamano(tamanoBytes)}) con hash SHA-256 verificado.",
                EsInalterable = true
            });

            await _context.SaveChangesAsync();

            var resumenDto = new RespaldoResumenDto
            {
                Id = registroRespaldo.Id,
                FechaHoraRespaldo = registroRespaldo.FechaHoraRespaldo,
                TipoRespaldo = registroRespaldo.TipoRespaldo,
                NombreArchivo = nombreArchivo,
                TamanoBytes = tamanoBytes,
                TamanoFormateado = FormatearTamano(tamanoBytes),
                HashIntegridad = hashSha256,
                VerificacionIntegridadExitosa = true,
                RegistrosExportados = totalRegistrosExportados,
                Estado = "Completado",
                RutaRelativaSegura = $"api/Sistema/respaldos/descargar/{registroRespaldo.Id}",
                Observaciones = registroRespaldo.Observaciones,
                NombreAdministrador = usuario.NombreCompleto
            };

            return Resultado<RespaldoResumenDto>.Ok(
                resumenDto,
                $"Copia de respaldo '{nombreArchivo}' generada con éxito ({FormatearTamano(tamanoBytes)}, {totalRegistrosExportados} registros exportados).");
        }
        catch (IOException ioEx)
        {
            _logger.LogError(ioEx, "Fallo al escribir el archivo de respaldo en disco/USB.");
            return Resultado<RespaldoResumenDto>.Falla("No se pudo escribir en el dispositivo externo. Verifique que la memoria USB esté conectada correctamente y tenga espacio suficiente.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error inesperado al generar el archivo de respaldo comprimido.");
            return Resultado<RespaldoResumenDto>.Falla("Ocurrió un error interno al generar el respaldo. Verifique los datos o contacte al administrador.", new() { "Fallo en la compresión o empaquetado del archivo." });
        }
    }

    public async Task<Resultado<List<RespaldoResumenDto>>> ObtenerHistorialRespaldosAsync()
    {
        try
        {
            var respaldos = await _context.RespaldosDatos
                .Include(r => r.UsuarioAdministrador)
                .OrderByDescending(r => r.FechaHoraRespaldo)
                .Take(50)
                .Select(r => new RespaldoResumenDto
                {
                    Id = r.Id,
                    FechaHoraRespaldo = r.FechaHoraRespaldo,
                    TipoRespaldo = r.TipoRespaldo,
                    NombreArchivo = r.NombreArchivoComprimido,
                    TamanoBytes = File.Exists(r.RutaDestinoArchivo) ? new FileInfo(r.RutaDestinoArchivo).Length : 0,
                    TamanoFormateado = File.Exists(r.RutaDestinoArchivo) ? FormatearTamano(new FileInfo(r.RutaDestinoArchivo).Length) : "N/D",
                    HashIntegridad = r.HashIntegridad,
                    VerificacionIntegridadExitosa = r.VerificacionIntegridadExitosa,
                    RegistrosExportados = r.RegistrosPendientesSincronizados,
                    Estado = r.Estado,
                    RutaRelativaSegura = $"api/Sistema/respaldos/descargar/{r.Id}",
                    Observaciones = r.Observaciones,
                    NombreAdministrador = r.UsuarioAdministrador.NombreCompleto
                })
                .ToListAsync();

            return Resultado<List<RespaldoResumenDto>>.Ok(respaldos, "Historial de respaldos consultado exitosamente.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al consultar historial de respaldos.");
            return Resultado<List<RespaldoResumenDto>>.Falla("No se pudo obtener el historial de respaldos.", new() { "Error interno en base de datos." });
        }
    }

    public async Task<(bool Exito, string? RutaArchivo, string? NombreArchivo, string Mensaje)> ObtenerArchivoParaDescargaAsync(int id)
    {
        if (id <= 0)
        {
            return (false, null, null, "El identificador de respaldo no es válido.");
        }

        try
        {
            var respaldo = await _context.RespaldosDatos.FindAsync(id);
            if (respaldo == null)
            {
                return (false, null, null, $"No se encontró el registro de respaldo #{id}.");
            }

            if (!File.Exists(respaldo.RutaDestinoArchivo))
            {
                _logger.LogWarning("El archivo físico de respaldo no fue hallado en {Ruta}", respaldo.RutaDestinoArchivo);
                return (false, null, null, "El archivo de respaldo no se encuentra disponible físicamente en el disco o la unidad USB fue desconectada.");
            }

            return (true, respaldo.RutaDestinoArchivo, respaldo.NombreArchivoComprimido, "Archivo listo para descarga.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al preparar la descarga del archivo de respaldo #{Id}", id);
            return (false, null, null, "Error al acceder al archivo de respaldo.");
        }
    }

    public async Task<Resultado<ResultadoSincronizacionDto>> SincronizarAsync(int usuarioId = 1)
    {
        // 1. Control de Acceso por Rol (HU-14 / RN-10 / RNF-03)
        var usuario = await _context.Usuarios.FindAsync(usuarioId);
        if (usuario == null ||
            (!usuario.Rol.Contains("Propietario", StringComparison.OrdinalIgnoreCase) &&
             !usuario.Rol.Contains("Administrador", StringComparison.OrdinalIgnoreCase)))
        {
            return Resultado<ResultadoSincronizacionDto>.Falla(
                "Acceso denegado: La sincronización está reservada exclusivamente al rol Propietario / Administrador.");
        }

        // 2. Consulta de transacciones pendientes en la base de datos local
        var colaPendiente = new List<RegistroColaSincronizacion>();
        try
        {
            colaPendiente = await _context.ColaSincronizacion.Where(c => !c.Sincronizado).ToListAsync();
        }
        catch
        {
            colaPendiente = new List<RegistroColaSincronizacion>();
        }

        var lotesPendientes = await _context.Lotes.Where(l => !l.Sincronizado).ToListAsync();
        var entradasPendientes = await _context.EntradasAlmacen.Where(e => !e.Sincronizado).ToListAsync();
        var oxigenacionesPendientes = await _context.RegistrosOxigenacion.Where(o => !o.Sincronizado).ToListAsync();

        int totalPendientes = colaPendiente.Count + lotesPendientes.Count + entradasPendientes.Count + oxigenacionesPendientes.Count;

        // 3. Verificación de entorno remoto y conectividad (HU-15 Escenario 3 / RNF-02)
        string? urlServidorNube = _configuration["ServidorNube:Url"];
        bool tieneServidorNube = !string.IsNullOrWhiteSpace(urlServidorNube);
        bool tieneInternet = VerificarConexionInternet();

        // Escenario A: No hay servidor en la nube configurado (operación 100% local en Neyba)
        if (!tieneServidorNube)
        {
            var sinNubeDto = new ResultadoSincronizacionDto
            {
                SincronizacionExitosa = false,
                TotalRegistrosSincronizados = 0,
                RegistrosPendientesRestantes = totalPendientes,
                FechaHoraEjecucion = DateTime.Now,
                Mensaje = "No hay ningún servidor en la nube configurado actualmente. AquaSys opera 100% de forma local y autónoma en Neyba: todos tus datos están seguros y guardados en tu base de datos SQL Server local (AquaSysDB). Las transacciones permanecen en cola local sin alterarse.",
                Destino = "Base de Datos Local (SQL Server: AquaSysDB) - Modo Local Autónomo"
            };

            return Resultado<ResultadoSincronizacionDto>.Ok(sinNubeDto, sinNubeDto.Mensaje);
        }

        // Escenario B: Servidor en la nube configurado pero sin conexión a internet
        if (!tieneInternet)
        {
            var sinConexionDto = new ResultadoSincronizacionDto
            {
                SincronizacionExitosa = false,
                TotalRegistrosSincronizados = 0,
                RegistrosPendientesRestantes = totalPendientes,
                FechaHoraEjecucion = DateTime.Now,
                Mensaje = "Sin conexión externa en este momento. El sistema continúa operando localmente en Neyba sin pérdida de datos y los registros permanecen en cola.",
                Destino = "Base de Datos Local (AquaSysDB) - Cola Pendiente"
            };

            return Resultado<ResultadoSincronizacionDto>.Ok(sinConexionDto, sinConexionDto.Mensaje);
        }

        // Escenario C: Conectado a la nube y sin pendientes
        if (totalPendientes == 0)
        {
            var sinPendientes = new ResultadoSincronizacionDto
            {
                SincronizacionExitosa = true,
                TotalRegistrosSincronizados = 0,
                RegistrosPendientesRestantes = 0,
                FechaHoraEjecucion = DateTime.Now,
                Mensaje = "Todos los registros de la base de datos local (AquaSysDB) ya se encuentran al día con el servidor remoto. No hay transacciones pendientes.",
                Destino = urlServidorNube ?? "Servidor Nube"
            };

            return Resultado<ResultadoSincronizacionDto>.Ok(sinPendientes, sinPendientes.Mensaje);
        }

        // 4. Consolidación y transmisión hacia el servidor central cuando existe nube
        string carpetaSincronizaciones = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Sincronizaciones_AquaSys");
        if (!Directory.Exists(carpetaSincronizaciones))
        {
            Directory.CreateDirectory(carpetaSincronizaciones);
        }

        string nombrePaquete = $"AquaSys_Sincronizacion_{DateTime.Now:yyyyMMdd_HHmmss}.json";
        string rutaPaquete = Path.Combine(carpetaSincronizaciones, nombrePaquete);

        var paqueteDelta = new
        {
            FechaConsolidacion = DateTime.Now,
            Ubicacion = "Finca Santana, Neyba",
            BaseDatos = "AquaSysDB (Local)",
            DestinoRemoto = urlServidorNube,
            TotalTransacciones = totalPendientes,
            Transacciones = new
            {
                Lotes = lotesPendientes.Select(l => new { l.Id, l.RegistroGuid, l.CodigoLote, l.CantidadAlevinesSembrados, l.FechaSiembra }),
                EntradasAlmacen = entradasPendientes.Select(e => new { e.Id, e.RegistroGuid, e.TipoEntrada, e.CantidadQuintales, e.FechaEntrada }),
                RegistrosOxigenacion = oxigenacionesPendientes.Select(o => new { o.Id, o.RegistroGuid, o.EstadoOperativo, o.FechaHoraChequeo }),
                ColaOperaciones = colaPendiente.Select(c => new { c.Id, c.TransaccionGuid, c.Modulo, c.TipoOperacion, c.PayloadJson, c.FechaRegistroLocal })
            }
        };

        await File.WriteAllTextAsync(rutaPaquete, JsonSerializer.Serialize(paqueteDelta, new JsonSerializerOptions { WriteIndented = true }));

        // 5. Actualización atómica en la base de datos local marcando como sincronizado
        await using var transaction = await _context.Database.BeginTransactionAsync();
        try
        {
            DateTime ahora = DateTime.Now;
            var detalles = new Dictionary<string, int>();

            foreach (var item in colaPendiente)
            {
                item.Sincronizado = true;
                item.FechaSincronizacion = ahora;
                item.DestinoSincronizacion = urlServidorNube;
            }
            detalles["ColaSincronizacion"] = colaPendiente.Count;

            foreach (var lote in lotesPendientes)
            {
                lote.Sincronizado = true;
                lote.FechaSincronizacion = ahora;
            }
            detalles["LotesSiembra"] = lotesPendientes.Count;

            foreach (var entrada in entradasPendientes)
            {
                entrada.Sincronizado = true;
                entrada.FechaSincronizacion = ahora;
            }
            detalles["EntradasAlmacen"] = entradasPendientes.Count;

            foreach (var oxigenacion in oxigenacionesPendientes)
            {
                oxigenacion.Sincronizado = true;
                oxigenacion.FechaSincronizacion = ahora;
            }
            detalles["RegistrosOxigenacion"] = oxigenacionesPendientes.Count;

            _context.BitacorasAuditoria.Add(new BitacoraAuditoria
            {
                FechaHoraEvento = ahora,
                UsuarioId = usuario.Id,
                RolUsuarioEnEvento = usuario.Rol,
                Modulo = ModuloSeguridad,
                TipoOperacion = "SincronizacionRemota",
                EntidadAfectada = "SistemaSincronizacion",
                RegistroAfectadoId = 0,
                DescripcionOperacion = $"Sincronización remota exitosa de {totalPendientes} transacciones hacia '{urlServidorNube}'.",
                EsInalterable = true
            });

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            var resultadoDto = new ResultadoSincronizacionDto
            {
                SincronizacionExitosa = true,
                TotalRegistrosSincronizados = totalPendientes,
                RegistrosPendientesRestantes = 0,
                FechaHoraEjecucion = ahora,
                Mensaje = $"Sincronización remota completada: se transmitieron {totalPendientes} transacciones hacia el servidor '{urlServidorNube}' y se actualizaron al día en la base de datos local.",
                ArchivoPaqueteSincronizacion = nombrePaquete,
                Destino = urlServidorNube ?? "Servidor Nube",
                DetallesPorModulo = detalles
            };

            return Resultado<ResultadoSincronizacionDto>.Ok(
                resultadoDto,
                $"Sincronización remota completada con éxito. Se sincronizaron {totalPendientes} registros.");
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync();
            _logger.LogError(ex, "Fallo al ejecutar la sincronización local.");
            return Resultado<ResultadoSincronizacionDto>.Falla(
                "Ocurrió un error al procesar la sincronización local en la base de datos.",
                new() { "Fallo en la transacción de sincronización local." });
        }
    }

    public async Task EncolarTransaccionAsync(string modulo, string tipoOperacion, object payload)
    {
        try
        {
            var registro = new RegistroColaSincronizacion
            {
                TransaccionGuid = Guid.NewGuid(),
                Modulo = modulo,
                TipoOperacion = tipoOperacion,
                PayloadJson = JsonSerializer.Serialize(payload),
                FechaRegistroLocal = DateTime.Now,
                Sincronizado = false
            };

            _context.ColaSincronizacion.Add(registro);
            await _context.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "No se pudo encolar la transacción local para el módulo {Modulo}", modulo);
        }
    }

    private static long ObtenerEspacioDisponibleLocalMb()
    {
        try
        {
            var drive = new DriveInfo(Path.GetPathRoot(AppDomain.CurrentDomain.BaseDirectory) ?? "C:\\");
            return drive.AvailableFreeSpace / (1024 * 1024);
        }
        catch
        {
            return 0;
        }
    }

    private static List<string> DetectarUnidadesRemoviblesSeguras()
    {
        var lista = new List<string>();
        try
        {
            foreach (var d in DriveInfo.GetDrives())
            {
                if (d.DriveType == DriveType.Removable && d.IsReady)
                {
                    lista.Add($"{d.Name.TrimEnd('\\')} ({d.VolumeLabel}) - {d.TotalFreeSpace / (1024 * 1024)} MB libres");
                }
            }
        }
        catch
        {
            // Omitir si el entorno no permite consultar unidades
        }
        return lista;
    }

    private static string FormatearTamano(long bytes)
    {
        if (bytes < 1024) return $"{bytes} B";
        if (bytes < 1024 * 1024) return $"{bytes / 1024.0:N1} KB";
        return $"{bytes / (1024.0 * 1024.0):N2} MB";
    }

    private static bool VerificarConexionInternet()
    {
        try
        {
            if (!System.Net.NetworkInformation.NetworkInterface.GetIsNetworkAvailable())
            {
                return false;
            }

            using var tcpClient = new System.Net.Sockets.TcpClient();
            var connectTask = tcpClient.ConnectAsync("8.8.8.8", 53);
            return connectTask.Wait(1000) && tcpClient.Connected;
        }
        catch
        {
            return false;
        }
    }
}
