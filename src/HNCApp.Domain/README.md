# HNCApp.Domain

Reglas de negocio puras del sistema. No referencia EF Core, ASP.NET Core ni
Identity.

## Qué hace

- Define los roles del sistema y la política de gestión de usuarios.
- Modela el agregado de contacto con sus invariantes.
- Valida documentos, teléfonos y correos mediante objetos de valor.
- Define la matriz de permisos de contactos por rol y tipo.
- No conoce persistencia, HTTP, Cloudinary ni librerías de UI.

## Cómo lo hace

### Agregado `Contact`

`Contact` es la raíz del agregado. Su constructor es privado y solo se puede
crear mediante:

- `Contact.Create(...)`: valida todas las invariantes y registra la auditoría de
  creación.
- `Contact.Rehydrate(...)`: reconstruye un contacto persistido. Mantiene las
  validaciones de formato pero **no exige** teléfono ni correo, para no romper
  datos creados antes de esa regla.
- `Contact.Update(...)`: valida todo antes de mutar el agregado y registra al
  último editor.
- `Contact.ChangeType(...)`: cambia el tipo validando que sea un valor conocido.

### Objetos de valor

- `ContactDocument`: normaliza y valida DNI o Carnet de Extranjería.
- `PhoneNumber`: valida y guarda el teléfono en formato E.164.
- `EmailAddress`: valida, normaliza a minúsculas y compara sin duplicados.
- `ContactAudit`: usuario, nombre y fecha de creación o última edición.

### Políticas y errores

- `ContactAccessPolicy`: matriz de permisos de contactos.
- `UserAccessPolicy`: solo un administrador gestiona usuarios.
- `ContactValidationException`: datos inválidos del contacto.
- `ContactPolicyException`: operación no permitida para el rol.
- `UserPolicyException`: operación no permitida sobre usuarios.

### Usuarios y roles

- `UserRoles`: catálogo `Administrador`, `Supervisor`, `Empleado`.
- Cada usuario tiene exactamente un rol en la aplicación, aunque Identity
  soporte varios.
- La entidad `ApplicationUser` vive en Infrastructure porque ASP.NET Core
  Identity la exige; Domain conserva las constantes y reglas.

## Reglas de negocio

### Usuarios

- Solo `Administrador` puede listar, crear o desactivar usuarios.
- Un administrador no puede desactivarse a sí mismo.
- No se puede desactivar al último administrador activo.
- Un usuario desactivado no puede volver a iniciar sesión.
- Los usuarios no se eliminan físicamente.

### Contactos

| Rol | Ver | Crear | Editar | Eliminar | Cambiar tipo |
| --- | --- | --- | --- | --- | --- |
| Administrador | Sí | Cliente y proveedor | Cliente y proveedor | Cliente y proveedor | Sí |
| Supervisor | Sí | Cliente y proveedor | Cliente y proveedor | Cliente y proveedor | Sí |
| Empleado | Sí | Cliente | Cliente | Cliente | No |

- Nombres y apellidos son obligatorios, máximo 100 caracteres.
- Documento obligatorio:
  - DNI: exactamente 8 dígitos.
  - Carnet de Extranjería: 9 a 12 caracteres alfanuméricos, normalizado a
    mayúsculas.
  - La unicidad por tipo + número se valida en Application y en la base.
- Teléfonos y correos son opcionales por separado, pero el contacto debe tener
  al menos uno de los dos. Las entradas vacías se ignoran.
- Teléfonos E.164:
  - Perú: `+51` + 9 dígitos.
  - Otros países: código de 1 a 3 dígitos + número de 6 a 14 dígitos, máximo 15
    en total.
- Correos validados, normalizados a minúsculas y sin duplicados dentro del
  contacto.
- Foto opcional, representada como URL `http/https`.
- El borrado de contactos es físico.
- Auditoría:
  - `CreatedBy` (usuario y nombre al momento del alta) y `CreatedAt` no cambian.
  - Cada edición actualiza `UpdatedBy` y `UpdatedAt`.
  - Application asigna estos datos; el formulario no los envía.

## Limitaciones

- No implementa persistencia ni UI: solo reglas.
- No modela áreas, departamentos, sucursales ni jerarquías.
- No hay registro público, multi-tenant, SSO ni 2FA.
- La foto se modela como URL; la subida real vive en Application/Infrastructure.
- No hay búsqueda, paginación ni filtros de contactos.
- Los nombres aceptan cualquier texto no vacío de hasta 100 caracteres; no se
  restringen letras, números ni símbolos.
- La auditoría guarda solo creador y último editor, no un historial de cambios.
- La regla de canales no se aplica al reconstruir datos antiguos: un contacto
  legado puede no tener teléfono ni correo, pero no puede quedar así al
  editarlo.
- El formato de teléfono es una regla simplificada de E.164; la validación real
  por país vive en Application con `PhoneNumberService` y `libphonenumber`.

## Tests

`test/HNCApp.Domain.Tests` cubre documentos, teléfonos, correos, invariantes del
contacto, auditoría, rehidratación de legados y la matriz de permisos.

## Dependencias

Domain no referencia ningún otro proyecto de la solución.
