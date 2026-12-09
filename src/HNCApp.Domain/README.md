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

El único dominio modelado es **Usuarios/Roles**:

- `Users/UserRoles.cs`: catálogo de roles del sistema.
- `Users/UserAccessPolicy.cs`: regla de que solo un administrador gestiona usuarios.
- `Users/UserPolicyException.cs`: violaciones de políticas de usuario.

## Roles

| Rol | Propósito |
| --- | --- |
| `Administrador` | Gestiona usuarios y configuración del sistema. |
| `Supervisor` | Tendrá permisos para crear y eliminar recursos de negocio. |
| `Empleado` | Acceso básico de solo lectura. |

Cada usuario tiene exactamente un rol asignado por la aplicación, aunque el esquema de Identity
soporte varios.

Los permisos de `Supervisor` y `Empleado` sobre recursos de negocio quedan definidos a nivel de
rol, pero todavía no hay recursos sobre los que aplicarlos. Hoy la única autorización implementada
es la de gestión de usuarios.

## Reglas principales

- Solo un usuario con rol `Administrador` puede listar, crear o desactivar usuarios.
- Un administrador no puede desactivar su propia cuenta.
- No se puede desactivar al último administrador activo.
- Un usuario desactivado no puede volver a iniciar sesión.
- Los usuarios no se eliminan físicamente: se desactivan para conservar el historial.

La regla de autorización se aplica en `UserManagementService` y se prueba en
`test/HNCApp.Domain.Tests`.

## Decisiones de diseño

- **No se modela Área, departamento, sucursal ni jerarquía organizacional.** La empresa es
  pequeña y el alcance se limita a roles por usuario.
- Los roles son del sistema, no de un sector comercial.
- La entidad de persistencia de Identity (`ApplicationUser`) vive en Infrastructure porque
  ASP.NET Core Identity la exige. Domain conserva las constantes y reglas que no dependen de
  infraestructura.
- Se prioriza un diseño simple y mantenible antes que una arquitectura preparada para escenarios
  que la empresa no tiene.

## Fuera de alcance por ahora

- Áreas, departamentos, sucursales o jerarquías.
- Registro público de usuarios.
- Multi-tenant.
- SSO, 2FA y recuperación automática de contraseña.
- Permisos granulares por recurso.

## Dependencias

Domain no referencia ningún otro proyecto de la solución.
