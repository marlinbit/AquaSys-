using System;
using Microsoft.EntityFrameworkCore;
using AquaSys.Domain.Entities;

namespace AquaSys.Infrastructure.Data
{
    public class AquaSysDbContext : DbContext
    {
        public AquaSysDbContext(DbContextOptions<AquaSysDbContext> options)
            : base(options)
        {
        }

        public DbSet<Usuario> Usuarios => Set<Usuario>();
        public DbSet<ConfiguracionGranja> ConfiguracionesGranja => Set<ConfiguracionGranja>();
        public DbSet<Estanque> Estanques => Set<Estanque>();
        public DbSet<Lote> Lotes => Set<Lote>();
        public DbSet<Insumo> Insumos => Set<Insumo>();
        public DbSet<EntradaAlmacen> EntradasAlmacen => Set<EntradaAlmacen>();
        public DbSet<PautaDosificacionEtapa> PautasDosificacion => Set<PautaDosificacionEtapa>();
        public DbSet<RegistroAlimentacion> RegistrosAlimentacion => Set<RegistroAlimentacion>();
        public DbSet<RegistroOxigenacion> RegistrosOxigenacion => Set<RegistroOxigenacion>();
        public DbSet<AplicacionSanitaria> AplicacionesSanitarias => Set<AplicacionSanitaria>();
        public DbSet<MuestreoBiometrico> MuestreosBiometricos => Set<MuestreoBiometrico>();
        public DbSet<Cosecha> Cosechas => Set<Cosecha>();
        public DbSet<Venta> Ventas => Set<Venta>();
        public DbSet<CierreDiario> CierresDiarios => Set<CierreDiario>();
        public DbSet<ReporteRentabilidadCiclo> ReportesRentabilidad => Set<ReporteRentabilidadCiclo>();
        public DbSet<BitacoraAuditoria> BitacorasAuditoria => Set<BitacoraAuditoria>();
        public DbSet<RespaldoDatos> RespaldosDatos => Set<RespaldoDatos>();
        public DbSet<RegistroColaSincronizacion> ColaSincronizacion => Set<RegistroColaSincronizacion>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Evitar eliminaciones en cascada circulares o múltiples en SQL Server
            foreach (var relationship in modelBuilder.Model.GetEntityTypes().SelectMany(e => e.GetForeignKeys()))
            {
                relationship.DeleteBehavior = DeleteBehavior.Restrict;
            }

            // Configuraciones de precisión decimal
            modelBuilder.Entity<ConfiguracionGranja>()
                .Property(c => c.Latitud).HasPrecision(10, 7);
            modelBuilder.Entity<ConfiguracionGranja>()
                .Property(c => c.Longitud).HasPrecision(10, 7);

            // Relación 1 a 1 entre Lote y ReporteRentabilidadCiclo
            modelBuilder.Entity<Lote>()
                .HasOne(l => l.ReporteRentabilidad)
                .WithOne(r => r.Lote)
                .HasForeignKey<ReporteRentabilidadCiclo>(r => r.LoteId)
                .OnDelete(DeleteBehavior.Restrict);

            // HU-02: Configuración Fluent API de precisión monetaria decimal(12,2) para Lote / Siembra (RNF-04, RNF-05)
            modelBuilder.Entity<Lote>(entity =>
            {
                entity.ToTable("Lotes");
                entity.Property(l => l.CostoUnitarioAlevin).HasColumnType("decimal(12,2)").HasPrecision(12, 2);
                entity.Property(l => l.CostoTotalInicialAlevines).HasColumnType("decimal(12,2)").HasPrecision(12, 2);
                entity.Property(l => l.ConsumoAcumuladoAlimentoLibras).HasColumnType("decimal(12,2)").HasPrecision(12, 2);
                entity.Property(l => l.CostoAcumuladoAlimento).HasColumnType("decimal(12,2)").HasPrecision(12, 2);
                entity.Property(l => l.CostoAcumuladoSanitario).HasColumnType("decimal(12,2)").HasPrecision(12, 2);
                entity.Property(l => l.BiomasaComercialDisponibleLibras).HasColumnType("decimal(12,2)").HasPrecision(12, 2);
            });

            modelBuilder.Ignore<LoteSiembra>();
            modelBuilder.Ignore<HistorialRespaldo>();

