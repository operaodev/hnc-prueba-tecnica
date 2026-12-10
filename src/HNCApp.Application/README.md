# HNCApp.Application

Capa de casos de uso de usuarios y contactos. Orquesta reglas de dominio y
contratos de persistencia sin depender de EF Core, ASP.NET Core ni Identity.

## Responsabilidad

- Aplicar las políticas de usuario antes de acceder a infraestructura.
- Validar los datos de entrada.
- Traducir entre los modelos de la UI y los contratos de persistencia.
- Devolver DTOs simples para la capa Web.

## Casos de uso

- `ListUsersAsync`: lista usuarios. Solo administrador.
- `CreateUserAsync`: crea un usuario con un rol válido. Solo administrador.
- `DeactivateUserAsync`: desactiva un usuario. Solo administrador.
- `ChangePasswordAsync`: cambia la contraseña propia o resetea la de otro usuario.
- Impide que un administrador se desactive a sí mismo.
- Impide desactivar al último administrador activo.
- `ListContactsAsync` / `GetContactByIdAsync`: consulta de contactos.
- `CreateContactAsync`: crea un contacto validando documento; teléfonos y correos son opcionales.
- `UpdateContactAsync`: edita contacto; los empleados solo pueden editar clientes.
- `DeleteContactAsync`: elimina físicamente; los empleados solo pueden eliminar clientes.
- `UploadPhotoAsync`: valida y sube una foto de contacto; devuelve la URL para
  pasarla a `CreateContactAsync` o `UpdateContactAsync`.

## Contratos

- `Abstractions/ICurrentUser.cs`: obtiene el actor autenticado.
- `Abstractions/IUserAccountStore.cs`: persistencia de usuarios.
- `Abstractions/IContactRepository.cs`: persistencia de contactos.
- `Abstractions/IContactPhotoStorage.cs`: almacenamiento de fotos de contactos.
- `Users/Models/*` y `Contacts/Models/*`: DTOs de entrada y salida.

Application no conoce `UserManager`, `SignInManager` ni `HttpContext`. Esas
dependencias viven en Infrastructure y Web.

## Flujo de creación

1. Obtener el actor con `ICurrentUser`.
2. Ejecutar `UserAccessPolicy.EnsureCanManageUsers`.
3. Validar nombre, email, rol y contraseña.
4. Delegar en `IUserAccountStore.CreateAsync`.

Identity valida duplicados y reglas de contraseña. Application no repite esa verificación.

## Flujo de cambio de contraseña

1. Obtener el actor con `ICurrentUser`.
2. Determinar el usuario objetivo: el indicado o el actor actual.
3. Si el objetivo es otro usuario, exigir rol `Administrador`.
4. Si el objetivo es el actor, exigir la contraseña actual.
5. Delegar en `ChangePasswordAsync` o `ResetPasswordAsync` del store.

Identity rota el security stamp al cambiar o resetear la contraseña, por lo
que las sesiones abiertas del usuario objetivo quedan invalidadas.

## Modelos

- `CurrentUserInfo`: id, nombre completo, email y roles del actor.
- `CreateUserRequest`: datos del formulario de creación.
- `NewUserAccount`: datos que recibe el store.
- `CreateUserResult`: resultado de Identity traducido a Application.
- `ChangePasswordRequest`: usuario objetivo, contraseña actual opcional y nueva.
- `ChangePasswordResult`: resultado del cambio o reset.
- `UserAccount`: usuario que devuelve el store.
- `UserListItem`: usuario que consume la UI.

## Reglas

- Solo `Administrador` gestiona usuarios.
- Un administrador puede resetear la contraseña de otro usuario sin pedir la actual.
- El propietario siempre debe informar su contraseña actual para cambiarla.
- Un usuario no administrador no puede resetear la contraseña de otro.
- Cada usuario tiene exactamente un rol.
- Un usuario desactivado no se elimina físicamente.
- La autorización se valida en Application, no solo en la página.

## Contactos

- `ContactService` aplica `ContactAccessPolicy` antes de cada operación.
- Teléfonos y correos son opcionales por separado, pero se exige al menos uno de
  los dos; las entradas vacías se ignoran.
- Unicidad de documento por tipo + número, excluyendo el contacto actual al editar.
- Empleado: CRUD completo de clientes; proveedores solo lectura.
- Solo `Administrador` y `Supervisor` pueden cambiar el tipo de contacto.
- La persistencia se implementa en `Infrastructure` y la UI en `Web`.
- `ContactPhotoService` valida la foto antes de subirla:
  - máximo 5 MB;
  - JPEG, PNG o WebP;
  - el tipo MIME debe coincidir con la extensión.
- La URL devuelta por `IContactPhotoStorage` es la que se guarda en `PhotoUrl`.
- No se elimina la foto anterior en el almacenamiento; se guarda solo la URL.
- `CreateContactAsync` registra `CreatedBy` con el usuario actual y `CreatedAt`;
  `UpdateContactAsync` registra `UpdatedBy` y `UpdatedAt`.
- `ContactListItem` y `ContactDetails` exponen los nombres y fechas de auditoría.

## Roles

`Administrador`, `Supervisor` y `Empleado`. El empleado administra clientes y
solo lee proveedores.

## Sin áreas

No se modelan áreas, departamentos ni sucursales. No agregar filtros ni
entidades de área sin un pedido explícito.

## Tests

`test/HNCApp.Application.Tests` cubre los casos de uso de usuarios, contactos y
subida de fotos con fakes, sin base de datos.

## Fuera de alcance

- Recuperación de contraseña por email.
- Reactivación de usuarios.
- Permisos por recurso.
- Auditoría detallada.
