# HNCApp.Application

Capa de casos de uso del sistema de usuarios. Orquesta reglas de dominio y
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
- Impide que un administrador se desactive a sí mismo.
- Impide desactivar al último administrador activo.

## Contratos

- `Abstractions/ICurrentUser.cs`: obtiene el actor autenticado.
- `Abstractions/IUserAccountStore.cs`: persistencia de usuarios.
- `Users/Models/*`: DTOs de entrada y salida.

Application no conoce `UserManager`, `SignInManager` ni `HttpContext`. Esas
dependencias viven en Infrastructure y Web.

## Flujo de creación

1. Obtener el actor con `ICurrentUser`.
2. Ejecutar `UserAccessPolicy.EnsureCanManageUsers`.
3. Validar nombre, email, rol y contraseña.
4. Delegar en `IUserAccountStore.CreateAsync`.

Identity valida duplicados y reglas de contraseña. Application no repite esa verificación.

## Modelos

- `CurrentUserInfo`: id, nombre completo, email y roles del actor.
- `CreateUserRequest`: datos del formulario de creación.
- `NewUserAccount`: datos que recibe el store.
- `CreateUserResult`: resultado de Identity traducido a Application.
- `UserAccount`: usuario que devuelve el store.
- `UserListItem`: usuario que consume la UI.

## Reglas

- Solo `Administrador` gestiona usuarios.
- Cada usuario tiene exactamente un rol.
- Un usuario desactivado no se elimina físicamente.
- La autorización se valida en Application, no solo en la página.

## Roles

`Administrador`, `Supervisor` y `Empleado` (acceso básico de solo lectura).

## Sin áreas

No se modelan áreas, departamentos ni sucursales. No agregar filtros ni
entidades de área sin un pedido explícito.

## Tests

`test/HNCApp.Tests` cubre las reglas de autorización y los casos de
creación/desactivación con fakes, sin base de datos.

## Fuera de alcance

- Cambio o reseteo de contraseña.
- Reactivación de usuarios.
- Permisos por recurso.
- Auditoría detallada.
