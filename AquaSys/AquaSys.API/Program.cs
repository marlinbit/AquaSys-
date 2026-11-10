using System;
using AquaSys.Aplication.Interfaces;
using AquaSys.Infrastructure.Data;
using AquaSys.Infrastructure.Services;
using Microsoft.AspNetCore.Builder;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

var builder = WebApplication.CreateBuilder(args);

// 1. Inyección de controladores Web API
builder.Services.AddControllers();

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

app.Run();
