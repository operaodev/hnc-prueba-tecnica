# HNCApp.Web.Tests

Tests de la capa Web: componentes Blazor con bUnit y flujos completos con
Playwright para .NET.

## Requisitos

- PostgreSQL levantado: `docker compose up -d --wait`.
- Web compilada: `dotnet build HNCApp.slnx`.
- Edge instalado (se usa el canal `msedge`; no descarga Chromium).

## Ejecutar

```powershell
dotnet test test/HNCApp.Web.Tests/HNCApp.Web.Tests.csproj
```

El fixture:

- reutiliza la app si ya responde en `http://localhost:5121`;
- si no está corriendo, inicia `dotnet run --project src/HNCApp.Web`;
- lanza Edge headless;
- detiene la app solo si la inició el propio fixture.

Los tests crean usuarios únicos en la base de desarrollo y los desactivan al
terminar. No ejecutarlos contra una base con datos reales.

## Cobertura

- Login inválido y redirección de anónimo.
- Mostrar/ocultar contraseña.
- Creación de usuario con contraseña generada.
- Acceso denegado a `/admin/users` para no administradores.
- Desactivación y bloqueo de login.
- Reset administrativo de contraseña.
- Cambio de contraseña propio con contraseña actual.
- Acciones de la cuenta propia ocultas en la tabla de administración.
