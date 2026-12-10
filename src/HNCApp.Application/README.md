# HNCApp.Application

Capa de casos de uso de usuarios y contactos. Orquesta reglas de dominio y
contratos de persistencia sin depender de EF Core, ASP.NET Core ni Identity.

## Qué hace

- Ejecuta los casos de uso de usuarios internos y contactos.
- Aplica las políticas de autorización antes de tocar infraestructura.
- Valida datos de entrada y reglas que cruzan agregados.
- Valida y delega la subida de fotos de contactos.
- Normaliza teléfonos por país con `libphonenumber-csharp`.
- Orquesta la importación: analiza, valida y persiste filas revisadas.
- Traduce entre modelos de UI, dominio y contratos de persistencia.
- Devuelve DTOs simples para Web.

## Cómo lo hace

- `UserManagementService` coordina el alta, listado, desactivación y cambio de
  contraseña contra `IUserAccountStore`.
- `AuthenticationService` resuelve la cuenta activa que puede iniciar sesión;
  la cookie y `SignInManager` quedan en Web.
- `ContactService` coordina el CRUD contra `IContactRepository`, aplica
  `ContactAccessPolicy` y registra la auditoría con el usuario actual.
- `ContactPhotoService` valida el archivo contra `IContactPhotoStorage`.
- `PhoneNumberService` mantiene el catálogo de países y normaliza a E.164.
- `ContactImportService` lee, valida y agrega las filas importadas.
- `PasswordPolicy` y `PasswordGenerator` comparten la política de Identity.
- `ICurrentUser` entrega el actor autenticado; los servicios lo consultan antes
  de cada operación.
- La unicidad de documento se verifica en Application antes de guardar,
  excluyendo el contacto actual al editar.
- Las contraseñas se delegan a Identity a través de `IUserAccountStore`;
  Application no conoce `UserManager`, `SignInManager` ni `HttpContext`.

## Casos de uso

### Usuarios

- `ListUsersAsync`: lista usuarios. Solo administrador.
- `CreateUserAsync`: crea un usuario con un rol válido. Solo administrador.
- `DeactivateUserAsync`: desactiva un usuario. Solo administrador.
- `ChangePasswordAsync`: cambia la contraseña propia o resetea la de otro usuario.
- `FindActiveByEmailAsync`: resuelve la cuenta activa para el login.
- Impide que un administrador se desactive a sí mismo.
- Impide desactivar al último administrador activo.

### Contactos

- `ListContactsAsync` / `GetContactByIdAsync`: consulta de contactos.
- `CreateContactAsync`: valida el documento y crea el contacto con auditoría.
- `UpdateContactAsync`: edita el contacto; los empleados solo pueden editar
  clientes.
- `DeleteContactAsync`: elimina físicamente; los empleados solo pueden eliminar
  clientes.
- `UploadPhotoAsync`: valida y sube una foto; devuelve la URL para pasarla a
  `CreateContactAsync` o `UpdateContactAsync`.
- `ImportContactsAsync`: lee un CSV o Excel mediante `IContactImportReader` y
  devuelve una lista de filas validadas, marcando las incompletas con sus errores.
- `PreviewFileAsync`: valida tamaño y extensión y devuelve la vista previa.
- `AddAsync`: agrega una fila válida, subiendo su foto si tiene una.
- `AddAllAsync`: agrega todas las filas válidas y reporta los errores por fila.

## Contratos

- `Abstractions/ICurrentUser.cs`: actor autenticado.
- `Abstractions/IUserAccountStore.cs`: persistencia de usuarios.
- `Abstractions/IContactRepository.cs`: persistencia de contactos.
- `Abstractions/IContactPhotoStorage.cs`: almacenamiento de fotos.
- `Abstractions/IContactImportReader.cs`: lee filas crudas desde CSV/Excel.
- `Abstractions/IContactRepository.ExistsByDocumentAsync`: unicidad de documento.
- `Users/Models/*` y `Contacts/Models/*`: DTOs de entrada y salida.

## Flujos clave

### Crear contacto

1. Obtener el actor con `ICurrentUser`.
2. Ejecutar `ContactAccessPolicy.EnsureCanCreate` según el tipo.
3. Validar el documento con `ContactDocument`.
4. Verificar que el documento no exista.
5. Crear el agregado con `CreatedBy` = actor y `CreatedAt` = ahora.
6. Guardar en `IContactRepository`.

### Editar contacto

1. Obtener el contacto existente.
2. Ejecutar `ContactAccessPolicy.EnsureCanEdit` con el tipo actual y el
   solicitado.
3. Validar documento y unicidad excluyendo el contacto actual.
4. Ejecutar `Contact.Update` con `UpdatedBy` = actor y `UpdatedAt` = ahora.
5. Si cambia el tipo, exigir `EnsureCanChangeType`.
6. Guardar.

### Subir foto

1. Obtener el actor y exigir permiso para crear clientes.
2. Validar tamaño (máximo 5 MB), extensión y MIME (JPEG/PNG/WebP).
3. Delegar en `IContactPhotoStorage`.
4. Devolver la URL segura; la persistencia del contacto la usa como `PhotoUrl`.