            // HU-03: Configuración Fluent API de precisión decimal(12,2) para RegistroAlimentacion (RNF-04, RNF-05)
            modelBuilder.Entity<RegistroAlimentacion>(entity =>
            {
                entity.ToTable("RegistrosAlimentacion");
                entity.Property(r => r.NumeroMedidasVasito).HasColumnType("decimal(12,2)").HasPrecision(12, 2);
                entity.Property(r => r.EquivalenteVasitoLibrasAplicado).HasColumnType("decimal(12,2)").HasPrecision(12, 2);
                entity.Property(r => r.RacionSugeridaLibras).HasColumnType("decimal(12,2)").HasPrecision(12, 2);
                entity.Property(r => r.CantidadLibrasServidas).HasColumnType("decimal(12,2)").HasPrecision(12, 2);
                entity.Property(r => r.CostoRacionImputado).HasColumnType("decimal(12,2)").HasPrecision(12, 2);
            });

            // HU-07: Configuración Fluent API de precisión decimal(12,2) para MuestreoBiometrico (RNF-04, RNF-05)
            modelBuilder.Entity<MuestreoBiometrico>(entity =>
            {
                entity.ToTable("MuestreosBiometricos");
                entity.Property(m => m.PesoConjuntoMuestraLibras).HasColumnType("decimal(12,2)").HasPrecision(12, 2);
                entity.Property(m => m.PesoPromedioUnitarioLibras).HasColumnType("decimal(12,2)").HasPrecision(12, 2);
                entity.Property(m => m.GananciaPesoRespectoAnteriorLb).HasColumnType("decimal(12,2)").HasPrecision(12, 2);
            });

            // HU-15: Configuración de tabla de cola de sincronización con índice de idempotencia
            modelBuilder.Entity<RegistroColaSincronizacion>(entity =>
            {
                entity.ToTable("ColaSincronizacion");
                entity.HasIndex(c => c.TransaccionGuid).IsUnique();
                entity.HasIndex(c => c.Sincronizado);
            });

            // Seed inicial de datos esenciales
            SeedInitialData(modelBuilder);
        }

