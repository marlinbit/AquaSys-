using System;
using System.Collections.Generic;
using System.Linq;
using AquaSys.API.Middleware;
using AquaSys.Aplication.Interfaces;
using AquaSys.Aplication.Services;
using AquaSys.Infrastructure.Data;
using AquaSys.Infrastructure.Services;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

var builder = WebApplication.CreateBuilder(args);

// 1. Inyección de controladores Web API
builder.Services.AddControllers();

// 1.1 Configuración global de respuesta para errores de validación de ModelState (Disfrazar y enmascarar errores técnicos)
builder.Services.Configure<ApiBehaviorOptions>(options =>
{
    options.InvalidModelStateResponseFactory = context =>
    {
        var erroresAmigables = new List<string>();

        foreach (var (key, value) in context.ModelState)
        {
            foreach (var error in value.Errors)
            {
                string raw = error.ErrorMessage ?? string.Empty;
                string cleanKey = key.TrimStart('$', '.');

                string amigable;
                if (cleanKey.Equals("dto", StringComparison.OrdinalIgnoreCase) ||
                    cleanKey.Equals("model", StringComparison.OrdinalIgnoreCase) ||
                    cleanKey.Equals("body", StringComparison.OrdinalIgnoreCase) ||
                    raw.Contains("The dto field is required", StringComparison.OrdinalIgnoreCase) ||
                    raw.Contains("field 'dto'", StringComparison.OrdinalIgnoreCase))
                {
                    amigable = "El cuerpo de la solicitud no puede estar vacío. Debe enviar los datos del registro.";
                }
                else if (raw.Contains("For 'id'", StringComparison.OrdinalIgnoreCase) ||
                    raw.Contains("'id':", StringComparison.OrdinalIgnoreCase) ||
                    cleanKey.Equals("id", StringComparison.OrdinalIgnoreCase))
                {
                    amigable = "El identificador (id) de la entrada es obligatorio y debe ser un número válido.";
                }
                else if (cleanKey.Equals("CantidadQuintales", StringComparison.OrdinalIgnoreCase))
                {
                    amigable = "Debe ingresar una cantidad válida en quintales o libras mayor a cero.";
                }
                else if (cleanKey.Equals("CostoUnitario", StringComparison.OrdinalIgnoreCase))
                {
                    amigable = raw.Contains("5.00", StringComparison.OrdinalIgnoreCase) || raw.Contains("8.00", StringComparison.OrdinalIgnoreCase)
                        ? "El costo unitario por alevín debe estar estrictamente entre RD$5.00 y RD$8.00."
                        : "Debe ingresar un costo unitario válido mayor a cero.";
                }
                else if (cleanKey.Equals("CantidadSembrada", StringComparison.OrdinalIgnoreCase))
                {
                    amigable = "La cantidad sembrada debe estar entre 1 y 10,000 alevines.";
                }
                else if (cleanKey.Equals("VerificacionLlenadoAgua", StringComparison.OrdinalIgnoreCase))
                {
                    amigable = "Debe confirmar la verificación previa del llenado adecuado de agua.";
                }
                else if (cleanKey.Equals("VerificacionOxigenacion", StringComparison.OrdinalIgnoreCase))
                {
                    amigable = "Debe confirmar la verificación previa del sistema de oxigenación.";
                }
                else if (cleanKey.Equals("ConfirmarAlertaDensidad", StringComparison.OrdinalIgnoreCase))
                {
                    amigable = "Debe confirmar explícitamente la alerta de sobredensidad.";
                }
                else if (cleanKey.Equals("TipoEntrada", StringComparison.OrdinalIgnoreCase))
                {
                    amigable = "Debe seleccionar un tipo de entrada válido ('Alimento por Quintales' o 'Insumo Sanitario / Desparasitante').";
                }
                else if (cleanKey.Equals("EtapaAlimento", StringComparison.OrdinalIgnoreCase))
                {
                    amigable = "Debe seleccionar una etapa de alimento válida (Iniciador, Crecimiento o Engorde). No se puede dejar vacía.";
                }
                else if (cleanKey.Equals("FechaEntrada", StringComparison.OrdinalIgnoreCase) ||
                         cleanKey.Equals("FechaInicio", StringComparison.OrdinalIgnoreCase) ||
                         raw.Contains("System.DateTime", StringComparison.OrdinalIgnoreCase))
                {
                    amigable = "Debe indicar una fecha válida.";
                }
                else if (cleanKey.Equals("Proveedor", StringComparison.OrdinalIgnoreCase))
                {
                    amigable = "Debe indicar el nombre del proveedor o suplidor.";
                }
                else if (cleanKey.Equals("InsumoId", StringComparison.OrdinalIgnoreCase) ||
                         cleanKey.Equals("InsumoAlimentoId", StringComparison.OrdinalIgnoreCase))
                {
                    amigable = "Debe seleccionar un insumo o alimento válido.";
                }
                else if (cleanKey.Equals("CantidadLibras", StringComparison.OrdinalIgnoreCase))
                {
                    amigable = "Debe ingresar una cantidad válida en libras mayor a cero.";
                }
                else if (cleanKey.Equals("NumeroMedidasVasito", StringComparison.OrdinalIgnoreCase))
                {
                    amigable = "Debe ingresar un número válido de medidas (vasitos) mayor a cero.";
                }
                else if (cleanKey.Equals("NumeroPecesMuestra", StringComparison.OrdinalIgnoreCase))
                {
                    amigable = "Debe indicar la cantidad de peces capturados en la muestra (número entero mayor a cero).";
                }
                else if (cleanKey.Equals("PesoConjuntoMuestraLibras", StringComparison.OrdinalIgnoreCase))
                {
                    amigable = "Debe indicar el peso conjunto total de la muestra en libras (valor positivo mayor a cero).";
                }
                else if (cleanKey.Equals("HorarioToma", StringComparison.OrdinalIgnoreCase))
                {
                    amigable = "Debe indicar un horario válido para la toma de alimento.";
                }
                else if (cleanKey.Equals("EstanqueId", StringComparison.OrdinalIgnoreCase))
                {
                    amigable = "Debe seleccionar un estanque válido.";
                }
                else if (cleanKey.Equals("NuevoEstado", StringComparison.OrdinalIgnoreCase))
                {
                    amigable = "Debe seleccionar un estado válido para el estanque ('Disponible' o 'Mantenimiento').";
                }
                else if (cleanKey.Equals("Motivo", StringComparison.OrdinalIgnoreCase))
                {
                    amigable = "Debe indicar el motivo del mantenimiento.";
                }
                else if (cleanKey.Equals("EstadoOperativo", StringComparison.OrdinalIgnoreCase))
                {
                    amigable = "Debe indicar el estado operativo de la oxigenación ('Óptimo / Flujo continuo' o 'Alerta / Anomalía').";
                }
                else if (cleanKey.Equals("EquipoSupervisado", StringComparison.OrdinalIgnoreCase))
                {
                    amigable = "Debe seleccionar el equipo supervisado ('Soplador (Blower)', 'Aireador / Paleta de difusión' o 'Flujo general').";
                }
                else if (cleanKey.Equals("NombreCompleto", StringComparison.OrdinalIgnoreCase))
                {
                    amigable = "Debe ingresar el nombre completo del trabajador o usuario.";
                }
                else if (cleanKey.Equals("NombreUsuario", StringComparison.OrdinalIgnoreCase))
                {
                    amigable = "Debe ingresar un nombre de usuario para el inicio de sesión.";
                }
                else if (cleanKey.Equals("Rol", StringComparison.OrdinalIgnoreCase))
                {
                    amigable = "Debe seleccionar un rol válido para el usuario.";
                }
                else if (cleanKey.Equals("Departamento", StringComparison.OrdinalIgnoreCase))
                {
                    amigable = "Debe indicar el departamento de la granja al que pertenece el usuario.";
                }
                else if (cleanKey.Equals("Password", StringComparison.OrdinalIgnoreCase))
                {
                    amigable = "Debe asignar una contraseña o clave de acceso de al menos 4 caracteres.";
                }
                else if (raw.Contains("could not be converted", StringComparison.OrdinalIgnoreCase))
                {
                    amigable = $"El valor proporcionado para '{cleanKey}' no tiene un formato válido.";
                }
                else if (raw.Contains("is required", StringComparison.OrdinalIgnoreCase) ||
                         raw.Contains("Required field is not provided", StringComparison.OrdinalIgnoreCase))
                {
                    amigable = $"El campo '{cleanKey}' es obligatorio.";
                }
                else if (!string.IsNullOrWhiteSpace(raw))
                {
                    amigable = raw;
                }
                else
                {
                    amigable = $"Dato inválido en '{cleanKey}'.";
                }

                if (!erroresAmigables.Contains(amigable))
                {
                    erroresAmigables.Add(amigable);
                }
            }
        }

        string mensajeConsolidado = erroresAmigables.Count switch
        {
            0 => "Los datos enviados en la solicitud no son válidos.",
            1 => erroresAmigables[0],
            _ => $"Se encontraron {erroresAmigables.Count} errores en la solicitud: {string.Join(" | ", erroresAmigables)}"
        };

        return new BadRequestObjectResult(new
        {
            exito = false,
            mensaje = mensajeConsolidado,
            datos = (object?)null,
            errores = erroresAmigables
        });
    };
});

