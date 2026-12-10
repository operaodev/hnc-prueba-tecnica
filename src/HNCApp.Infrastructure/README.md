# HNCApp.Infrastructure

Persistence e integración con ASP.NET Core Identity. Implementa la persistencia de
usuarios y de contactos de negocio.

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
- `Persistence/Entities/ContactRecord.cs`: tabla `Contacts` con sus hijos.
- `Persistence/Repositories/ContactRepository.cs`: implementa `IContactRepository`.
- `Storage/CloudinaryOptions.cs`: credenciales y carpeta de Cloudinary.
- `Storage/CloudinaryContactPhotoStorage.cs`: implementa `IContactPhotoStorage`.
- `Persistence/Seed/DbSeeder.cs`: migra la base y crea roles/usuarios de desarrollo.
- `Persistence/AppDbContextFactory.cs`: contexto para `dotnet ef`.
- `DependencyInjection.cs`: registra el contexto, los repositorios y el seeder.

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
- Contactos:
  - `Contacts` guarda los datos escalares; teléfonos y correos viven en
    `ContactPhones` y `ContactEmails` con clave compuesta `(ContactId, Value)`.
  - Índice único `(DocumentType, DocumentNumber)` a nivel de base de datos.
  - Borrado en cascada de teléfonos y correos al eliminar el contacto.
  - `ContactRepository` mapea entre las entidades EF y el agregado `Contact`,
    revalidando las invariantes al reconstruirlo.
  - Auditoría: `CreatedByUserId`, `CreatedByName` y `CreatedAt` no cambian; cada
    edición actualiza `UpdatedByUserId`, `UpdatedByName` y `UpdatedAt`.

## Fotos de contactos (Cloudinary)

- La subida usa el paquete `CloudinaryDotNet`.
- Configuración por variables de entorno:

```text
Cloudinary__CloudName=<cloud-name>
Cloudinary__ApiKey=<api-key>
Cloudinary__ApiSecret=<api-secret>
Cloudinary__Folder=hncapp/contacts
```

- La carpeta por defecto es `hncapp/contacts`.
- Cada foto recibe un `PublicId` aleatorio.
- Se aplica una transformación `800x800 / crop limit / quality auto`.
- Se devuelve siempre la URL segura (`https`).
- Si faltan credenciales, la app arranca igual; la subida falla con un error de
  configuración.
- La validación de tamaño/tipo vive en Application; Infrastructure solo sube.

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
dotnet ef migrations add AddContacts `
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

`test/HNCApp.Infrastructure.Tests` prueba la persistencia con EF Core InMemory:

`UserAccountStore`:

- creación de usuarios y asignación de rol;
- emails duplicados y roles inválidos;
- listado con roles;
- cambio y reset de contraseña;
- desactivación y rotación del security stamp;
- conteo de administradores activos.

`ContactRepository`:

- alta con teléfonos, correos y foto opcional;
- lectura por id y listado;
- detección de documento duplicado con exclusión del contacto actual;
- actualización de datos y reemplazo de teléfonos/correos;
- borrado y borrado idempotente.

`ContactService` contra el repositorio:

- administrador crea y lista clientes/proveedores;
- documento duplicado rechazado sobre datos persistidos;
- empleado edita y elimina clientes;
- empleado no puede editar proveedores.

`CloudinaryContactPhotoStorage`:

- error de configuración cuando faltan credenciales;
- parámetros enviados a Cloudinary: archivo, carpeta, public id y transformación;
- carpeta por defecto;
- error de Cloudinary y ausencia de URL segura.
