# HNCApp.Infrastructure

Persistencia e integración con ASP.NET Core Identity.

## Tecnología

- PostgreSQL 17.
- EF Core 10 con `Npgsql.EntityFrameworkCore.PostgreSQL`.
- ASP.NET Core Identity con claves `Guid`.
- Migraciones de EF Core.

## Archivos clave

- `Identity/ApplicationUser.cs`: usuario de Identity con nombre completo,
  estado y fechas.
- `Persistence/AppDbContext.cs`: `IdentityDbContext` sin entidades de área.
- `Persistence/Repositories/UserAccountStore.cs`: implementa `IUserAccountStore`.
- `Persistence/Seed/DbSeeder.cs`: migra la base y crea roles/usuarios de desarrollo.
- `Persistence/AppDbContextFactory.cs`: contexto para `dotnet ef`.
- `DependencyInjection.cs`: registra el contexto, el store y el seeder.

## Responsabilidad

Infrastructure traduce entre los contratos de Application y ASP.NET Core
Identity. Ahí viven:

- el hashing de contraseñas;
- las tablas y consultas de Identity;
- la rotación del security stamp;
- la persistencia en PostgreSQL;
- el seed de desarrollo.

Application no referencia `UserManager`, `RoleManager` ni EF Core.

## Decisiones de persistencia

- Identity es la única fuente de verdad para usuarios, roles y contraseñas.
- `ListAsync` carga todos los roles en una sola consulta, sin N+1.
- `DeactivateAsync` marca al usuario inactivo y rota el security stamp en una sola
  operación.
- El seed es idempotente y no reactiva usuarios desactivados.
- No existe tabla, columna ni relación de área.

## Base de datos

Connection string de desarrollo:

```text
Host=localhost;Port=5432;Database=hncapp;Username=hncapp;Password=hncapp_dev
```

Levantar PostgreSQL desde la raíz:

```powershell
docker compose up -d --wait
```

## Migraciones

```powershell
dotnet ef migrations add InitialCreate `
  -p src/HNCApp.Infrastructure -s src/HNCApp.Web `
  -o Persistence/Migrations
dotnet ef database update -p src/HNCApp.Infrastructure -s src/HNCApp.Web
```

En Development, `DbSeeder` aplica las migraciones automáticamente al iniciar
la app.

## Contraseñas

- `ChangePasswordAsync`: valida la contraseña actual y la cambia.
- `ResetPasswordAsync`: genera un token de reset y establece una contraseña
  nueva sin pedir la actual. Lo usa un administrador.
- Identity rota el security stamp en ambos casos, invalidando las sesiones abiertas
  del usuario.

## Seed

Credenciales de desarrollo:

| Email | Rol | Password |
| --- | --- | --- |
| `admin@hnc.local` | Administrador | `Admin123!` |
| `supervisor@hnc.local` | Supervisor | `Ventas123!` |
| `empleado@hnc.local` | Empleado | `Ventas123!` |
| `empleado2@hnc.local` | Empleado | `Ventas123!` |

Para restaurar la base:

```powershell
docker compose down -v
docker compose up -d --wait
```

## Limitaciones actuales

- No hay recuperación de contraseña por email; solo reset administrativo o cambio
  propio.
- No hay tabla de auditoría de cambios.
- El seed solo debe usarse en desarrollo.
- `AppDbContextFactory` usa una connection string de desarrollo por defecto;
  se puede sobreescribir con `ConnectionStrings__Default`.
- Los tests de Infrastructure usan EF Core InMemory; no cubren PostgreSQL real.

## Tests

`test/HNCApp.Infrastructure.Tests` prueba `UserAccountStore` con Identity y EF
Core InMemory:

- creación de usuarios y asignación de rol;
- emails duplicados y roles inválidos;
- listado con roles;
- cambio y reset de contraseña;
- desactivación y rotación del security stamp;
- conteo de administradores activos.
