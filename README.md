# HNCApp

Aplicación web interna para una empresa pequeña. La usan trabajadores de la
empresa y no tiene registro público: las cuentas las crea un administrador.

El sistema cubre dos necesidades:

- administración de usuarios internos y roles;
- gestión de contactos de negocio (clientes y proveedores), con documentos,
  teléfonos, correos, foto y auditoría.

## Demo

La aplicación ya está desplegada en Render para probarla:

**<https://hnc-prueba-tecnica.onrender.com>**

Si el servicio estuvo inactivo, la primera carga puede demorar por el arranque
del contenedor. Las credenciales de desarrollo están más abajo; en un entorno
real se deben cambiar.

## Stack

| Área | Tecnología |
| --- | --- |
| Runtime | .NET 10 |
| UI | Blazor Server: SSR estático para login, componentes interactivos para el resto |
| Autenticación | ASP.NET Core Identity con cookies, roles y security stamp |
| Persistencia | PostgreSQL 17 + EF Core 10 (`Npgsql.EntityFrameworkCore.PostgreSQL`) |
| Fotos | Cloudinary (`CloudinaryDotNet`) |
| Teléfonos | `libphonenumber-csharp` + `System.Globalization` |
| Planillas | `CsvHelper` (CSV) + `ClosedXML` (XLSX) |
| Tests | xUnit, bUnit y Playwright |
| Entorno local | Docker Compose |

## Funcionalidades principales

- Login con cookie persistente y cierre de sesión con antiforgery.
- Roles `Administrador`, `Supervisor` y `Empleado`.
- Alta, listado, desactivación y reseteo de contraseña de usuarios.
- Cambio de contraseña propio con validación de la contraseña actual.
- CRUD de contactos con reglas de negocio por rol.
- Documentos DNI y Carnet de Extranjería únicos por tipo + número.
- Teléfonos validados por país y guardados en E.164.
- Correos validados y normalizados.
- Foto opcional con preview y subida a Cloudinary al guardar.
- Auditoría del creador y del último editor, con fechas.
- Detalle de contacto de solo lectura y enlace directo a WhatsApp.
- Análisis de planillas CSV/XLSX con corrección en filas y alta individual o masiva.
- Sesiones invalidadas al desactivar un usuario o cambiar su contraseña.

## Módulos

### Usuarios y roles

- Solo `Administrador` puede listar, crear y desactivar usuarios.
- Cada usuario tiene exactamente un rol.
- La desactivación es lógica: no se eliminan usuarios.
- Se protege al último administrador activo y al administrador actual.

### Contactos

- `Administrador` y `Supervisor`: CRUD completo de clientes y proveedores.
- `Empleado`: CRUD de clientes; proveedores solo lectura.
- Solo `Administrador` y `Supervisor` pueden cambiar el tipo de contacto.
- Un contacto debe tener al menos un teléfono o un correo.
- El documento es único por tipo + número.

### Fotos de contactos

- Foto opcional.
- Se aceptan JPEG, PNG y WebP de hasta 5 MB.
- El archivo se valida y se sube a Cloudinary recién al guardar el contacto.
- Se guarda solo la URL segura en la base de datos.

### Auditoría de contactos

- Se registra quién creó el contacto y cuándo.
- Cada edición registra quién fue el último editor y cuándo.
- El formulario nunca envía estos campos: los asigna Application.

### Importación de contactos

- Botón “Importar contactos” para Administrador y Supervisor.
- Analiza archivos `.csv` y `.xlsx` de hasta 10 MB.
- Muestra una tabla con las filas completas e incompletas y sus errores.
- Cada fila se puede corregir en memoria y su estado se actualiza al cambiar un
  campo; no se guarda en la base.
- Verifica el documento único contra los contactos existentes y los documentos
  repetidos dentro del archivo.
- **Agregar** guarda un contacto y lo quita de la lista; **Agregar todos** guarda
  los completos y deja los incompletos.
- La foto se adjunta por fila como archivo, no por URL.
- Las filas de datos se numeran desde 1.
- Planillas de prueba: [`docs/import-samples`](docs/import-samples/README.md).

## Arquitectura

La dirección de dependencias es de una sola vía:

```text
Web -> Infrastructure -> Application -> Domain
```

