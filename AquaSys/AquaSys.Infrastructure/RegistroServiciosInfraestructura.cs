using System;
using AquaSys.Aplication.Contracts.Persistence;
using AquaSys.Aplication.Contracts.Services;
using AquaSys.Infrastructure.Data;
using AquaSys.Infrastructure.Repositories;
using AquaSys.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace AquaSys.Infrastructure;

/// <summary>
/// Métodos de extensión para registrar e inicializar la capa de Infraestructura/Persistencia
/// manteniendo Program.cs desacoplado de Entity Framework Core y SQL Server.
/// </summary>
public static class RegistroServiciosInfraestructura
{
    public static IServiceCollection RegistrarServiciosInfraestructura(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // Configuración de SQL Server y Entity Framework Core
        services.AddDbContext<AquaSysDbContext>(options =>
            options.UseSqlServer(configuration.GetConnectionString("AquaSysConnection")));

        // Patrón Repositorio Genérico (con AsNoTracking en lecturas)
        services.AddScoped(typeof(IRepositorio<>), typeof(Repositorio<>));

        // Registro de contratos de Servicios de Aplicación por módulo
        services.AddScoped<IAlmacenAppService, AlmacenService>();
        services.AddScoped<IAlmacenService, AlmacenService>();
        services.AddScoped<IMonitoreoAlmacenService, MonitoreoAlmacenService>(); // HU-10
        services.AddScoped<IEstanqueAppService, EstanqueService>();
        services.AddScoped<IOxigenacionAppService, OxigenacionService>();
        services.AddScoped<ISiembraService, SiembraService>(); // HU-02
        services.AddScoped<IAlimentacionService, AlimentacionService>(); // HU-03
        services.AddScoped<IDosificacionService, DosificacionService>(); // HU-04
        services.AddScoped<ISanidadService, SanidadService>(); // HU-06
        services.AddScoped<IMuestreoBiometricoService, MuestreoBiometricoService>(); // HU-07
        services.AddScoped<ICosechaService, CosechaService>(); // HU-08
        services.AddScoped<IVentaService, VentaService>(); // HU-11
        services.AddScoped<IRentabilidadService, RentabilidadService>(); // HU-13
        services.AddScoped<IRespaldoSincronizacionService, RespaldoSincronizacionService>(); // HU-15

        return services;
    }

    /// <summary>
    /// HU-15: Asegura la existencia de la tabla ColaSincronizacion en SQL Server local sin exponer EF Core a la capa API.
    /// </summary>
    public static void AsegurarInfraestructuraLocal(this IServiceProvider serviceProvider)
    {
        try
        {
            using var scope = serviceProvider.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<AquaSysDbContext>();
            dbContext.Database.ExecuteSqlRaw(@"
                IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'ColaSincronizacion')
                BEGIN
                    CREATE TABLE [ColaSincronizacion] (
                        [Id] int NOT NULL IDENTITY,
                        [TransaccionGuid] uniqueidentifier NOT NULL,
                        [Modulo] varchar(60) NOT NULL,
                        [TipoOperacion] varchar(50) NOT NULL,
                        [PayloadJson] nvarchar(max) NOT NULL,
                        [FechaRegistroLocal] datetime2 NOT NULL,
                        [Sincronizado] bit NOT NULL,
                        [FechaSincronizacion] datetime2 NULL,
                        [DestinoSincronizacion] varchar(200) NULL,
                        CONSTRAINT [PK_ColaSincronizacion] PRIMARY KEY ([Id])
                    );
                    CREATE UNIQUE INDEX [IX_ColaSincronizacion_TransaccionGuid] ON [ColaSincronizacion] ([TransaccionGuid]);
                    CREATE INDEX [IX_ColaSincronizacion_Sincronizado] ON [ColaSincronizacion] ([Sincronizado]);
                END
            ");
        }
        catch
        {
            // Omitir si la base de datos se inicializa en modo offline estricto
        }
    }
}
