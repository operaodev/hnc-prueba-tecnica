# HNCApp.Domain

Reglas de negocio puras del sistema. No referencia EF Core, ASP.NET Core ni Identity.

## Contexto de la aplicación

HNCApp es una aplicación **interna** para una **empresa pequeña**, usada por sus trabajadores.
No es una aplicación pública y no tiene registro de usuarios: las cuentas las crea un
administrador.

El objetivo es resolver necesidades básicas de gestión sin introducir complejidad que la empresa
todavía no necesita. Por eso el modelo se mantiene deliberadamente simple: usuarios, roles y
reglas de acceso claras.

## Alcance actual

Dominios modelados:

### Usuarios/Roles

- `Users/UserRoles.cs`: catálogo de roles del sistema.
- `Users/UserAccessPolicy.cs`: regla de que solo un administrador gestiona usuarios.
- `Users/UserPolicyException.cs`: violaciones de políticas de usuario.

### Contactos

- `Contacts/Contact.cs`: agregado raíz de contacto.
- `Contacts/ContactDocument.cs`: DNI o Carnet de Extranjería validado.
- `Contacts/PhoneNumber.cs`: teléfono en formato E.164.
- `Contacts/EmailAddress.cs`: correo validado y normalizado.
- `Contacts/ContactAccessPolicy.cs`: permisos por rol y tipo de contacto.
- `Contacts/ContactType.cs`: cliente o proveedor.
- `Contacts/DocumentType.cs`: DNI o Carnet de Extranjería.
- `Contacts/ContactValidationException.cs`: datos inválidos.
- `Contacts/ContactPolicyException.cs`: permisos insuficientes.

## Roles

| Rol | Propósito |
| --- | --- |
| `Administrador` | Gestiona usuarios y tiene CRUD completo de contactos. |
| `Supervisor` | Tiene CRUD completo de clientes y proveedores. |
| `Empleado` | CRUD completo de clientes; proveedores solo lectura. |

Cada usuario tiene exactamente un rol asignado por la aplicación, aunque el esquema de Identity
soporte varios.

## Reglas principales

- Solo un usuario con rol `Administrador` puede listar, crear o desactivar usuarios.
- Un administrador no puede desactivar su propia cuenta.
- No se puede desactivar al último administrador activo.
- Un usuario desactivado no puede volver a iniciar sesión.
- Los usuarios no se eliminan físicamente: se desactivan para conservar el historial.

La regla de autorización se aplica en `UserManagementService` y se prueba en
`test/HNCApp.Domain.Tests`.

## Reglas de Contactos

- `Administrador` y `Supervisor`: CRUD completo de clientes y proveedores.
- `Empleado`: CRUD completo de clientes; proveedores solo lectura.
- Solo `Administrador` y `Supervisor` pueden cambiar el tipo de un contacto.
- Nombres y apellidos son obligatorios, máximo 100 caracteres.
- Documento obligatorio:
  - DNI: exactamente 8 dígitos.
  - Carnet de Extranjería: 9 a 12 caracteres alfanuméricos, normalizado a mayúsculas.
  - Unicidad por tipo + número, validada en Application.
- Teléfonos y correos son opcionales por separado, pero el contacto debe tener
  al menos uno de los dos. Las filas vacías se ignoran.
- La regla se aplica al crear y editar. Al reconstruir contactos ya guardados se
  permite que no tengan ninguno, para no romper datos anteriores a la regla.
- Teléfonos E.164:
  - Perú: `+51` + 9 dígitos.
  - Otros países: código de 1-3 dígitos + número de 6-14 dígitos, máximo 15 en total.
- Correos validados, normalizados a minúsculas y sin duplicados dentro del contacto.
- Foto opcional, representada como URL `http/https`.
- El borrado de contactos es físico.
- Auditoría: `CreatedBy` (usuario y nombre al momento del alta) y `CreatedAt`;
  cada edición actualiza `UpdatedBy` y `UpdatedAt`. Los datos de auditoría los
  asigna Application, no el formulario.

## Decisiones de diseño

- **No se modela Área, departamento, sucursal ni jerarquía organizacional.** La empresa es
  pequeña y el alcance se limita a roles por usuario.
- Los roles son del sistema, no de un sector comercial.
- La entidad de persistencia de Identity (`ApplicationUser`) vive en Infrastructure porque
  ASP.NET Core Identity la exige. Domain conserva las constantes y reglas que no dependen de
  infraestructura.
- Se prioriza un diseño simple y mantenible antes que una arquitectura preparada para escenarios
  que la empresa no tiene.
- La persistencia de contactos vive en Infrastructure y la UI en Web.

## Fuera de alcance por ahora

- Áreas, departamentos, sucursales o jerarquías.
- Registro público de usuarios.
- Multi-tenant.
- SSO, 2FA y recuperación automática de contraseña.
- Carga binaria de fotos; solo se modela la URL.
- Búsqueda, paginación y filtros avanzados de contactos.

## Dependencias

Domain no referencia ningún otro proyecto de la solución.