| Capa | Responsabilidad | Documentación |
| --- | --- | --- |
| Domain | Reglas y validaciones puras de usuarios y contactos. | [`src/HNCApp.Domain/README.md`](src/HNCApp.Domain/README.md) |
| Application | Casos de uso, autorización, DTOs y contratos de persistencia. | [`src/HNCApp.Application/README.md`](src/HNCApp.Application/README.md) |
| Infrastructure | Identity, EF Core/PostgreSQL, Cloudinary, migraciones y seed. | [`src/HNCApp.Infrastructure/README.md`](src/HNCApp.Infrastructure/README.md) |
| Web | Blazor Server, login, autorización de páginas y experiencia de usuario. | [`src/HNCApp.Web/README.md`](src/HNCApp.Web/README.md) |

Domain y Application no referencian EF Core, ASP.NET Core ni Identity.
Web e Infrastructure no contienen reglas de negocio.

## Diagrama de arquitectura

El diagrama final de capas e integraciones está en la raíz del repositorio:

[`hncapp-architecture.html`](hncapp-architecture.html)

Es un HTML autónomo: abrirlo directo en el navegador, sin servidor.

```powershell
Start-Process ./hncapp-architecture.html
```

Incluye temas claro/oscuro, zoom y exportación. Muestra el flujo
Usuario → Web → Application → Domain, la autenticación con Identity, la
implementación de puertos en Infrastructure y las integraciones con PostgreSQL y
Cloudinary.

La skill Archify **no se versiona** en el repositorio: queda instalada en el
harness local del agente. Lo único versionado es el HTML final. Si hace falta
instalarla en otra máquina:

```powershell
npx skills add tt-a1i/archify -y
```

### Actualizar el diagrama con nuevas funcionalidades

Cuando una funcionalidad cambie capas, componentes o integraciones:

1. Pedirle a un agente que actualice el diagrama leyendo el código actual. El
   agente crea un `candidate.json` temporal (no se versiona) con:
   - componentes y conexiones;
   - etiquetas y sublabels;
   - referencias `sources` a archivo y líneas reales;
   - `meta.repository.revision` con el SHA del commit base.
2. Generar el HTML con la skill instalada en el harness:

```powershell
node .agents/skills/archify/bin/archify.mjs finalize architecture `
  <candidate.json> `
  hncapp-architecture.html `
  --repo-root . --quality showcase
```

3. Revisar el HTML en el navegador. Si hay cruces o textos ilegibles, ajustar el
   candidate y regenerar.
4. Commitear **solo** `hncapp-architecture.html` junto con la funcionalidad.

No editar el HTML a mano. No se versionan el candidate, los receipts, las
capturas ni la skill.

## Estructura del repositorio

```text
src/HNCApp.Domain          reglas puras
src/HNCApp.Application     casos de uso y contratos
src/HNCApp.Infrastructure  persistencia, Identity y Cloudinary
src/HNCApp.Web             host Blazor Server y páginas
test/HNCApp.*.Tests        tests por capa y E2E
```

## Inicio rápido

### Todo en Docker

```powershell
Copy-Item .env.example .env
# editar .env, como mínimo POSTGRES_PASSWORD y las claves de Cloudinary
docker compose up -d --build --wait
```

Abrir `http://localhost:5121`.

`.env` está ignorado por Git; no commitear credenciales reales.

### Desarrollo local con hot reload

```powershell
Copy-Item .env.example .env
# editar .env
docker compose up -d postgres
dotnet build HNCApp.slnx
dotnet test HNCApp.slnx
dotnet watch run --project src/HNCApp.Web
```

Abrir `http://localhost:5121` o `https://localhost:7213`. Si usás HTTPS por
primera vez:

```powershell
dotnet dev-certs https --trust
```

En Development la aplicación aplica las migraciones y ejecuta el seed. No
ejecutes la app local y el contenedor `web` al mismo tiempo: ambos usan el
puerto `5121`.

## Credenciales de desarrollo

| Email | Rol | Password |
| --- | --- | --- |
| `admin@hnc.local` | Administrador | `Admin123!` |
| `supervisor@hnc.local` | Supervisor | `Ventas123!` |
| `empleado@hnc.local` | Empleado | `Ventas123!` |
| `empleado2@hnc.local` | Empleado | `Ventas123!` |

El seed es idempotente y no reactiva usuarios desactivados. Solo debe usarse en
desarrollo.

## Tests

```powershell
dotnet test HNCApp.slnx
```

