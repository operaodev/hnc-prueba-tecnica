# HNCApp.Infrastructure

Implementa la persistencia, las integraciones externas y la lectura de planillas:
ASP.NET Core Identity, EF Core sobre PostgreSQL, Cloudinary y CSV/XLSX.

## Qué hace

- Persiste usuarios, roles y contraseñas con ASP.NET Core Identity.
- Persiste contactos, teléfonos, correos y auditoría con EF Core.
- Aplica las migraciones y el seed de desarrollo.
- Sube fotos de contactos a Cloudinary.
- Lee planillas CSV y XLSX para la importación de contactos.
- Traduce entre los contratos de Application y las tecnologías concretas.
- Registra el `DbContext`, los repositorios, el storage y el seeder en DI.

## Cómo lo hace

### Identity

- `Identity/ApplicationUser.cs`: usuario de Identity con nombre completo, estado
  activo, fecha de creación y fecha de desactivación.
- `Persistence/Repositories/UserAccountStore.cs` implementa
  `IUserAccountStore`:
  - crea usuarios con rol y limpia el usuario si el rol es inválido;
  - desactiva y rota el security stamp en una sola operación;
  - cambia o resetea contraseñas usando tokens de Identity;
  - cuenta administradores activos;
  - lista usuarios con todos sus roles en una sola consulta, sin N+1.
- Identity es la única fuente de verdad para usuarios, roles y contraseñas.
- El hashing, la validación de contraseñas y la rotación del security stamp
  quedan dentro de Identity.

### Contactos

- Entidades:
  - `ContactRecord` → tabla `Contacts`;
  - `ContactPhoneRecord` → `ContactPhones`;
  - `ContactEmailRecord` → `ContactEmails`.
- Teléfonos y correos usan clave compuesta `(ContactId, Value)` y se eliminan en
  cascada con el contacto.
- Índice único `(DocumentType, DocumentNumber)` a nivel de base de datos.
- `ContactRepository`:
  - carga hijos con `Include` y `AsNoTracking` para lectura;
  - reemplaza teléfonos y correos al actualizar;
  - verifica documentos duplicados con exclusión opcional del contacto actual;
  - reconstruye el agregado con `Contact.Rehydrate`, que no exige canales para
    no romper datos anteriores a esa regla;
  - conserva la auditoría de creación y actualiza la de edición.
- Las migraciones aplicadas son `InitialCreate`, `AddContacts` y
  `AddContactAudit`.

### Cloudinary

- `Storage/CloudinaryOptions.cs`: `CloudName`, `ApiKey`, `ApiSecret`, `Folder`.
- `Storage/CloudinaryContactPhotoStorage.cs`:
  - valida credenciales al subir (no al arrancar);
  - genera un `PublicId` aleatorio por foto;
  - aplica `800x800 / crop limit / quality auto`;
  - devuelve la URL segura (`https`);
  - traduce errores de Cloudinary a `InvalidOperationException`.
- La validación de tamaño, tipo y MIME vive en Application; Infrastructure solo
  transporta el archivo.
- Configuración por variables de entorno:

```text
Cloudinary__CloudName=<cloud-name>
Cloudinary__ApiKey=<api-key>
Cloudinary__ApiSecret=<api-secret>
Cloudinary__Folder=hncapp/contacts
```

### Importación de planillas

- `Import/ContactImportReader.cs` implementa `IContactImportReader`.
- CSV con `CsvHelper`: detecta delimitador `,`, `;` o tabulación, soporta campos
  entre comillas y BOM UTF-8.
- XLSX con `ClosedXML`: lee la primera hoja y comienza en la fila 2.
- Los encabezados se comparan sin distinguir mayúsculas, tildes, espacios ni
  guiones.
- Columnas requeridas: `Nombres`, `Apellidos`, `TipoDocumento`,
  `NumeroDocumento`, `Telefonos`, `Correos` y `Tipo`; `FotoUrl` es opcional.
- Las celdas vacías se devuelven como `null`; el número de fila conserva el
  original de la planilla.
- Si falta una columna obligatoria lanza `InvalidOperationException` con el
  detalle; un formato no soportado lanza `NotSupportedException`.
- No lee Google Sheets directamente.

### Composición

- `DependencyInjection.AddInfrastructure` registra:
  - `AppDbContext` con Npgsql;
  - `IUserAccountStore`, `IContactRepository`, `IContactPhotoStorage` e
    `IContactImportReader`;
  - `CloudinaryOptions` y `DbSeeder`.
- `AppDbContextFactory` permite ejecutar `dotnet ef` sin arrancar Web.

## Base de datos y migraciones

Connection string de desarrollo:

```text
Host=localhost;Port=5432;Database=hncapp;Username=hncapp;Password=hncapp_dev
```

```powershell
dotnet ef migrations add <Nombre> `
  -p src/HNCApp.Infrastructure -s src/HNCApp.Web `
  -o Persistence/Migrations
dotnet ef database update -p src/HNCApp.Infrastructure -s src/HNCApp.Web
```

En Development, `DbSeeder` aplica las migraciones al iniciar la app.

## Seed de desarrollo

| Email | Rol | Password |
| --- | --- | --- |
| `admin@hnc.local` | Administrador | `Admin123!` |
| `supervisor@hnc.local` | Supervisor | `Ventas123!` |
| `empleado@hnc.local` | Empleado | `Ventas123!` |
| `empleado2@hnc.local` | Empleado | `Ventas123!` |

El seed es idempotente y no reactiva usuarios desactivados.

## Tests

`test/HNCApp.Infrastructure.Tests` usa EF Core InMemory y doubles:

- `UserAccountStore`: alta con rol, duplicados, listado, contraseñas,
  desactivación y conteo de administradores.
- `ContactRepository`: alta con hijos, lectura, listado, documento duplicado,
  actualización, borrado y auditoría.
- `ContactService` contra el repositorio: flujos de permisos y persistencia.
- `CloudinaryContactPhotoStorage`: credenciales faltantes, parámetros enviados,
  carpeta por defecto y errores de Cloudinary.
- `ContactImportReader`: CSV con tildes/alias/delimitadores, valores entre
  comillas, Excel, encabezados faltantes y las planillas de `docs/import-samples`.
- Integración real de Cloudinary, marcada con `Category=Cloudinary`; se omite si
  no hay credenciales en el entorno.

## Limitaciones

- Los tests automatizados usan EF Core InMemory; el índice único y las FK solo se
  comprueban contra PostgreSQL real de forma manual o con la migración aplicada.
- Las migraciones se aplican al arrancar la aplicación, con seed activo o no. El
  seed solo agrega datos de desarrollo.
- No se elimina la foto anterior en Cloudinary al reemplazarla o borrar el
  contacto.
- No hay historial de auditoría ni tabla de cambios; solo creador y último
  editor.
- No hay tokens de concurrencia optimista ni reintentos de conexión.
- No hay soft delete de contactos: el borrado es físico.
- No hay unicidad global de teléfonos ni correos; solo dentro del contacto.
- No hay búsqueda full-text ni índices para filtros avanzados.
- Las claves de Data Protection viven en `App_Data/keys`; sin un disco
  persistente en Render se pierden al redeploy.
- El seed solo debe usarse en desarrollo.
- No hay recuperación de contraseña por email.
- La importación solo soporta `.csv` y `.xlsx`; `.xls` y Google Sheets directo
  quedan pendientes.
- La lectura de planillas no persiste contactos; eso queda en Application/Web.

## Dependencias

Infrastructure referencia Application y Domain. Implementa sus contratos; no
referencia Web.
