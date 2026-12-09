using System;
using System.Collections.Generic;
using System.Linq;
using AquaSys.API.Middleware;
using AquaSys.Infrastructure;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Mvc;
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

// 2. Configuración de Swagger / OpenAPI con Swashbuckle (ordenado por flujo operativo y con Ventas/Comprobantes separados)
var ordenSecciones = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
{
    ["Catalogo"] = 1,
    ["Auth"] = 2,
    ["Usuarios"] = 3,
    ["Estanques"] = 4,
    ["Oxigenacion"] = 5,
    ["Siembras"] = 6,
    ["Almacen"] = 7,
    ["MonitoreoAlmacen"] = 8,
    ["Dosificacion"] = 9,
    ["Alimentacion"] = 10,
    ["Sanidad"] = 11,
    ["Muestreos"] = 12,
    ["Cosechas"] = 13,
    ["Ventas"] = 14,
    ["Comprobantes"] = 15,
    ["Rentabilidad"] = 16,
    ["Dashboard"] = 17,
    ["SistemaRespaldos"] = 18
};

var ordenEndpoints = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
{
    // 1. Catalogo
    ["GET api/Catalogo"] = 1,

    // 2. Auth
    ["POST api/Auth/login"] = 1,

    // 3. Usuarios
    ["GET api/Usuarios/catalogo"] = 1,
    ["GET api/Usuarios"] = 2,
    ["POST api/Usuarios"] = 3,
    ["PUT api/Usuarios/{id}"] = 4,
    ["POST api/Usuarios/{id}/desbloquear"] = 5,
    ["GET api/Usuarios/auditoria"] = 6,

    // 4. Estanques
    ["GET api/Estanques"] = 1,
    ["GET api/Estanques/{id}"] = 2,
    ["POST api/Estanques/cambiar-estado"] = 3,

    // 5. Oxigenacion
    ["GET api/Oxigenacion/resumen"] = 1,
    ["POST api/Oxigenacion/chequeo"] = 2,
    ["GET api/Oxigenacion/historial"] = 3,

    // 6. Siembras
    ["POST api/Siembras"] = 1,
    ["GET api/Siembras"] = 2,
    ["GET api/Siembras/{id}"] = 3,
    ["GET api/Siembras/estanque/{estanqueId}"] = 4,
    ["PUT api/Siembras/{id}"] = 5,

    // 7. Almacen
    ["GET api/Almacen/stock"] = 1,
    ["POST api/Almacen/entradas"] = 2,
    ["GET api/Almacen/entradas"] = 3,
    ["PUT api/Almacen/entradas/{id}"] = 4,
    ["DELETE api/Almacen/entradas/{id}"] = 5,

    // 8. MonitoreoAlmacen
    ["GET api/almacen/monitoreo"] = 1,
    ["GET api/almacen/monitoreo/alertas"] = 2,
    ["GET api/almacen/monitoreo/insumo/{insumoId}"] = 3,
    ["PUT api/almacen/monitoreo/umbral"] = 4,

    // 9. Dosificacion
    ["GET api/Dosificacion/catalogo-pautas"] = 1,
    ["GET api/Dosificacion/estanques-resumen"] = 2,
    ["GET api/Dosificacion/guia/{estanqueId}"] = 3,
    ["POST api/Dosificacion/simular"] = 4,

    // 10. Alimentacion
    ["GET api/Alimentacion/pauta-sugerida/{estanqueId}"] = 1,
    ["POST api/Alimentacion/raciones"] = 2,
    ["GET api/Alimentacion/raciones"] = 3,
    ["GET api/Alimentacion/raciones/estanque/{estanqueId}"] = 4,
    ["GET api/Alimentacion/raciones/lote/{loteId}"] = 5,
    ["GET api/Alimentacion/consumo-acumulado/{estanqueId}"] = 6,
    ["PUT api/Alimentacion/raciones/{id}"] = 7,
    ["DELETE api/Alimentacion/raciones/{id}"] = 8,

    // 11. Sanidad
    ["GET api/Sanidad/insumos-disponibles"] = 1,
    ["POST api/Sanidad/aplicaciones"] = 2,
    ["GET api/Sanidad/historial"] = 3,
    ["GET api/Sanidad/lote/{loteId}"] = 4,
    ["DELETE api/Sanidad/aplicaciones/{id}"] = 5,

    // 12. Muestreos
    ["POST api/Muestreos"] = 1,
    ["GET api/Muestreos"] = 2,
    ["GET api/Muestreos/{id}"] = 3,
    ["GET api/Muestreos/evolucion/estanque/{estanqueId}"] = 4,
    ["GET api/Muestreos/evolucion/lote/{loteId}"] = 5,

    // 13. Cosechas
    ["POST api/Cosechas"] = 1,
    ["GET api/Cosechas"] = 2,
    ["GET api/Cosechas/{id}"] = 3,
    ["GET api/Cosechas/lote/{loteId}"] = 4,
    ["GET api/Cosechas/biomasa-disponible"] = 5,

    // 14. Ventas (HU-11)
    ["POST api/Ventas/cotizar"] = 1,
    ["POST api/Ventas"] = 2,
    ["GET api/Ventas"] = 3,
    ["GET api/Ventas/{id}"] = 4,
    ["GET api/Ventas/folio/{folio}"] = 5,

    // 15. Comprobantes y Cierre Diario (HU-12)
    ["GET api/Ventas/{id}/comprobante"] = 1,
    ["GET api/Ventas/comprobante/por-folio"] = 2,
    ["POST api/Ventas/{id}/comprobante/reimprimir"] = 3,
    ["GET api/Ventas/cierre-diario"] = 4,
    ["POST api/Ventas/cierre-diario"] = 5,
    ["GET api/Ventas/cierres-diarios"] = 6,

    // 16. Rentabilidad
    ["POST api/Rentabilidad/generar"] = 1,
    ["GET api/Rentabilidad/lote/{loteId}"] = 2,
    ["GET api/Rentabilidad"] = 3,
    ["GET api/Rentabilidad/resumen-granja"] = 4,

    // 17. Dashboard
    ["GET api/Dashboard"] = 1,

    // 18. SistemaRespaldos
    ["GET api/SistemaRespaldos/estado-operativo"] = 1,
    ["POST api/SistemaRespaldos/respaldos/generar"] = 2,
    ["GET api/SistemaRespaldos/respaldos/historial"] = 3,
    ["GET api/SistemaRespaldos/respaldos/descargar/{id}"] = 4,
    ["POST api/SistemaRespaldos/sincronizar"] = 5
};

