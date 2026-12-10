# HNCApp.Application

Capa de casos de uso de usuarios y contactos. Orquesta reglas de dominio y
contratos de persistencia sin depender de EF Core, ASP.NET Core ni Identity.

## Qué hace

- Ejecuta los casos de uso de usuarios internos y contactos.
- Aplica las políticas de autorización antes de tocar infraestructura.
- Valida datos de entrada y reglas que cruzan agregados.
- Valida y delega la subida de fotos de contactos.
- Traduce entre modelos de UI, dominio y contratos de persistencia.
- Devuelve DTOs simples para Web.

## Cómo lo hace

- `UserManagementService` coordina el alta, listado, desactivación y cambio de
  contraseña contra `IUserAccountStore`.
- `ContactService` coordina el CRUD contra `IContactRepository`, aplica
  `ContactAccessPolicy` y registra la auditoría con el usuario actual.
- `ContactPhotoService` valida el archivo contra `IContactPhotoStorage`.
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

## Contratos

- `Abstractions/ICurrentUser.cs`: actor autenticado.
- `Abstractions/IUserAccountStore.cs`: persistencia de usuarios.
- `Abstractions/IContactRepository.cs`: persistencia de contactos.
- `Abstractions/IContactPhotoStorage.cs`: almacenamiento de fotos.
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

## Tests

`test/HNCApp.Application.Tests` cubre los casos de uso con repositorios,
almacenamiento y usuario fake, sin base de datos.

## Dependencias

Application referencia Domain y define contratos que Infrastructure implementa.
No referencia Infrastructure ni Web.
