using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace AquaSys.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ConfiguracionesGranja",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    NombreComercial = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    ActividadProductiva = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: false),
                    ContactoResponsable = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    TelefonoContacto = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    DireccionFisica = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: false),
                    Latitud = table.Column<decimal>(type: "decimal(10,7)", precision: 10, scale: 7, nullable: false),
                    Longitud = table.Column<decimal>(type: "decimal(10,7)", precision: 10, scale: 7, nullable: false),
                    TotalEstanquesInstalados = table.Column<int>(type: "int", nullable: false),
                    EquivalenteLibrasVasito = table.Column<decimal>(type: "decimal(12,2)", nullable: false),
                    LibrasPorQuintal = table.Column<decimal>(type: "decimal(12,2)", nullable: false),
                    CostoMinimoAlevin = table.Column<decimal>(type: "decimal(12,2)", nullable: false),
                    CostoMaximoAlevin = table.Column<decimal>(type: "decimal(12,2)", nullable: false),
                    PrecioMinimoLibraViva = table.Column<decimal>(type: "decimal(12,2)", nullable: false),
                    PrecioMaximoLibraViva = table.Column<decimal>(type: "decimal(12,2)", nullable: false),
                    PrecioFijoLibraProcesada = table.Column<decimal>(type: "decimal(12,2)", nullable: false),
                    PesoComercialMinimoLb = table.Column<decimal>(type: "decimal(12,2)", nullable: false),
                    PesoComercialMaximoLb = table.Column<decimal>(type: "decimal(12,2)", nullable: false),
                    DuracionCicloMinimoMeses = table.Column<int>(type: "int", nullable: false),
                    DuracionCicloMaximoMeses = table.Column<int>(type: "int", nullable: false),
                    RegistroGuid = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FechaUltimaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Sincronizado = table.Column<bool>(type: "bit", nullable: false),
                    FechaSincronizacion = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ConfiguracionesGranja", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Estanques",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Codigo = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Nombre = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    TipoMaterial = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    TieneMallaAntipajaros = table.Column<bool>(type: "bit", nullable: false),
                    CapacidadMaximaFisica = table.Column<int>(type: "int", nullable: false),
                    DensidadRecomendada = table.Column<int>(type: "int", nullable: false),
                    Estado = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    MotivoMantenimiento = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    FechaUltimoMantenimiento = table.Column<DateTime>(type: "datetime2", nullable: true),
                    AlertaOxigenacionActiva = table.Column<bool>(type: "bit", nullable: false),
                    RegistroGuid = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FechaUltimaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Sincronizado = table.Column<bool>(type: "bit", nullable: false),
                    FechaSincronizacion = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Estanques", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Insumos",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Codigo = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    NombreProducto = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    Categoria = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    EtapaAlimento = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                    StockActualLibras = table.Column<decimal>(type: "decimal(12,2)", nullable: false),
                    StockActualQuintales = table.Column<decimal>(type: "decimal(12,2)", nullable: false),
                    UmbralMinimoQuintales = table.Column<decimal>(type: "decimal(12,2)", nullable: false),
                    UmbralMinimoLibras = table.Column<decimal>(type: "decimal(12,2)", nullable: false),
                    AlertaStockCriticoActiva = table.Column<bool>(type: "bit", nullable: false),
                    CostoReferenciaQuintal = table.Column<decimal>(type: "decimal(12,2)", nullable: false),
                    CostoPromedioPorLibra = table.Column<decimal>(type: "decimal(12,2)", nullable: false),
                    Activo = table.Column<bool>(type: "bit", nullable: false),
                    RegistroGuid = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FechaUltimaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Sincronizado = table.Column<bool>(type: "bit", nullable: false),
                    FechaSincronizacion = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Insumos", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "PautasDosificacion",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CodigoPauta = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    NombreEtapa = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    TipoAlimentoRequerido = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    DiaInicioCiclo = table.Column<int>(type: "int", nullable: false),
                    DiaFinCiclo = table.Column<int>(type: "int", nullable: false),
                    FrecuenciaHoras = table.Column<int>(type: "int", nullable: false),
                    RacionMinimaLibras = table.Column<decimal>(type: "decimal(12,2)", nullable: false),
                    RacionMaximaLibras = table.Column<decimal>(type: "decimal(12,2)", nullable: false),
                    ConsumoMensualAproximadoLibras = table.Column<decimal>(type: "decimal(12,2)", nullable: true),
                    AplicaMedidaVasito = table.Column<bool>(type: "bit", nullable: false),
                    IndicacionOperativa = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    Activa = table.Column<bool>(type: "bit", nullable: false),
                    RegistroGuid = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FechaUltimaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Sincronizado = table.Column<bool>(type: "bit", nullable: false),
                    FechaSincronizacion = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PautasDosificacion", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Usuarios",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    NombreCompleto = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    NombreUsuario = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    PasswordHash = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    AlgoritmoHash = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Rol = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Departamento = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    IntentosFallidosConsecutivos = table.Column<int>(type: "int", nullable: false),
                    MaximoIntentosPermitidos = table.Column<int>(type: "int", nullable: false),
                    CuentaBloqueada = table.Column<bool>(type: "bit", nullable: false),
                    FechaHoraBloqueo = table.Column<DateTime>(type: "datetime2", nullable: true),
                    NotificacionBloqueoEnviadaPropietario = table.Column<bool>(type: "bit", nullable: false),
                    DesbloqueadoPorPropietarioId = table.Column<int>(type: "int", nullable: true),
                    FechaUltimoAccesoExitoso = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Activo = table.Column<bool>(type: "bit", nullable: false),
                    RegistroGuid = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FechaUltimaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Sincronizado = table.Column<bool>(type: "bit", nullable: false),
                    FechaSincronizacion = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Usuarios", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "BitacorasAuditoria",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    FechaHoraEvento = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UsuarioId = table.Column<int>(type: "int", nullable: false),
                    RolUsuarioEnEvento = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Modulo = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    TipoOperacion = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    EntidadAfectada = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    RegistroAfectadoId = table.Column<int>(type: "int", nullable: true),
                    DescripcionOperacion = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    ValoresAnterioresJson = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ValoresNuevosJson = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    EsInalterable = table.Column<bool>(type: "bit", nullable: false),
                    RegistroGuid = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FechaUltimaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Sincronizado = table.Column<bool>(type: "bit", nullable: false),
                    FechaSincronizacion = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BitacorasAuditoria", x => x.Id);
                    table.ForeignKey(
                        name: "FK_BitacorasAuditoria_Usuarios_UsuarioId",
                        column: x => x.UsuarioId,
                        principalTable: "Usuarios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CierresDiarios",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CodigoCierre = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    FechaJornada = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FechaHoraCierre = table.Column<DateTime>(type: "datetime2", nullable: false),
                    TotalTransacciones = table.Column<int>(type: "int", nullable: false),
                    TotalLibrasModalidadViva = table.Column<decimal>(type: "decimal(12,2)", nullable: false),
                    TotalIngresosModalidadViva = table.Column<decimal>(type: "decimal(12,2)", nullable: false),
                    TotalLibrasModalidadProcesada = table.Column<decimal>(type: "decimal(12,2)", nullable: false),
                    TotalIngresosModalidadProcesada = table.Column<decimal>(type: "decimal(12,2)", nullable: false),
                    GranTotalLibrasVendidas = table.Column<decimal>(type: "decimal(12,2)", nullable: false),
                    GranTotalIngresosRD = table.Column<decimal>(type: "decimal(12,2)", nullable: false),
                    ObservacionesCuadre = table.Column<string>(type: "nvarchar(400)", maxLength: 400, nullable: true),
                    UsuarioResponsableId = table.Column<int>(type: "int", nullable: false),
                    RegistroGuid = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FechaUltimaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Sincronizado = table.Column<bool>(type: "bit", nullable: false),
                    FechaSincronizacion = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CierresDiarios", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CierresDiarios_Usuarios_UsuarioResponsableId",
                        column: x => x.UsuarioResponsableId,
                        principalTable: "Usuarios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "EntradasAlmacen",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    InsumoId = table.Column<int>(type: "int", nullable: false),
                    FechaEntrada = table.Column<DateTime>(type: "datetime2", nullable: false),
                    TipoEntrada = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    EtapaAlimento = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                    CantidadQuintales = table.Column<decimal>(type: "decimal(12,2)", nullable: false),
                    CantidadLibrasSumadas = table.Column<decimal>(type: "decimal(12,2)", nullable: false),
                    CostoUnitario = table.Column<decimal>(type: "decimal(12,2)", nullable: false),
                    CostoTotalGasto = table.Column<decimal>(type: "decimal(12,2)", nullable: false),
                    Proveedor = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    NumeroFacturaReferencia = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    UsuarioPropietarioId = table.Column<int>(type: "int", nullable: false),
                    RegistroGuid = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FechaUltimaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Sincronizado = table.Column<bool>(type: "bit", nullable: false),
                    FechaSincronizacion = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EntradasAlmacen", x => x.Id);
                    table.ForeignKey(
                        name: "FK_EntradasAlmacen_Insumos_InsumoId",
                        column: x => x.InsumoId,
                        principalTable: "Insumos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_EntradasAlmacen_Usuarios_UsuarioPropietarioId",
                        column: x => x.UsuarioPropietarioId,
                        principalTable: "Usuarios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Lotes",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CodigoLote = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    EstanqueId = table.Column<int>(type: "int", nullable: false),
                    Especie = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    FechaSiembra = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FechaEstimadaCosecha = table.Column<DateTime>(type: "datetime2", nullable: true),
                    FechaCierreCiclo = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CantidadAlevinesSembrados = table.Column<int>(type: "int", nullable: false),
                    PoblacionActualEstimada = table.Column<int>(type: "int", nullable: false),
                    ConfirmacionAlertaDensidad = table.Column<bool>(type: "bit", nullable: false),
                    CostoUnitarioAlevin = table.Column<decimal>(type: "decimal(12,2)", nullable: false),
                    CostoTotalInicialAlevines = table.Column<decimal>(type: "decimal(12,2)", nullable: false),
                    VerificacionLlenadoAgua = table.Column<bool>(type: "bit", nullable: false),
                    VerificacionOxigenacionPrevia = table.Column<bool>(type: "bit", nullable: false),
                    EstadoLote = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    ConsumoAcumuladoAlimentoLibras = table.Column<decimal>(type: "decimal(12,2)", nullable: false),
                    CostoAcumuladoAlimento = table.Column<decimal>(type: "decimal(12,2)", nullable: false),
                    CostoAcumuladoSanitario = table.Column<decimal>(type: "decimal(12,2)", nullable: false),
                    BiomasaComercialDisponibleLibras = table.Column<decimal>(type: "decimal(12,2)", nullable: false),
                    UsuarioSiembraId = table.Column<int>(type: "int", nullable: false),
                    RegistroGuid = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FechaUltimaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Sincronizado = table.Column<bool>(type: "bit", nullable: false),
                    FechaSincronizacion = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Lotes", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Lotes_Estanques_EstanqueId",
                        column: x => x.EstanqueId,
                        principalTable: "Estanques",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Lotes_Usuarios_UsuarioSiembraId",
                        column: x => x.UsuarioSiembraId,
                        principalTable: "Usuarios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "RespaldosDatos",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    FechaHoraRespaldo = table.Column<DateTime>(type: "datetime2", nullable: false),
                    TipoRespaldo = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    RutaDestinoArchivo = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    NombreArchivoComprimido = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    ArchivoComprimido = table.Column<bool>(type: "bit", nullable: false),
                    HashIntegridad = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    VerificacionIntegridadExitosa = table.Column<bool>(type: "bit", nullable: false),
                    RegistrosPendientesSincronizados = table.Column<int>(type: "int", nullable: false),
                    Estado = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Observaciones = table.Column<string>(type: "nvarchar(400)", maxLength: 400, nullable: true),
                    UsuarioAdministradorId = table.Column<int>(type: "int", nullable: false),
                    RegistroGuid = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FechaUltimaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Sincronizado = table.Column<bool>(type: "bit", nullable: false),
                    FechaSincronizacion = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RespaldosDatos", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RespaldosDatos_Usuarios_UsuarioAdministradorId",
                        column: x => x.UsuarioAdministradorId,
                        principalTable: "Usuarios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "AplicacionesSanitarias",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    EstanqueId = table.Column<int>(type: "int", nullable: false),
                    LoteId = table.Column<int>(type: "int", nullable: false),
                    InsumoSanitarioId = table.Column<int>(type: "int", nullable: false),
                    FechaHoraAplicacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    TipoAnomaliaDetectada = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    SintomaObservado = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    DosisAplicada = table.Column<decimal>(type: "decimal(12,2)", nullable: false),
                    UnidadMedida = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    MetodoAplicacion = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    CostoTratamientoImputado = table.Column<decimal>(type: "decimal(12,2)", nullable: false),
                    Observaciones = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    UsuarioOperarioId = table.Column<int>(type: "int", nullable: false),
                    RegistroGuid = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FechaUltimaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Sincronizado = table.Column<bool>(type: "bit", nullable: false),
                    FechaSincronizacion = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AplicacionesSanitarias", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AplicacionesSanitarias_Estanques_EstanqueId",
                        column: x => x.EstanqueId,
                        principalTable: "Estanques",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AplicacionesSanitarias_Insumos_InsumoSanitarioId",
                        column: x => x.InsumoSanitarioId,
                        principalTable: "Insumos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AplicacionesSanitarias_Lotes_LoteId",
                        column: x => x.LoteId,
                        principalTable: "Lotes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AplicacionesSanitarias_Usuarios_UsuarioOperarioId",
                        column: x => x.UsuarioOperarioId,
                        principalTable: "Usuarios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Cosechas",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    EstanqueId = table.Column<int>(type: "int", nullable: false),
                    LoteId = table.Column<int>(type: "int", nullable: false),
                    FechaCosecha = table.Column<DateTime>(type: "datetime2", nullable: false),
                    TipoCosecha = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    PoblacionInicialReferencia = table.Column<int>(type: "int", nullable: false),
                    EjemplaresComercialesAptos = table.Column<int>(type: "int", nullable: false),
                    LibrasBiomasaComercialApta = table.Column<decimal>(type: "decimal(12,2)", nullable: false),
                    EjemplaresRechazo = table.Column<int>(type: "int", nullable: false),
                    LibrasBiomasaRechazo = table.Column<decimal>(type: "decimal(12,2)", nullable: false),
                    TotalEjemplaresCosechados = table.Column<int>(type: "int", nullable: false),
                    TotalLibrasCosechadas = table.Column<decimal>(type: "decimal(12,2)", nullable: false),
                    PorcentajeBiomasaComercial = table.Column<decimal>(type: "decimal(12,2)", nullable: false),
                    TasaRechazoPorcentaje = table.Column<decimal>(type: "decimal(12,2)", nullable: false),
                    MermaEjemplares = table.Column<int>(type: "int", nullable: false),
                    PorcentajeMerma = table.Column<decimal>(type: "decimal(12,2)", nullable: false),
                    LibrasHabilitadasParaVenta = table.Column<decimal>(type: "decimal(12,2)", nullable: false),
                    LibrasDisponiblesActuales = table.Column<decimal>(type: "decimal(12,2)", nullable: false),
                    ConfirmaCierreCiclo = table.Column<bool>(type: "bit", nullable: false),
                    NuevoEstadoEstanque = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    Observaciones = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    UsuarioResponsableId = table.Column<int>(type: "int", nullable: false),
                    RegistroGuid = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FechaUltimaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Sincronizado = table.Column<bool>(type: "bit", nullable: false),
                    FechaSincronizacion = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Cosechas", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Cosechas_Estanques_EstanqueId",
                        column: x => x.EstanqueId,
                        principalTable: "Estanques",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Cosechas_Lotes_LoteId",
                        column: x => x.LoteId,
                        principalTable: "Lotes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Cosechas_Usuarios_UsuarioResponsableId",
                        column: x => x.UsuarioResponsableId,
                        principalTable: "Usuarios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "MuestreosBiometricos",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    EstanqueId = table.Column<int>(type: "int", nullable: false),
                    LoteId = table.Column<int>(type: "int", nullable: false),
                    FechaMuestreo = table.Column<DateTime>(type: "datetime2", nullable: false),
                    DiasEdadLote = table.Column<int>(type: "int", nullable: false),
                    NumeroPecesMuestra = table.Column<int>(type: "int", nullable: false),
                    PesoConjuntoMuestraLibras = table.Column<decimal>(type: "decimal(12,2)", nullable: false),
                    PesoPromedioUnitarioLibras = table.Column<decimal>(type: "decimal(12,2)", nullable: false),
                    DentroRangoComercialOptimo = table.Column<bool>(type: "bit", nullable: false),
                    AlertaPesoInsuficiente = table.Column<bool>(type: "bit", nullable: false),
                    GananciaPesoRespectoAnteriorLb = table.Column<decimal>(type: "decimal(12,2)", nullable: true),
                    PecesDevueltosVivosAlAgua = table.Column<bool>(type: "bit", nullable: false),
                    Observaciones = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    UsuarioOperarioId = table.Column<int>(type: "int", nullable: false),
                    RegistroGuid = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FechaUltimaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Sincronizado = table.Column<bool>(type: "bit", nullable: false),
                    FechaSincronizacion = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MuestreosBiometricos", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MuestreosBiometricos_Estanques_EstanqueId",
                        column: x => x.EstanqueId,
                        principalTable: "Estanques",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MuestreosBiometricos_Lotes_LoteId",
                        column: x => x.LoteId,
                        principalTable: "Lotes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MuestreosBiometricos_Usuarios_UsuarioOperarioId",
                        column: x => x.UsuarioOperarioId,
                        principalTable: "Usuarios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "RegistrosAlimentacion",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    LoteId = table.Column<int>(type: "int", nullable: false),
                    EstanqueId = table.Column<int>(type: "int", nullable: false),
                    InsumoAlimentoId = table.Column<int>(type: "int", nullable: false),
                    PautaDosificacionId = table.Column<int>(type: "int", nullable: true),
                    FechaAlimentacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    HorarioToma = table.Column<TimeSpan>(type: "time", nullable: false),
                    DiasEdadLote = table.Column<int>(type: "int", nullable: false),
                    EtapaAlimentacion = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    UsaMedidaVasito = table.Column<bool>(type: "bit", nullable: false),
                    NumeroMedidasVasito = table.Column<decimal>(type: "decimal(12,2)", nullable: true),
                    EquivalenteVasitoLibrasAplicado = table.Column<decimal>(type: "decimal(12,2)", nullable: true),
                    RacionSugeridaLibras = table.Column<decimal>(type: "decimal(12,2)", nullable: true),
                    CantidadLibrasServidas = table.Column<decimal>(type: "decimal(12,2)", nullable: false),
                    CostoRacionImputado = table.Column<decimal>(type: "decimal(12,2)", nullable: false),
                    Observaciones = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    UsuarioOperarioId = table.Column<int>(type: "int", nullable: false),
                    RegistroGuid = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FechaUltimaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Sincronizado = table.Column<bool>(type: "bit", nullable: false),
                    FechaSincronizacion = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RegistrosAlimentacion", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RegistrosAlimentacion_Estanques_EstanqueId",
                        column: x => x.EstanqueId,
                        principalTable: "Estanques",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RegistrosAlimentacion_Insumos_InsumoAlimentoId",
                        column: x => x.InsumoAlimentoId,
                        principalTable: "Insumos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RegistrosAlimentacion_Lotes_LoteId",
                        column: x => x.LoteId,
                        principalTable: "Lotes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RegistrosAlimentacion_PautasDosificacion_PautaDosificacionId",
                        column: x => x.PautaDosificacionId,
                        principalTable: "PautasDosificacion",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RegistrosAlimentacion_Usuarios_UsuarioOperarioId",
                        column: x => x.UsuarioOperarioId,
                        principalTable: "Usuarios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "RegistrosOxigenacion",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    EstanqueId = table.Column<int>(type: "int", nullable: false),
                    LoteId = table.Column<int>(type: "int", nullable: true),
                    FechaHoraChequeo = table.Column<DateTime>(type: "datetime2", nullable: false),
                    EstadoOperativo = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    EquipoSupervisado = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    FlujoAireContinuo = table.Column<bool>(type: "bit", nullable: false),
                    DestacarAlertaRojaEnPanel = table.Column<bool>(type: "bit", nullable: false),
                    ObservacionIncidencia = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    UsuarioResponsableId = table.Column<int>(type: "int", nullable: false),
                    RegistroGuid = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FechaUltimaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Sincronizado = table.Column<bool>(type: "bit", nullable: false),
                    FechaSincronizacion = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RegistrosOxigenacion", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RegistrosOxigenacion_Estanques_EstanqueId",
                        column: x => x.EstanqueId,
                        principalTable: "Estanques",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RegistrosOxigenacion_Lotes_LoteId",
                        column: x => x.LoteId,
                        principalTable: "Lotes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RegistrosOxigenacion_Usuarios_UsuarioResponsableId",
                        column: x => x.UsuarioResponsableId,
                        principalTable: "Usuarios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ReportesRentabilidad",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    LoteId = table.Column<int>(type: "int", nullable: false),
                    EstanqueId = table.Column<int>(type: "int", nullable: false),
                    FechaGeneracion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CostoTotalAlevines = table.Column<decimal>(type: "decimal(12,2)", nullable: false),
                    CostoTotalAlimentoConsumido = table.Column<decimal>(type: "decimal(12,2)", nullable: false),
                    CostoTotalInsumosSanitarios = table.Column<decimal>(type: "decimal(12,2)", nullable: false),
                    CostoTotalOperativoCiclo = table.Column<decimal>(type: "decimal(12,2)", nullable: false),
                    IngresosTotalesPorVentas = table.Column<decimal>(type: "decimal(12,2)", nullable: false),
                    UtilidadNetaRD = table.Column<decimal>(type: "decimal(12,2)", nullable: false),
                    MargenRentabilidadPorcentaje = table.Column<decimal>(type: "decimal(12,2)", nullable: false),
                    TotalLibrasAlimentoConsumido = table.Column<decimal>(type: "decimal(12,2)", nullable: false),
                    TotalQuintalesAlimentoConsumido = table.Column<decimal>(type: "decimal(12,2)", nullable: false),
                    TotalLibrasBiomasaCosechada = table.Column<decimal>(type: "decimal(12,2)", nullable: false),
                    FactorConversionAlimenticiaFCA = table.Column<decimal>(type: "decimal(12,2)", nullable: false),
                    UsuarioPropietarioId = table.Column<int>(type: "int", nullable: false),
                    RegistroGuid = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FechaUltimaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Sincronizado = table.Column<bool>(type: "bit", nullable: false),
                    FechaSincronizacion = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ReportesRentabilidad", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ReportesRentabilidad_Estanques_EstanqueId",
                        column: x => x.EstanqueId,
                        principalTable: "Estanques",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ReportesRentabilidad_Lotes_LoteId",
                        column: x => x.LoteId,
                        principalTable: "Lotes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ReportesRentabilidad_Usuarios_UsuarioPropietarioId",
                        column: x => x.UsuarioPropietarioId,
                        principalTable: "Usuarios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Ventas",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    FolioUnicoComprobante = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    FechaHoraVenta = table.Column<DateTime>(type: "datetime2", nullable: false),
                    EstanqueOrigenId = table.Column<int>(type: "int", nullable: false),
                    LoteOrigenId = table.Column<int>(type: "int", nullable: false),
                    CosechaOrigenId = table.Column<int>(type: "int", nullable: true),
                    NombreCliente = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    TipoVenta = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    ModalidadComercial = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    LibrasPesadas = table.Column<decimal>(type: "decimal(12,2)", nullable: false),
                    PrecioPorLibra = table.Column<decimal>(type: "decimal(12,2)", nullable: false),
                    TotalPagado = table.Column<decimal>(type: "decimal(12,2)", nullable: false),
                    PrecioFueraDeBandaAutorizado = table.Column<bool>(type: "bit", nullable: false),
                    UsuarioAutorizadorPrecioId = table.Column<int>(type: "int", nullable: true),
                    ComprobanteEmitido = table.Column<bool>(type: "bit", nullable: false),
                    CantidadReimpresiones = table.Column<int>(type: "int", nullable: false),
                    FechaUltimaReimpresion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    LeyendaImpresionActual = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    UsuarioDespachoId = table.Column<int>(type: "int", nullable: false),
                    CierreDiarioId = table.Column<int>(type: "int", nullable: true),
                    RegistroGuid = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FechaUltimaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Sincronizado = table.Column<bool>(type: "bit", nullable: false),
                    FechaSincronizacion = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Ventas", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Ventas_CierresDiarios_CierreDiarioId",
                        column: x => x.CierreDiarioId,
                        principalTable: "CierresDiarios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Ventas_Cosechas_CosechaOrigenId",
                        column: x => x.CosechaOrigenId,
                        principalTable: "Cosechas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Ventas_Estanques_EstanqueOrigenId",
                        column: x => x.EstanqueOrigenId,
                        principalTable: "Estanques",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Ventas_Lotes_LoteOrigenId",
                        column: x => x.LoteOrigenId,
                        principalTable: "Lotes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Ventas_Usuarios_UsuarioAutorizadorPrecioId",
                        column: x => x.UsuarioAutorizadorPrecioId,
                        principalTable: "Usuarios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Ventas_Usuarios_UsuarioDespachoId",
                        column: x => x.UsuarioDespachoId,
                        principalTable: "Usuarios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "ConfiguracionesGranja",
                columns: new[] { "Id", "ActividadProductiva", "ContactoResponsable", "CostoMaximoAlevin", "CostoMinimoAlevin", "DireccionFisica", "DuracionCicloMaximoMeses", "DuracionCicloMinimoMeses", "EquivalenteLibrasVasito", "FechaCreacion", "FechaSincronizacion", "FechaUltimaModificacion", "Latitud", "LibrasPorQuintal", "Longitud", "NombreComercial", "PesoComercialMaximoLb", "PesoComercialMinimoLb", "PrecioFijoLibraProcesada", "PrecioMaximoLibraViva", "PrecioMinimoLibraViva", "RegistroGuid", "Sincronizado", "TelefonoContacto", "TotalEstanquesInstalados" },
                values: new object[] { 1, "Producción acuícola intensiva y venta directa al por mayor y al detalle, en pie (viva) o procesada", "Encargado de Producción y Crianza / Administración", 8.00m, 5.00m, "Colonia Plaza Cacique, Finca Santana, Neyba, Provincia Baoruco, República Dominicana", 7, 6, 0.08m, new DateTime(2026, 1, 1, 8, 0, 0, 0, DateTimeKind.Unspecified), null, null, 18.5079556m, 100.00m, -71.4373283m, "Pescadería Santana (Finca Santana)", 1.25m, 0.50m, 170.00m, 130.00m, 110.00m, new Guid("44444444-4444-4444-4444-444444444444"), false, "(829) 657-9408", 5 });

            migrationBuilder.InsertData(
                table: "Estanques",
                columns: new[] { "Id", "AlertaOxigenacionActiva", "CapacidadMaximaFisica", "Codigo", "DensidadRecomendada", "Estado", "FechaCreacion", "FechaSincronizacion", "FechaUltimaModificacion", "FechaUltimoMantenimiento", "MotivoMantenimiento", "Nombre", "RegistroGuid", "Sincronizado", "TieneMallaAntipajaros", "TipoMaterial" },
                values: new object[,]
                {
                    { 1, false, 10000, "EST-01", 3000, "Disponible", new DateTime(2026, 1, 1, 8, 0, 0, 0, DateTimeKind.Unspecified), null, null, null, null, "Estanque 1", new Guid("55555555-5555-5555-5555-000000000001"), false, true, "Circular de geomembrana" },
                    { 2, false, 10000, "EST-02", 3000, "Disponible", new DateTime(2026, 1, 1, 8, 0, 0, 0, DateTimeKind.Unspecified), null, null, null, null, "Estanque 2", new Guid("55555555-5555-5555-5555-000000000002"), false, true, "Circular de geomembrana" },
                    { 3, false, 10000, "EST-03", 3000, "Disponible", new DateTime(2026, 1, 1, 8, 0, 0, 0, DateTimeKind.Unspecified), null, null, null, null, "Estanque 3", new Guid("55555555-5555-5555-5555-000000000003"), false, true, "Circular de geomembrana" },
                    { 4, false, 10000, "EST-04", 3000, "Disponible", new DateTime(2026, 1, 1, 8, 0, 0, 0, DateTimeKind.Unspecified), null, null, null, null, "Estanque 4", new Guid("55555555-5555-5555-5555-000000000004"), false, true, "Circular de geomembrana" },
                    { 5, false, 10000, "EST-05", 3000, "Disponible", new DateTime(2026, 1, 1, 8, 0, 0, 0, DateTimeKind.Unspecified), null, null, null, null, "Estanque 5", new Guid("55555555-5555-5555-5555-000000000005"), false, true, "Circular de geomembrana" }
                });

            migrationBuilder.InsertData(
                table: "Insumos",
                columns: new[] { "Id", "Activo", "AlertaStockCriticoActiva", "Categoria", "Codigo", "CostoPromedioPorLibra", "CostoReferenciaQuintal", "EtapaAlimento", "FechaCreacion", "FechaSincronizacion", "FechaUltimaModificacion", "NombreProducto", "RegistroGuid", "Sincronizado", "StockActualLibras", "StockActualQuintales", "UmbralMinimoLibras", "UmbralMinimoQuintales" },
                values: new object[,]
                {
                    { 1, true, false, "Alimento Balanceado", "INS-ALM-01", 36.00m, 3600.00m, "Iniciador", new DateTime(2026, 1, 1, 8, 0, 0, 0, DateTimeKind.Unspecified), null, null, "Alimento Balanceado Iniciador", new Guid("66666666-6666-6666-6666-000000000001"), false, 1000.00m, 10.00m, 300.00m, 3.00m },
                    { 2, true, false, "Alimento Balanceado", "INS-ALM-02", 36.00m, 3600.00m, "Crecimiento", new DateTime(2026, 1, 1, 8, 0, 0, 0, DateTimeKind.Unspecified), null, null, "Alimento Balanceado Crecimiento", new Guid("66666666-6666-6666-6666-000000000002"), false, 1500.00m, 15.00m, 500.00m, 5.00m },
                    { 3, true, false, "Alimento Balanceado", "INS-ALM-03", 36.00m, 3600.00m, "Engorde", new DateTime(2026, 1, 1, 8, 0, 0, 0, DateTimeKind.Unspecified), null, null, "Alimento Balanceado Engorde", new Guid("66666666-6666-6666-6666-000000000003"), false, 2000.00m, 20.00m, 500.00m, 5.00m },
                    { 4, true, false, "Insumo Sanitario / Desparasitante", "INS-SAN-01", 25.00m, 2500.00m, null, new DateTime(2026, 1, 1, 8, 0, 0, 0, DateTimeKind.Unspecified), null, null, "Desparasitante / Sal en Grano Acuícola", new Guid("66666666-6666-6666-6666-000000000004"), false, 200.00m, 2.00m, 50.00m, 0.50m }
                });

            migrationBuilder.InsertData(
                table: "PautasDosificacion",
                columns: new[] { "Id", "Activa", "AplicaMedidaVasito", "CodigoPauta", "ConsumoMensualAproximadoLibras", "DiaFinCiclo", "DiaInicioCiclo", "FechaCreacion", "FechaSincronizacion", "FechaUltimaModificacion", "FrecuenciaHoras", "IndicacionOperativa", "NombreEtapa", "RacionMaximaLibras", "RacionMinimaLibras", "RegistroGuid", "Sincronizado", "TipoAlimentoRequerido" },
                values: new object[,]
                {
                    { 1, true, true, "PAU-01", 15.00m, 21, 1, new DateTime(2026, 1, 1, 8, 0, 0, 0, DateTimeKind.Unspecified), null, null, 2, "Alimento iniciador dosificado con vasito cada 2 horas (Semana 1: 0.75 lb, Semana 2: 1.50 lb, ~15 lb/mes)", "Etapa Inicial (Días 1-21)", 1.50m, 0.75m, new Guid("77777777-7777-7777-7777-000000000001"), false, "Iniciador" },
                    { 2, true, false, "PAU-02", 120.00m, 59, 22, new DateTime(2026, 1, 1, 8, 0, 0, 0, DateTimeKind.Unspecified), null, null, 2, "Cambio a alimento crecimiento: 5 lb por toma servidas cada 2 horas", "Transición Crecimiento (Días 22-59)", 5.00m, 3.00m, new Guid("77777777-7777-7777-7777-000000000002"), false, "Crecimiento" },
                    { 3, true, false, "PAU-03", 600.00m, 210, 60, new DateTime(2026, 1, 1, 8, 0, 0, 0, DateTimeKind.Unspecified), null, null, 2, "Régimen intensivo de engorde: 20 a 25 lb servidas cada 2 horas", "Régimen Intensivo Engorde (Día 60+)", 25.00m, 20.00m, new Guid("77777777-7777-7777-7777-000000000003"), false, "Engorde" }
                });

            migrationBuilder.InsertData(
                table: "Usuarios",
                columns: new[] { "Id", "Activo", "AlgoritmoHash", "CuentaBloqueada", "Departamento", "DesbloqueadoPorPropietarioId", "FechaCreacion", "FechaHoraBloqueo", "FechaSincronizacion", "FechaUltimaModificacion", "FechaUltimoAccesoExitoso", "IntentosFallidosConsecutivos", "MaximoIntentosPermitidos", "NombreCompleto", "NombreUsuario", "NotificacionBloqueoEnviadaPropietario", "PasswordHash", "RegistroGuid", "Rol", "Sincronizado" },
                values: new object[,]
                {
                    { 1, true, "bcrypt", false, "Gestión Administrativa", null, new DateTime(2026, 1, 1, 8, 0, 0, 0, DateTimeKind.Unspecified), null, null, null, null, 0, 5, "Administrador Santana", "admin", false, "$2a$11$qR07mJ3yV6PZ1C9e2Y6bX.Xl0vKxH5V3a7UoRkQmY6BqQ1E0F5P7O", new Guid("11111111-1111-1111-1111-111111111111"), "Propietario / Administrador", false },
                    { 2, true, "bcrypt", false, "Producción y Crianza", null, new DateTime(2026, 1, 1, 8, 0, 0, 0, DateTimeKind.Unspecified), null, null, null, null, 0, 5, "Encargado de Producción", "crianza", false, "$2a$11$qR07mJ3yV6PZ1C9e2Y6bX.Xl0vKxH5V3a7UoRkQmY6BqQ1E0F5P7O", new Guid("22222222-2222-2222-2222-222222222222"), "Encargado de Crianza", false },
                    { 3, true, "bcrypt", false, "Ventas y Despacho", null, new DateTime(2026, 1, 1, 8, 0, 0, 0, DateTimeKind.Unspecified), null, null, null, null, 0, 5, "Encargado de Ventas", "ventas", false, "$2a$11$qR07mJ3yV6PZ1C9e2Y6bX.Xl0vKxH5V3a7UoRkQmY6BqQ1E0F5P7O", new Guid("33333333-3333-3333-3333-333333333333"), "Encargado de Ventas", false }
                });

            migrationBuilder.CreateIndex(
                name: "IX_AplicacionesSanitarias_EstanqueId",
                table: "AplicacionesSanitarias",
                column: "EstanqueId");

            migrationBuilder.CreateIndex(
                name: "IX_AplicacionesSanitarias_InsumoSanitarioId",
                table: "AplicacionesSanitarias",
                column: "InsumoSanitarioId");

            migrationBuilder.CreateIndex(
                name: "IX_AplicacionesSanitarias_LoteId",
                table: "AplicacionesSanitarias",
                column: "LoteId");

            migrationBuilder.CreateIndex(
                name: "IX_AplicacionesSanitarias_UsuarioOperarioId",
                table: "AplicacionesSanitarias",
                column: "UsuarioOperarioId");

            migrationBuilder.CreateIndex(
                name: "IX_BitacorasAuditoria_UsuarioId",
                table: "BitacorasAuditoria",
                column: "UsuarioId");

            migrationBuilder.CreateIndex(
                name: "IX_CierresDiarios_UsuarioResponsableId",
                table: "CierresDiarios",
                column: "UsuarioResponsableId");

            migrationBuilder.CreateIndex(
                name: "IX_Cosechas_EstanqueId",
                table: "Cosechas",
                column: "EstanqueId");

            migrationBuilder.CreateIndex(
                name: "IX_Cosechas_LoteId",
                table: "Cosechas",
                column: "LoteId");

            migrationBuilder.CreateIndex(
                name: "IX_Cosechas_UsuarioResponsableId",
                table: "Cosechas",
                column: "UsuarioResponsableId");

            migrationBuilder.CreateIndex(
                name: "IX_EntradasAlmacen_InsumoId",
                table: "EntradasAlmacen",
                column: "InsumoId");

            migrationBuilder.CreateIndex(
                name: "IX_EntradasAlmacen_UsuarioPropietarioId",
                table: "EntradasAlmacen",
                column: "UsuarioPropietarioId");

            migrationBuilder.CreateIndex(
                name: "IX_Lotes_EstanqueId",
                table: "Lotes",
                column: "EstanqueId");

            migrationBuilder.CreateIndex(
                name: "IX_Lotes_UsuarioSiembraId",
                table: "Lotes",
                column: "UsuarioSiembraId");

            migrationBuilder.CreateIndex(
                name: "IX_MuestreosBiometricos_EstanqueId",
                table: "MuestreosBiometricos",
                column: "EstanqueId");

            migrationBuilder.CreateIndex(
                name: "IX_MuestreosBiometricos_LoteId",
                table: "MuestreosBiometricos",
                column: "LoteId");

            migrationBuilder.CreateIndex(
                name: "IX_MuestreosBiometricos_UsuarioOperarioId",
                table: "MuestreosBiometricos",
                column: "UsuarioOperarioId");

            migrationBuilder.CreateIndex(
                name: "IX_RegistrosAlimentacion_EstanqueId",
                table: "RegistrosAlimentacion",
                column: "EstanqueId");

            migrationBuilder.CreateIndex(
                name: "IX_RegistrosAlimentacion_InsumoAlimentoId",
                table: "RegistrosAlimentacion",
                column: "InsumoAlimentoId");

            migrationBuilder.CreateIndex(
                name: "IX_RegistrosAlimentacion_LoteId",
                table: "RegistrosAlimentacion",
                column: "LoteId");

            migrationBuilder.CreateIndex(
                name: "IX_RegistrosAlimentacion_PautaDosificacionId",
                table: "RegistrosAlimentacion",
                column: "PautaDosificacionId");

            migrationBuilder.CreateIndex(
                name: "IX_RegistrosAlimentacion_UsuarioOperarioId",
                table: "RegistrosAlimentacion",
                column: "UsuarioOperarioId");

            migrationBuilder.CreateIndex(
                name: "IX_RegistrosOxigenacion_EstanqueId",
                table: "RegistrosOxigenacion",
                column: "EstanqueId");

            migrationBuilder.CreateIndex(
                name: "IX_RegistrosOxigenacion_LoteId",
                table: "RegistrosOxigenacion",
                column: "LoteId");

            migrationBuilder.CreateIndex(
                name: "IX_RegistrosOxigenacion_UsuarioResponsableId",
                table: "RegistrosOxigenacion",
                column: "UsuarioResponsableId");

            migrationBuilder.CreateIndex(
                name: "IX_ReportesRentabilidad_EstanqueId",
                table: "ReportesRentabilidad",
                column: "EstanqueId");

            migrationBuilder.CreateIndex(
                name: "IX_ReportesRentabilidad_LoteId",
                table: "ReportesRentabilidad",
                column: "LoteId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ReportesRentabilidad_UsuarioPropietarioId",
                table: "ReportesRentabilidad",
                column: "UsuarioPropietarioId");

            migrationBuilder.CreateIndex(
                name: "IX_RespaldosDatos_UsuarioAdministradorId",
                table: "RespaldosDatos",
                column: "UsuarioAdministradorId");

            migrationBuilder.CreateIndex(
                name: "IX_Ventas_CierreDiarioId",
                table: "Ventas",
                column: "CierreDiarioId");

            migrationBuilder.CreateIndex(
                name: "IX_Ventas_CosechaOrigenId",
                table: "Ventas",
                column: "CosechaOrigenId");

            migrationBuilder.CreateIndex(
                name: "IX_Ventas_EstanqueOrigenId",
                table: "Ventas",
                column: "EstanqueOrigenId");

            migrationBuilder.CreateIndex(
                name: "IX_Ventas_LoteOrigenId",
                table: "Ventas",
                column: "LoteOrigenId");

            migrationBuilder.CreateIndex(
                name: "IX_Ventas_UsuarioAutorizadorPrecioId",
                table: "Ventas",
                column: "UsuarioAutorizadorPrecioId");

            migrationBuilder.CreateIndex(
                name: "IX_Ventas_UsuarioDespachoId",
                table: "Ventas",
                column: "UsuarioDespachoId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AplicacionesSanitarias");

            migrationBuilder.DropTable(
                name: "BitacorasAuditoria");

            migrationBuilder.DropTable(
                name: "ConfiguracionesGranja");

            migrationBuilder.DropTable(
                name: "EntradasAlmacen");

            migrationBuilder.DropTable(
                name: "MuestreosBiometricos");

            migrationBuilder.DropTable(
                name: "RegistrosAlimentacion");

            migrationBuilder.DropTable(
                name: "RegistrosOxigenacion");

            migrationBuilder.DropTable(
                name: "ReportesRentabilidad");

            migrationBuilder.DropTable(
                name: "RespaldosDatos");

            migrationBuilder.DropTable(
                name: "Ventas");

            migrationBuilder.DropTable(
                name: "Insumos");

            migrationBuilder.DropTable(
                name: "PautasDosificacion");

            migrationBuilder.DropTable(
                name: "CierresDiarios");

            migrationBuilder.DropTable(
                name: "Cosechas");

            migrationBuilder.DropTable(
                name: "Lotes");

            migrationBuilder.DropTable(
                name: "Estanques");

            migrationBuilder.DropTable(
                name: "Usuarios");
        }
    }
}