static string ResolverSeccionSwagger(Microsoft.AspNetCore.Mvc.ApiExplorer.ApiDescription api)
{
    var controllerName = api.ActionDescriptor.RouteValues.TryGetValue("controller", out var ctrl) ? ctrl ?? string.Empty : string.Empty;
    var ruta = api.RelativePath ?? string.Empty;

    if (controllerName.Equals("Ventas", StringComparison.OrdinalIgnoreCase) &&
        (ruta.Contains("comprobante", StringComparison.OrdinalIgnoreCase) ||
         ruta.Contains("cierre", StringComparison.OrdinalIgnoreCase)))
    {
        return "Comprobantes";
    }

    return controllerName;
}

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.TagActionsBy(api => new[] { ResolverSeccionSwagger(api) });

    options.OrderActionsBy(api =>
    {
        var seccion = ResolverSeccionSwagger(api);
        int ordenSeccion = !string.IsNullOrEmpty(seccion) && ordenSecciones.TryGetValue(seccion, out var pos) ? pos : 99;

        var claveEndpoint = $"{api.HttpMethod} {api.RelativePath}";
        int ordenAccion = ordenEndpoints.TryGetValue(claveEndpoint, out var accionPos) ? accionPos : 99;

        return $"{ordenSeccion:D2}_{ordenAccion:D2}_{api.RelativePath}_{api.HttpMethod}";
    });
});

// 3. Registro centralizado de Persistencia e Infraestructura (DbContext + Servicios)
builder.Services.RegistrarServiciosInfraestructura(builder.Configuration);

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

// 7. HU-15: Verificación de infraestructura local delegada a AquaSys.Infrastructure
app.Services.AsegurarInfraestructuraLocal();

app.Run();