## Importación de contactos

`ContactImportService.ImportAsync(stream, format)` recibe:

- `ContactImportFormat.Csv` o `ContactImportFormat.Excel`;
- un `Stream` con el archivo;
- un `IContactImportReader` que traduce el archivo a `ContactImportRawRow`.

Devuelve `IReadOnlyList<ContactImportRow>` con:

- `RowNumber`, nombres y apellidos;
- `DocumentType`, `DocumentNumber`;
- `Phones` y `Emails` normalizados;
- `Type`;
- `Status`: `Valid` o `Incomplete`;
- `Errors`: lista de mensajes por fila.

Para la edición en memoria, `PreviewAsync` devuelve `ContactImportPreviewRow`
con la fila cruda y la validada, y `ValidateAsync` vuelve a validar una lista de
filas editadas sin leer el archivo de nuevo.

`PreviewFileAsync(stream, fileName, length)` valida el tamaño máximo (10 MB) y
elige el formato por la extensión (`.csv` o `.xlsx`). `TryGetFormat` y
`EnsureFileIsAllowed` exponen esas reglas para que la UI no las duplique.

`ContactExistsAsync(DocumentType, documentNumber)` y
`ContactExistsAsync(ContactDocument)` permiten al frontend verificar si un
documento ya existe en la base antes de agregar una fila. `ValidateAsync` usa el
mismo método al revalidar las filas editadas.

`AddAsync(row, photo)` sube la foto con `ContactPhotoService` y crea el contacto
con `ContactService`. `AddAllAsync(items)` recorre las filas válidas, agrega las
que puede y devuelve `ContactImportAddResult` con los números de fila agregados
y los errores por fila.

La validación reutiliza `ContactDocument`, `PhoneNumber` y `EmailAddress` del
dominio. Si una fila no cumple, queda `Incomplete` pero conserva los valores
válidos que se pudieron normalizar.

- El documento se verifica contra `IContactRepository` por tipo + número; si ya
  existe en la base, la fila queda incompleta.
- Los documentos repetidos dentro del mismo archivo también marcan la fila como
  incompleta.
- `TipoDocumento` y `Tipo` aceptan mayúsculas, minúsculas, con tilde o sin tilde
  (`Carnet de Extranjería`, `Carnet de Extranjeria`, `DNI`, `ce`, `Cliente`,
  `proveedor`, etc.).
- Los nombres y apellidos se conservan tal como vienen (con o sin tilde).

Columnas crudas esperadas:

```text
Nombres | Apellidos | TipoDocumento | NumeroDocumento | Telefonos | Correos | Tipo
```

- Varios teléfonos o correos se separan con `;`, `|` o `,`.
- `TipoDocumento`: `DNI`, `CE` o `Carnet de Extranjería`.
- `Tipo`: `Cliente` o `Proveedor`.
- Las filas completamente vacías se omiten.

El caso de uso analiza y valida, y también persiste cuando se lo pide: `AddAsync`
y `AddAllAsync` crean los contactos con `ContactService`. La foto se adjunta por
fila como archivo y se sube con `ContactPhotoService` al agregar.

## Reglas

- Solo `Administrador` gestiona usuarios.
- Un administrador puede resetear la contraseña de otro sin pedir la actual.
- El propietario siempre informa su contraseña actual para cambiarla.
- Un usuario desactivado no se elimina físicamente.
- La autorización se valida en Application, no solo en la página.
- Empleado: CRUD de clientes; proveedores solo lectura.
- Solo `Administrador` y `Supervisor` cambian el tipo de contacto.
- Teléfonos y correos son opcionales por separado, pero se exige al menos uno;
  las entradas vacías se ignoran.
- La URL de foto se guarda tal cual la devuelve el storage.

## Limitaciones

- No hay Unit of Work ni transacciones que abarquen varios agregados; cada
  operación del repositorio persiste por su cuenta.
- No hay búsqueda, paginación, filtros ni ordenamiento configurable.
- No se elimina la foto anterior en Cloudinary al reemplazarla o borrar el
  contacto; solo se guarda la URL.
- Si la subida de foto funciona y el alta/edición falla después (por ejemplo,
  documento duplicado), la imagen queda en Cloudinary sin referencia.
- No hay historial de auditoría: solo creador y último editor.
- No hay recuperación de contraseña por email ni reactivación de usuarios.
- No hay permisos por recurso ni tokens de concurrencia optimista.
- No hay reintentos ni idempotencia para la subida de fotos.
- La importación soporta CSV y XLSX; la lectura directa de Google Sheets queda
  pendiente.
- La importación persiste con `ContactService`; no hay transacción que abarque
  todas las filas.
- La verificación de documento existente hace una consulta por fila; no hay
  versión batch optimizada.
- No hay paginación ni límite de filas en la importación.

## Tests

`test/HNCApp.Application.Tests` cubre los casos de uso con repositorios,
almacenamiento y usuario fake, sin base de datos.

## Dependencias

Application referencia Domain y define contratos que Infrastructure implementa.
No referencia Infrastructure ni Web. Usa `libphonenumber-csharp` para normalizar
teléfonos por país.
