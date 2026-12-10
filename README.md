# HNCApp

Aplicación interna de gestión de usuarios y contactos de negocio para personal de
la empresa. No tiene registro público: los usuarios los crea un administrador.

## Stack

- .NET 10.
- Blazor Server.
- ASP.NET Core Identity.
- PostgreSQL 17 + EF Core 10.
- xUnit.

## Alcance actual

Dominios modelados:

- **Usuarios/Roles**: administración de cuentas internas.
- **Contactos**: clientes y proveedores, con documentos, teléfonos, correos y foto
  opcional.

Roles del sistema:

- Administrador
- Supervisor
- Empleado

Solo el rol Administrador puede listar, crear y desactivar usuarios. Para contactos,
Administrador y Supervisor tienen CRUD completo; Empleado administra clientes y solo
lee proveedores.

La persistencia de contactos está implementada en Infrastructure (EF Core +
PostgreSQL) y las pantallas Blazor ya permiten listar, crear, editar y eliminar
contactos, incluida la subida opcional de fotos a Cloudinary. Cada contacto
guarda quién lo creó, quién lo actualizó por última vez y las fechas
correspondientes.

## Inicio rápido

### Opción A: todo en Docker

Crear el archivo de entorno local a partir del ejemplo y ajustar la contraseña:

```powershell
Copy-Item .env.example .env
# editar .env, como mínimo POSTGRES_PASSWORD
```

`.env` está ignorado por Git; no commitear credenciales reales.

```powershell
docker compose up -d --build --wait
```

Abrir `http://localhost:5121`.

### Opción B: desarrollo local con hot reload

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

En Development, la aplicación aplica las migraciones y ejecuta el seed
automáticamente. No ejecutes la app local y el contenedor `web` al mismo tiempo:
ambos usan el puerto `5121`.

## Credenciales de desarrollo

| Email | Rol | Password |
| --- | --- | --- |
| `admin@hnc.local` | Administrador | `Admin123!` |
| `supervisor@hnc.local` | Supervisor | `Ventas123!` |
| `empleado@hnc.local` | Empleado | `Ventas123!` |
| `empleado2@hnc.local` | Empleado | `Ventas123!` |

## Estructura

- `src/HNCApp.Domain`: roles, contactos y reglas puras.
- `src/HNCApp.Application`: casos de uso y contratos de usuarios/contactos.
- `src/HNCApp.Infrastructure`: Identity, EF Core, PostgreSQL y seed.
- `src/HNCApp.Web`: login Blazor, autorización y páginas.
- `test/HNCApp.Domain.Tests`: pruebas de reglas de dominio.
- `test/HNCApp.Application.Tests`: pruebas de casos de uso.
- `test/HNCApp.Infrastructure.Tests`: pruebas de persistencia con EF InMemory.
- `test/HNCApp.Web.Tests`: componentes Blazor con bUnit y flujos completos con Playwright.

Cada capa tiene su propio `README.md` con detalle.

## Deploy en Render

Render no ejecuta `docker-compose.yml`. Ese archivo es para desarrollo local o
para un servidor con Docker: construye la imagen `web` desde el Dockerfile y
levanta PostgreSQL como otro servicio.

En Render se crean dos recursos separados:

- un **Web Service** Docker que usa el `Dockerfile`;
- una base **PostgreSQL** administrada por Render.

La conexión entre ambos se configura con `ConnectionStrings__Default`.

Configuración del servicio Docker:

- **Root Directory**: dejar vacío / `.` (raíz del repositorio).
- **Dockerfile Path**: `src/HNCApp.Web/Dockerfile`.
- **Docker Build Context**: raíz del repositorio (`.`) si el dashboard lo pide.

No pongas `src/HNCApp.Web` como Root Directory: el Dockerfile necesita copiar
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
- Las fotos de contactos se suben a Cloudinary; sin `Cloudinary__*` configurado
  el alta/edición de contactos funciona, pero la subida de fotos falla con un
  error de configuración.
- El puerto lo inyecta Render en `PORT`; el contenedor lo usa automáticamente.
- Render entrega la URL de PostgreSQL en formato URI; para Npgsql usá la forma
  `Host=...;Port=...;Database=...;Username=...;Password=...`.
- Para conservar sesiones entre deploys, montá un disco persistente en
  `/app/App_Data/keys` o usá otro almacenamiento para Data Protection.

## CI

El workflow `.github/workflows/ci.yml` corre en:

- `pull_request` hacia `main`;
- `push` a `main`;
- ejecución manual.

Hace restore, build, tests de dominio/Application/Infrastructure/componentes y
tests E2E con PostgreSQL y Chromium.

Para que un merge **no se pueda completar** si falla CI, configurá el ruleset de
`main` así:

- Require a pull request before merging.
- **Require status checks to pass**: seleccioná el check `Build and test` del
  workflow `CI` (GitHub puede mostrarlo como `CI / Build and test`).
- Require branches to be up to date before merging: activado.
- Require deployments to succeed: **desactivado**; no hay environments de
  deploy, los tests corren en el job de CI.

El check aparece en la lista después de que el workflow corra al menos una vez
sobre un PR. El texto “commits must first be pushed to another ref where the
checks pass” es el comportamiento esperado: los checks corren en la rama del PR
antes del merge.

Un workflow disparado por `push` a `main` corre **después** del merge y no puede
cancelarlo retroactivamente. El bloqueo real ocurre en el PR mediante el
required status check.

## Base de datos

La connection string de desarrollo está en
`src/HNCApp.Web/appsettings.Development.json`. Si el puerto `5432` está ocupado, cambiá el mapeo
en `docker-compose.yml` y la cadena de conexión.

Para reiniciar la base y volver al seed:

```powershell
docker compose down -v
docker compose up -d --wait
```

## Migraciones

```powershell
dotnet ef migrations add InitialCreate -p src/HNCApp.Infrastructure -s src/HNCApp.Web -o Persistence/Migrations
dotnet ef database update -p src/HNCApp.Infrastructure -s src/HNCApp.Web
```