        private static void SeedInitialData(ModelBuilder modelBuilder)
        {
            var seedGuid = new Guid("11111111-1111-1111-1111-111111111111");
            var fechaSeed = new DateTime(2026, 1, 1, 8, 0, 0);

            // 1. Usuarios del sistema
            modelBuilder.Entity<Usuario>().HasData(
                new Usuario
                {
                    Id = 1,
                    RegistroGuid = seedGuid,
                    FechaCreacion = fechaSeed,
                    NombreCompleto = "Administrador Santana",
                    NombreUsuario = "admin",
                    PasswordHash = "$2a$11$qR07mJ3yV6PZ1C9e2Y6bX.Xl0vKxH5V3a7UoRkQmY6BqQ1E0F5P7O", // Clave por defecto segura
                    AlgoritmoHash = "bcrypt",
                    Rol = "Propietario / Administrador",
                    Departamento = "Gestión Administrativa",
                    Activo = true
                },
                new Usuario
                {
                    Id = 2,
                    RegistroGuid = new Guid("22222222-2222-2222-2222-222222222222"),
                    FechaCreacion = fechaSeed,
                    NombreCompleto = "Encargado de Producción",
                    NombreUsuario = "crianza",
                    PasswordHash = "$2a$11$qR07mJ3yV6PZ1C9e2Y6bX.Xl0vKxH5V3a7UoRkQmY6BqQ1E0F5P7O",
                    AlgoritmoHash = "bcrypt",
                    Rol = "Encargado de Crianza",
                    Departamento = "Producción y Crianza",
                    Activo = true
                },
                new Usuario
                {
                    Id = 3,
                    RegistroGuid = new Guid("33333333-3333-3333-3333-333333333333"),
                    FechaCreacion = fechaSeed,
                    NombreCompleto = "Encargado de Ventas",
                    NombreUsuario = "ventas",
                    PasswordHash = "$2a$11$qR07mJ3yV6PZ1C9e2Y6bX.Xl0vKxH5V3a7UoRkQmY6BqQ1E0F5P7O",
                    AlgoritmoHash = "bcrypt",
                    Rol = "Encargado de Ventas",
                    Departamento = "Ventas y Despacho",
                    Activo = true
                }
            );

            // 2. Configuración Granja
            modelBuilder.Entity<ConfiguracionGranja>().HasData(
                new ConfiguracionGranja
                {
                    Id = 1,
                    RegistroGuid = new Guid("44444444-4444-4444-4444-444444444444"),
                    FechaCreacion = fechaSeed,
                    NombreComercial = "Pescadería Santana (Finca Santana)",
                    ActividadProductiva = "Producción acuícola intensiva y venta directa al por mayor y al detalle, en pie (viva) o procesada",
                    ContactoResponsable = "Encargado de Producción y Crianza / Administración",
                    TelefonoContacto = "(829) 657-9408",
                    DireccionFisica = "Colonia Plaza Cacique, Finca Santana, Neyba, Provincia Baoruco, República Dominicana",
                    Latitud = 18.5079556m,
                    Longitud = -71.4373283m,
                    TotalEstanquesInstalados = 5,
                    EquivalenteLibrasVasito = 0.08m,
                    LibrasPorQuintal = 100.00m,
                    CostoMinimoAlevin = 5.00m,
                    CostoMaximoAlevin = 8.00m,
                    PrecioMinimoLibraViva = 110.00m,
                    PrecioMaximoLibraViva = 130.00m,
                    PrecioFijoLibraProcesada = 170.00m,
                    PesoComercialMinimoLb = 0.50m,
                    PesoComercialMaximoLb = 1.25m,
                    DuracionCicloMinimoMeses = 6,
                    DuracionCicloMaximoMeses = 7
                }
            );

            // 3. Los 5 estanques circulares de geomembrana
            modelBuilder.Entity<Estanque>().HasData(
                new Estanque { Id = 1, RegistroGuid = new Guid("55555555-5555-5555-5555-000000000001"), FechaCreacion = fechaSeed, Codigo = "EST-01", Nombre = "Estanque 1", TipoMaterial = "Circular de geomembrana", CapacidadMaximaFisica = 10000, DensidadRecomendada = 3000, Estado = "Disponible", TieneMallaAntipajaros = true },
                new Estanque { Id = 2, RegistroGuid = new Guid("55555555-5555-5555-5555-000000000002"), FechaCreacion = fechaSeed, Codigo = "EST-02", Nombre = "Estanque 2", TipoMaterial = "Circular de geomembrana", CapacidadMaximaFisica = 10000, DensidadRecomendada = 3000, Estado = "Disponible", TieneMallaAntipajaros = true },
                new Estanque { Id = 3, RegistroGuid = new Guid("55555555-5555-5555-5555-000000000003"), FechaCreacion = fechaSeed, Codigo = "EST-03", Nombre = "Estanque 3", TipoMaterial = "Circular de geomembrana", CapacidadMaximaFisica = 10000, DensidadRecomendada = 3000, Estado = "Disponible", TieneMallaAntipajaros = true },
                new Estanque { Id = 4, RegistroGuid = new Guid("55555555-5555-5555-5555-000000000004"), FechaCreacion = fechaSeed, Codigo = "EST-04", Nombre = "Estanque 4", TipoMaterial = "Circular de geomembrana", CapacidadMaximaFisica = 10000, DensidadRecomendada = 3000, Estado = "Disponible", TieneMallaAntipajaros = true },
                new Estanque { Id = 5, RegistroGuid = new Guid("55555555-5555-5555-5555-000000000005"), FechaCreacion = fechaSeed, Codigo = "EST-05", Nombre = "Estanque 5", TipoMaterial = "Circular de geomembrana", CapacidadMaximaFisica = 10000, DensidadRecomendada = 3000, Estado = "Disponible", TieneMallaAntipajaros = true }
            );

            // 4. Insumos iniciales de almacén
            modelBuilder.Entity<Insumo>().HasData(
                new Insumo
                {
                    Id = 1,
                    RegistroGuid = new Guid("66666666-6666-6666-6666-000000000001"),
                    FechaCreacion = fechaSeed,
                    Codigo = "INS-ALM-01",
                    NombreProducto = "Alimento Balanceado Iniciador",
                    Categoria = "Alimento Balanceado",
                    EtapaAlimento = "Iniciador",
                    StockActualLibras = 300.00m,
                    StockActualQuintales = 3.00m,
                    UmbralMinimoQuintales = 2.00m,
                    UmbralMinimoLibras = 200.00m,
                    AlertaStockCriticoActiva = false,
                    CostoReferenciaQuintal = 3600.00m,
                    CostoPromedioPorLibra = 36.00m,
                    Activo = true
                },
                new Insumo
                {
                    Id = 2,
                    RegistroGuid = new Guid("66666666-6666-6666-6666-000000000002"),
                    FechaCreacion = fechaSeed,
                    Codigo = "INS-ALM-02",
                    NombreProducto = "Alimento Balanceado Crecimiento",
                    Categoria = "Alimento Balanceado",
                    EtapaAlimento = "Crecimiento",
                    StockActualLibras = 400.00m,
                    StockActualQuintales = 4.00m,
                    UmbralMinimoQuintales = 3.00m,
                    UmbralMinimoLibras = 300.00m,
                    AlertaStockCriticoActiva = false,
                    CostoReferenciaQuintal = 3600.00m,
                    CostoPromedioPorLibra = 36.00m,
                    Activo = true
                },
                new Insumo
                {
                    Id = 3,
                    RegistroGuid = new Guid("66666666-6666-6666-6666-000000000003"),
                    FechaCreacion = fechaSeed,
                    Codigo = "INS-ALM-03",
                    NombreProducto = "Alimento Balanceado Engorde",
                    Categoria = "Alimento Balanceado",
                    EtapaAlimento = "Engorde",
                    StockActualLibras = 250.00m,
                    StockActualQuintales = 2.50m,
                    UmbralMinimoQuintales = 5.00m,
                    UmbralMinimoLibras = 500.00m,
                    AlertaStockCriticoActiva = true,
                    CostoReferenciaQuintal = 3600.00m,
                    CostoPromedioPorLibra = 36.00m,
                    Activo = true
                },
                new Insumo
                {
                    Id = 4,
                    RegistroGuid = new Guid("66666666-6666-6666-6666-000000000004"),
                    FechaCreacion = fechaSeed,
                    Codigo = "INS-SAN-01",
                    NombreProducto = "Desparasitante / Sal en Grano Acuícola",
                    Categoria = "Insumo Sanitario / Desparasitante",
                    EtapaAlimento = null,
                    StockActualLibras = 25.00m,
                    StockActualQuintales = 0.25m,
                    UmbralMinimoQuintales = 0.10m,
                    UmbralMinimoLibras = 10.00m,
                    AlertaStockCriticoActiva = false,
                    CostoReferenciaQuintal = 2500.00m,
                    CostoPromedioPorLibra = 25.00m,
                    Activo = true
                }
            );

            // 5. Pautas de dosificación por etapa
            modelBuilder.Entity<PautaDosificacionEtapa>().HasData(
                new PautaDosificacionEtapa
                {
                    Id = 1,
                    RegistroGuid = new Guid("77777777-7777-7777-7777-000000000001"),
                    FechaCreacion = fechaSeed,
                    CodigoPauta = "PAU-01",
                    NombreEtapa = "Etapa Inicial (Días 1-21)",
                    TipoAlimentoRequerido = "Iniciador",
                    DiaInicioCiclo = 1,
                    DiaFinCiclo = 21,
                    FrecuenciaHoras = 2,
                    RacionMinimaLibras = 0.75m,
                    RacionMaximaLibras = 1.50m,
                    ConsumoMensualAproximadoLibras = 15.00m,
                    AplicaMedidaVasito = true,
                    IndicacionOperativa = "Alimento iniciador dosificado con vasito cada 2 horas (Semana 1: 0.75 lb, Semana 2: 1.50 lb, ~15 lb/mes)",
                    Activa = true
                },
                new PautaDosificacionEtapa
                {
                    Id = 2,
                    RegistroGuid = new Guid("77777777-7777-7777-7777-000000000002"),
                    FechaCreacion = fechaSeed,
                    CodigoPauta = "PAU-02",
                    NombreEtapa = "Transición Crecimiento (Días 22-59)",
                    TipoAlimentoRequerido = "Crecimiento",
                    DiaInicioCiclo = 22,
                    DiaFinCiclo = 59,
                    FrecuenciaHoras = 2,
                    RacionMinimaLibras = 3.00m,
                    RacionMaximaLibras = 5.00m,
                    ConsumoMensualAproximadoLibras = 120.00m,
                    AplicaMedidaVasito = false,
                    IndicacionOperativa = "Cambio a alimento crecimiento: 5 lb por toma servidas cada 2 horas",
                    Activa = true
                },
                new PautaDosificacionEtapa
                {
                    Id = 3,
                    RegistroGuid = new Guid("77777777-7777-7777-7777-000000000003"),
                    FechaCreacion = fechaSeed,
                    CodigoPauta = "PAU-03",
                    NombreEtapa = "Régimen Intensivo Engorde (Día 60+)",
                    TipoAlimentoRequerido = "Engorde",
                    DiaInicioCiclo = 60,
                    DiaFinCiclo = 210,
                    FrecuenciaHoras = 2,
                    RacionMinimaLibras = 20.00m,
                    RacionMaximaLibras = 25.00m,
                    ConsumoMensualAproximadoLibras = 600.00m,
                    AplicaMedidaVasito = false,
                    IndicacionOperativa = "Régimen intensivo de engorde: 20 a 25 lb servidas cada 2 horas",
                    Activa = true
                }
            );
        }
    }
}