// 2. Configuración de Swagger / OpenAPI con Swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// 3. Configuración de base de datos SQL Server y Entity Framework Core
builder.Services.AddDbContext<AquaSysDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("AquaSysConnection")));

// 4. Inyección de dependencias de servicios de aplicación
builder.Services.AddScoped<IAlmacenAppService, AlmacenService>();
builder.Services.AddScoped<IAlmacenService, AlmacenService>();
builder.Services.AddScoped<IEstanqueAppService, EstanqueService>();
builder.Services.AddScoped<IOxigenacionAppService, OxigenacionService>();
builder.Services.AddScoped<ISiembraService, SiembraService>(); // HU-02
builder.Services.AddScoped<IAlimentacionService, AlimentacionService>(); // HU-03
builder.Services.AddScoped<IDosificacionService, DosificacionService>(); // HU-04
builder.Services.AddScoped<ISanidadService, SanidadService>(); // HU-06
builder.Services.AddScoped<IMuestreoBiometricoService, MuestreoBiometricoService>(); // HU-07
builder.Services.AddScoped<ICosechaService, CosechaService>(); // HU-08
builder.Services.AddScoped<IVentaService, VentaService>(); // HU-11
builder.Services.AddScoped<IRespaldoSincronizacionService, RespaldoSincronizacionService>(); // HU-15

