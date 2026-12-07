# 🐟 AquaSys — Sistema de Gestión Acuícola Integral

![.NET 10](https://img.shields.io/badge/.NET-10.0-512BD4?style=for-the-badge&logo=dotnet&logoColor=white)
![ASP.NET Core](https://img.shields.io/badge/ASP.NET%20Core-Web%20API-512BD4?style=for-the-badge&logo=dotnet&logoColor=white)
![EF Core](https://img.shields.io/badge/Entity%20Framework%20Core-10.0-68217A?style=for-the-badge)
![SQL Server](https://img.shields.io/badge/SQL%20Server-Express-CC2927?style=for-the-badge&logo=microsoftsqlserver&logoColor=white)
![Architecture](https://img.shields.io/badge/Architecture-Clean%20Architecture-009688?style=for-the-badge)
![Tests](https://img.shields.io/badge/MSTest-102%20Passed-2EA44F?style=for-the-badge)
![Swagger](https://img.shields.io/badge/OpenAPI-Swagger-85EA2D?style=for-the-badge&logo=swagger&logoColor=black)

**AquaSys** es una API REST desarrollada en **.NET 10** bajo **Clean Architecture** para la gestión operativa, biológica, sanitaria, comercial y financiera de **Granja Santana (Pescadería Santana)**, ubicada en Colonia Plaza Cacique, Neyba, Provincia Bahoruco, República Dominicana.

El sistema digitaliza el ciclo completo de producción intensiva de **Tilapia Roja** en 5 estanques circulares de geomembrana: desde la recepción y siembra de alevines, control de oxigenación, almacén y dosificación de alimento, aplicaciones sanitarias y muestreos biométricos, hasta la clasificación de cosecha, ventas por pesaje y modalidad, cálculo de rentabilidad neta, **Factor de Conversión Alimenticia (FCA)** y operación offline con respaldos.

---

## 🏛️ Arquitectura del Sistema (Clean Architecture)

El proyecto aplica estrictamente la **Regla de Dependencias** de Clean Architecture: las capas internas (`Domain` y `Aplication`) no tienen dependencias de Entity Framework Core, SQL Server ni HTTP.

```mermaid
flowchart TD
    API["AquaSys.API<br>(Controllers, Middleware, Swagger, Program.cs)"]
    INFRA["AquaSys.Infrastructure<br>(DbContext, Settings Fluent API, Repositories, Services)"]
    APP["CORE / AquaSys.Aplication<br>(Contracts/Services, Contracts/Persistence, DTOs, Result, Mappers)"]
    DOM["CORE / AquaSys.Domain<br>(Entities, ValueObjects, Enums, Domain Exceptions)"]
    TESTS["AquaSys.Tests<br>(102 Pruebas Unitarias MSTest)"]

    API --> APP
    API -.-> INFRA
    INFRA --> APP
    INFRA --> DOM
    APP --> DOM
    TESTS --> APP
    TESTS --> DOM
```

### Estructura de la Solución

```text
AquaSys/
├── AquaSys.slnx
├── CORE/
│   ├── AquaSys.Domain/                 # Dominio 100% puro (0 dependencias externas)
│   │   ├── Entities/                   # 20+ entidades del negocio acuícola
│   │   ├── ValueObjects/               # CodigoEstanqueVO, FolioComprobanteVO, TelefonoVO
│   │   ├── Enums/                      # EstadoEstanque, EstadoLote, ModalidadComercialVenta, TipoCosecha...
│   │   └── Exceptions/                 # Excepciones de dominio tipadas (RN-01 a RN-10) y MensajesDominio
│   └── AquaSys.Aplication/             # Capa de Aplicación (solo depende de Domain)
│       ├── Contracts/
│       │   ├── Persistence/            # IRepositorio<T>
│       │   └── Services/               # 13 contratos I*Service
│       ├── DTOs/                       # Contratos de entrada/salida validados
│       ├── Result/                     # Patrón Resultado / Resultado<T> (Railway-Oriented)
│       └── Utilities/Mappers/          # Extensiones de mapeo
├── AquaSys.Infrastructure/             # Persistencia, EF Core y Servicios
│   ├── Data/                           # AquaSysDbContext (ApplyConfigurationsFromAssembly + Seed)
│   ├── Settings/                       # 18 clases IEntityTypeConfiguration<T> (Fluent API + Índices)
│   ├── Repositories/                   # Repositorio<T> genérico con AsNoTracking()
│   ├── Service/                        # Implementaciones transaccionales y auditoría
│   ├── Migrations/                     # Migraciones Code-First de SQL Server
│   └── RegistroServiciosInfraestructura.cs
├── AquaSys.API/                        # Capa de Presentación (ASP.NET Core Web API)
│   ├── Controllers/                    # 16 controladores REST heredando BaseApiController
│   ├── Middleware/                     # ErrorMaskingMiddleware (enmascaramiento global)
│   ├── Extensions/                     # ResultadoApiExtensions
│   └── Program.cs                      # Composition Root limpio + Swagger ordenado por flujo
└── AquaSys.Tests/                      # Suite de 102 pruebas unitarias MSTest
    └── CORE/DOMAIN/                    # Pruebas por historia, reglas de negocio y Value Objects
```

### Patrones y Prácticas Aplicadas
* **EF Core Fluent API modular (`Settings/`):** 18 configuraciones independientes `IEntityTypeConfiguration<T>` con tipos SQL explícitos (`varchar(N)`, `decimal(12,2)`), integridad referencial (`DeleteBehavior.Restrict`) e índices únicos/compuestos (`HasIndex`).
* **Patrón Repositorio Genérico:** `Repositorio<T>` con `.AsNoTracking()` en consultas de lectura.
* **Patrón Result (`Resultado<T>`) + `BaseApiController`:** Respuestas HTTP homogéneas (`200`, `201`, `400`, `403`, `404`) con código semántico de regla de negocio (`RN-05`, `RN-06`, `RN-07`, `RN-08`, `RN-09`).
* **Transacciones Atómicas y Auditoría Inalterable (RNF-04 / RNF-06):** Todas las operaciones críticas ejecutan `BeginTransactionAsync()` y registran eventos en `BitacorasAuditoria`.
* **Enmascaramiento Global de Errores:** `ErrorMaskingMiddleware` evita exponer trazas técnicas o detalles internos de SQL al cliente.

---

## 🔄 Flujo Operativo y Módulos (Orden en Swagger)

Los **16 controladores** en Swagger están organizados en el orden cronológico real del ciclo de cultivo y comercialización:

| # | Controlador | Historia | Ruta Base | Responsabilidad Principal |
| :-: | :--- | :---: | :--- | :--- |
| 1 | `Auth` | HU-14 | `/api/Auth` | Inicio de sesión, control de intentos fallidos y bloqueo de cuenta. |
| 2 | `Usuarios` | HU-14 | `/api/Usuarios` | Gestión de usuarios, roles (Propietario, Crianza, Despacho) y desbloqueo. |
| 3 | `Estanques` | HU-01 | `/api/Estanques` | Monitoreo y cambio de estado de los 5 estanques (`Disponible`, `En cría`, `Mantenimiento`). |
| 4 | `Oxigenacion` | HU-05 | `/api/Oxigenacion` | Bitácora de chequeo de sopladores (*blowers*) y alertas rojas por falla de aireación. |
| 5 | `Siembras` | HU-02 | `/api/Siembras` | Recepción y siembra controlada de lotes de alevines con verificaciones previas. |
| 6 | `Almacen` | HU-09 | `/api/Almacen` | Registro, edición y anulación de compras de alimento (quintales) e insumos sanitarios. |
| 7 | `MonitoreoAlmacen` | HU-10 | `/api/almacen/monitoreo` | Existencias en tiempo real (qq y lb), semáforo de alertas preventivas y umbrales mínimos. |
| 8 | `Dosificacion` | HU-04 | `/api/Dosificacion` | Guía de ración diaria sugerida según la edad en días y etapa del lote. |
| 9 | `Alimentacion` | HU-03 | `/api/Alimentacion` | Registro diario de raciones (libras o vasito) con descuento automático en almacén. |
| 10 | `Sanidad` | HU-06 | `/api/Sanidad` | Aplicaciones sanitarias/desparasitantes en agua, descuento en almacén y costo al lote. |
| 11 | `Muestreos` | HU-07 | `/api/Muestreos` | Muestreo biométrico de peso promedio por estanque sin sacrificar peces. |
| 12 | `Cosechas` | HU-08 | `/api/Cosechas` | Clasificación de cosecha (biomasa comercial apta vs. rechazo), merma y cierre de ciclo. |
| 13 | `Ventas` | HU-11 / HU-12 | `/api/Ventas` | Cotización y venta por pesaje (`Viva` / `Procesada`), comprobantes, reimpresión y cierre diario. |
| 14 | `Rentabilidad` | HU-13 | `/api/Rentabilidad` | Consolidado gerencial de utilidad neta (RD$ y %), ROI y Factor de Conversión Alimenticia (FCA). |
| 15 | `Dashboard` | HU-14 | `/api/Dashboard` | Resumen ejecutivo de indicadores operativos y alertas activas. |
| 16 | `SistemaRespaldos` | HU-15 | `/api/SistemaRespaldos` | Operación local offline, cola de sincronización y respaldos comprimidos con hash de integridad. |

---

## 📸 Vista General de la API (Swagger UI)

![Swagger UI — Seguridad, Estanques y Oxigenación](docs/images/swagger-01-seguridad-estanques.png)

<details>
<summary><strong>Ver los 16 módulos completos en Swagger (flujo operativo paso a paso)</strong></summary>

<br>

**Siembras y Almacén (HU-02 / HU-09)**
![Swagger UI — Siembras y Almacén](docs/images/swagger-02-siembras-almacen.png)

**Monitoreo de Almacén, Dosificación y Alimentación (HU-10 / HU-04 / HU-03)**
![Swagger UI — Monitoreo y Dosificación](docs/images/swagger-03-monitoreo-dosificacion.png)

**Alimentación y Sanidad (HU-03 / HU-06)**
![Swagger UI — Alimentación y Sanidad](docs/images/swagger-04-alimentacion-sanidad.png)

**Muestreos Biométricos y Cosechas (HU-07 / HU-08)**
![Swagger UI — Muestreos y Cosechas](docs/images/swagger-05-muestreos-cosechas.png)

**Ventas, Comprobantes y Cierre Diario (HU-11 / HU-12)**
![Swagger UI — Ventas, Comprobantes y Cierre Diario](docs/images/swagger-06-ventas.png)

**Rentabilidad Neta / FCA, Dashboard y Respaldos Offline (HU-13 / HU-14 / HU-15)**
![Swagger UI — Rentabilidad, Dashboard y Respaldos](docs/images/swagger-07-rentabilidad-dashboard-respaldos.png)

</details>

---

## 📋 Reglas de Negocio Implementadas (`RN`)

| Regla | Descripción |
| :---: | :--- |
| **RN-01 / RN-02 / RN-03** | Estándar de siembra de **3,000 alevines** (alerta > 3,000; bloqueo físico > 10,000), verificación obligatoria de agua y oxígeno previo, y costo unitario entre **RD$5.00 y RD$8.00**. |
| **RN-04** | Cálculo automático de la etapa alimenticia (*Iniciador*, *Crecimiento*, *Engorde*) y ración sugerida según días transcurridos desde la siembra. |
| **RN-05** | Equivalencia exacta **`1 quintal = 100 libras`**, validación estricta de stock suficiente y alertas preventivas/críticas cuando el inventario cae por debajo del umbral mínimo. |
| **RN-06** | Prohibido registrar tratamientos sanitarios en estanques sin lote activo en cría o sin descripción clínica del síntoma observado. |
| **RN-07** | Talla comercial óptima de **0.50 lb a 1.25 lb**; ejemplares `< 0.50 lb` se clasifican como rechazo biológico. Las libras aptas habilitan el stock disponible para venta. |
| **RN-08** | Bandas tarifarias obligatorias: Tilapia **Viva** entre **RD$110.00 y RD$130.00/lb**; Tilapia **Procesada / Fresca** a **RD$170.00/lb** (tarifas fuera de banda requieren autorización del Propietario). Folio correlativo `VTA-YYYYMMDD-XXX`. |
| **RN-09** | Cálculo de **Utilidad Neta** (`Ingresos - [Alevines + Alimento + Sanidad]`) y **FCA** (`Libras de Alimento / Libras de Biomasa Cosechada`) con clasificación de eficiencia (`<= 1.50` Óptimo, `1.51–1.80` Aceptable, `> 1.80` Alerta). |
| **RN-10** | Control de acceso basado en roles (RBAC): módulos gerenciales como Rentabilidad (HU-13) y configuración de umbrales (HU-10) son exclusivos para **Propietario / Administrador** (`403 Forbidden` a otros roles). |

---

## 🛠️ Stack Tecnológico

* **Lenguaje y Runtime:** C# / .NET 10.0
* **Web API:** ASP.NET Core 10.0
* **ORM y Base de Datos:** Entity Framework Core 10.0.14 + Microsoft SQL Server Express (`AquaSysDB`)
* **Documentación Interactiva:** Swashbuckle / Swagger OpenAPI 10.3.1
* **Pruebas Unitarias:** MSTest 4.5.3 (**102 pruebas aprobadas**)
* **Control de Versiones:** Git & GitHub (GitHub Flow con ramas por Historia de Usuario y Pull Requests)

---

## 🚀 Instalación y Ejecución Local

### 1. Prerrequisitos
* [.NET 10 SDK](https://dotnet.microsoft.com/download)
* Microsoft SQL Server Express (instancia local `localhost\SQLEXPRESS`)
* Visual Studio 2022/2026 o VS Code

### 2. Clonar el repositorio
```powershell
git clone https://github.com/marlinbit/AquaSys-.git
cd AquaSys-\AquaSys
```

### 3. Configurar la cadena de conexión
Verifica `AquaSys.API/appsettings.json`:
```json
{
  "ConnectionStrings": {
    "AquaSysConnection": "Server=localhost\\SQLEXPRESS;Database=AquaSysDB;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=true;"
  }
}
```

### 4. Aplicar migraciones y crear la base de datos
Desde la terminal (o `Update-Database` en la Consola del Administrador de Paquetes de Visual Studio):
```powershell
dotnet ef database update --project AquaSys.Infrastructure --startup-project AquaSys.API
```
*(La migración inicial precarga automáticamente la configuración de Granja Santana, los 5 estanques `EST-01` a `EST-05`, el catálogo inicial de insumos, las pautas de dosificación y los usuarios base).*

### 5. Ejecutar la API y abrir Swagger
```powershell
dotnet run --project AquaSys.API/AquaSys.API.csproj
```
Abre tu navegador en:
* **HTTPS:** `https://localhost:7021`
* **HTTP:** `http://localhost:5026`

### 6. Ejecutar la suite de pruebas unitarias
```powershell
dotnet test AquaSys.Tests/AquaSys.Tests.csproj
```
Resultado esperado: `Passed! - Failed: 0, Passed: 102, Skipped: 0, Total: 102`.

---

## 👥 Equipo de Desarrollo y Créditos Académicos

* **Proyecto:** Proyecto Integrador II
* **Institución:** Universidad Católica Tecnológica de Barahona (**UCATEBA**)
* **Docente:** Prof. Kelvis Ferreras
* **Desarrolladores:**
  * **Naifer Alberto Rosado Pérez** ([@naiferrosado](https://github.com/naiferrosado))
  * **Marlin José Feliz Sena** ([@marlinbit](https://github.com/marlinbit))