| Proyecto | Alcance |
| --- | --- |
| `test/HNCApp.Domain.Tests` | Reglas de usuarios, contactos, documentos, teléfonos, correos y permisos. |
| `test/HNCApp.Application.Tests` | Casos de uso con repositorios y almacenamiento fake. |
| `test/HNCApp.Infrastructure.Tests` | Identity, EF Core InMemory, repositorio de contactos y storage de Cloudinary. |
| `test/HNCApp.Web.Tests` | Componentes con bUnit y flujos E2E con Playwright. |

Los E2E requieren PostgreSQL y un navegador (Edge por defecto o Chromium en CI).
El fixture reutiliza la app si ya está corriendo en `http://localhost:5121`.

## Deploy en Render

Render no ejecuta `docker-compose.yml`. Ese archivo es para desarrollo local o
para un servidor con Docker: construye la imagen `web` desde el Dockerfile y
levanta PostgreSQL como otro servicio.

En Render se crean dos recursos separados:

- un **Web Service** Docker que usa el `Dockerfile`;
- una base **PostgreSQL** administrada por Render.

Configuración del servicio Docker:

- **Root Directory**: vacío o `.` (raíz del repositorio).
- **Dockerfile Path**: `src/HNCApp.Web/Dockerfile`.
- **Docker Build Context**: raíz del repositorio (`.`) si el dashboard lo pide.

No pongas `src/HNCApp.Web` como Root Directory: el Dockerfile copia
`src/HNCApp.Web`, `src/HNCApp.Application`, etc. desde la raíz.

Variables de entorno mínimas:

```text
ASPNETCORE_ENVIRONMENT=Production
ASPNETCORE_FORWARDEDHEADERS_ENABLED=true
ConnectionStrings__Default=Host=<host-interno>;Port=5432;Database=<db>;Username=<user>;Password=<password>
Cloudinary__CloudName=<cloud-name>
Cloudinary__ApiKey=<api-key>
Cloudinary__ApiSecret=<api-secret>
Cloudinary__Folder=hncapp/contacts
Seed__Enabled=true
```

- `Seed__Enabled=true` crea los usuarios de prueba en el primer deploy. Pasalo a
  `false` cuando ya existan.
- Sin `Cloudinary__*`, la app arranca y los contactos funcionan, pero la subida
  de fotos falla con un error de configuración.
- Render inyecta `PORT`; el contenedor escucha en `0.0.0.0:$PORT` con `8080`
  como fallback para Compose.
- La URL de PostgreSQL de Render viene como URI; para Npgsql usá el formato
  `Host=...;Port=...;Database=...;Username=...;Password=...`.
- Para conservar sesiones entre deploys, montá un disco persistente en
  `/app/App_Data/keys`.

## CI

El workflow `.github/workflows/ci.yml` corre en:

- `pull_request` hacia `main`;
- `push` a `main`;
- ejecución manual.

Hace restore, build, tests de dominio/Application/Infrastructure/componentes y
tests E2E con PostgreSQL y Chromium.

Para bloquear merges con CI en rojo, el ruleset de `main` debe tener:

- Require a pull request before merging.
- **Require status checks to pass**: check `Build and test` del workflow `CI`
  (puede mostrarse como `CI / Build and test`).
- Require branches to be up to date before merging.
- Require deployments to succeed: **desactivado**.

Un workflow disparado por `push` a `main` corre después del merge y no puede
cancelarlo. El bloqueo real ocurre en el PR mediante el required status check.

## Base de datos y migraciones

La connection string de desarrollo está en
`src/HNCApp.Web/appsettings.Development.json`. Si el puerto `5432` está ocupado,
cambiá el mapeo en `docker-compose.yml` y la cadena de conexión.

```powershell
dotnet ef migrations add <Nombre> -p src/HNCApp.Infrastructure -s src/HNCApp.Web -o Persistence/Migrations
dotnet ef database update -p src/HNCApp.Infrastructure -s src/HNCApp.Web
```

Para reiniciar la base y volver al seed:

```powershell
docker compose down -v
docker compose up -d --wait
```

## Documentación

- [Domain](src/HNCApp.Domain/README.md)
- [Application](src/HNCApp.Application/README.md)
- [Infrastructure](src/HNCApp.Infrastructure/README.md)
- [Web](src/HNCApp.Web/README.md)
- [Planillas de importación](docs/import-samples/README.md)
- [AGENTS.md](AGENTS.md): convenciones para agentes y mantenimiento.