// 5. Configuración de CORS para clientes/frontend
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

var app = builder.Build();

// 5.1 Middleware global de enmascaramiento de excepciones (Exception Masking)
app.UseMiddleware<ErrorMaskingMiddleware>();

// 6. Pipeline HTTP: Habilitar Swagger siempre como punto de entrada de la API
app.UseSwagger();
app.UseSwaggerUI(c =>
{
    c.SwaggerEndpoint("/swagger/v1/swagger.json", "AquaSys API v1");
    c.RoutePrefix = string.Empty; // Servir Swagger UI en la raíz http://localhost:<puerto>/
});

app.UseHttpsRedirection();
app.UseCors("AllowAll");
app.UseAuthorization();

app.MapControllers();

// 7. HU-15: Verificación y aseguramiento de la tabla ColaSincronizacion en SQL Server local
try
{
    using var scope = app.Services.CreateScope();
    var dbContext = scope.ServiceProvider.GetRequiredService<AquaSysDbContext>();
    dbContext.Database.ExecuteSqlRaw(@"
        IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'ColaSincronizacion')
        BEGIN
            CREATE TABLE [ColaSincronizacion] (
                [Id] int NOT NULL IDENTITY,
                [TransaccionGuid] uniqueidentifier NOT NULL,
                [Modulo] nvarchar(60) NOT NULL,
                [TipoOperacion] nvarchar(50) NOT NULL,
                [PayloadJson] nvarchar(max) NOT NULL,
                [FechaRegistroLocal] datetime2 NOT NULL,
                [Sincronizado] bit NOT NULL,
                [FechaSincronizacion] datetime2 NULL,
                [DestinoSincronizacion] nvarchar(200) NULL,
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

app.Run();
