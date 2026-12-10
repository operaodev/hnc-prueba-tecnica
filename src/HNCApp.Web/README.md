# HNCApp.Web

Host Blazor Server, login, autorización y páginas del sistema interno.

## Páginas

- `/login`: login anónimo, SSR estático.
- `/access-denied`: aviso de permisos insuficientes.
- `/`: inicio autenticado; muestra nombre, email y rol.
- `/account/password`: cambio de contraseña del usuario autenticado.
- `/admin/users`: gestión de usuarios, solo política `AdministratorOnly`.

## Autenticación

- ASP.NET Core Identity con cookies.
- `SignInManager.PasswordSignInAsync` con `isPersistent: true`.
- Cookie de 30 días deslizantes: se renueva mientras el usuario use la aplicación.
- Claves de Data Protection en `App_Data/keys` para sobrevivir reinicios.
- Logout por `POST /logout` con validación de antiforgery.

El login es **SSR estático** (sin `@rendermode InteractiveServer`) porque necesita `HttpContext`
y `SignInManager` para escribir la cookie. No convertirlo en interactivo sin rediseñar ese flujo.

## Componentes compartidos

- `Components/Shared/AlertMessage.razor`: mensajes de éxito y error.
- `Components/Shared/PasswordInput.razor`: input de contraseña con icono para
  formularios interactivos.
- `Components/Shared/PasswordFields.razor`: campos de contraseña y confirmación, con
  generación automática.
- `wwwroot/js/password-toggle.js`: toggle de contraseña para el login SSR.
- `Security/PasswordGenerator.cs`: genera una contraseña aleatoria que cumple la
  política de Identity.

## Generación de contraseñas

Los formularios de creación, reset administrativo y cambio propio tienen el botón
**Generar contraseña**. Al usarlo:

- se completa la contraseña y su confirmación;
- se oculta el campo de confirmación;
- la contraseña generada se muestra para que pueda copiarse.

Si el usuario edita manualmente la contraseña, vuelve a aparecer el campo de
confirmación.

## Autorización

- Política `AdministratorOnly`: `RequireRole("Administrador")`.
- `AuthorizeRouteView` redirige a `/login` o `/access-denied`.
- La página de usuarios tiene la política, pero `UserManagementService` vuelve a validar el rol.
- El menú “Usuarios” se muestra solo a administradores.

## Sesión y desactivación

- `SecurityStampValidatorOptions.ValidationInterval` = 30 segundos.
- `RevalidatingAuthenticationStateProvider` revisa cada 30 segundos que el usuario siga activo y
  que el security stamp coincida.
- Al desactivar un usuario, se rota el security stamp. La cookie deja de ser válida y un circuito
  Blazor abierto se redirige al login.
- Un usuario desactivado no puede volver a iniciar sesión.
- Al cambiar o resetear una contraseña, Identity rota el security stamp y también invalida las
  sesiones abiertas del usuario objetivo.
- En `/admin/users`, el administrador puede resetear la contraseña de otro usuario sin pedir la
  actual. La propia cuenta no muestra ese botón: se usa `/account/password`, donde el propietario
  debe informar su contraseña actual.

## Configuración

- `appsettings.Development.json` define la connection string y `Seed:Enabled = true`.
- `appsettings.json` deja el seed desactivado por defecto.
- PostgreSQL se levanta con `docker compose up -d --wait` desde la raíz.

## Ejecutar

Todo el stack con Docker:

```powershell
Copy-Item .env.example .env
# editar .env y definir POSTGRES_PASSWORD
docker compose up -d --build --wait
```

Para desarrollo local con hot reload:

```powershell
Copy-Item .env.example .env
docker compose up -d postgres
dotnet watch run --project src/HNCApp.Web
```

`.env` está ignorado por Git. No commitear credenciales reales.

URLs de `launchSettings.json`:

- HTTP: `http://localhost:5121`
- HTTPS: `https://localhost:7213`

## Tests

`HNCApp.Web.Tests` incluye componentes con bUnit y flujos completos con
Playwright:

```powershell
dotnet test test/HNCApp.Web.Tests/HNCApp.Web.Tests.csproj
```

Los E2E usan Edge (`channel: msedge`), requieren PostgreSQL y reutilizan la app
si ya está corriendo en `http://localhost:5121`. Si no está corriendo, el
fixture la inicia con `dotnet run` y la detiene al terminar.

## Verificación manual

1. Sin sesión, `/` y `/admin/users` redirigen a `/login`.
2. Login con `admin@hnc.local` / `Admin123!`.
3. `/admin/users` lista los cuatro usuarios del seed.
4. Crear un usuario con rol Empleado.
5. Cerrar sesión e iniciar con el usuario creado.
6. Confirmar que no puede entrar a `/admin/users`.
7. Volver como admin y desactivar al usuario.
8. Confirmar que su sesión se invalida en menos de 30 segundos y que el login falla.
9. Reiniciar la app y confirmar que la sesión del admin sigue activa y el seed no se duplica.
10. Como admin, resetear la contraseña de un usuario sin pedir la actual.
11. Como usuario, cambiar la contraseña propia informando la actual.

## Sin áreas

No hay selector, columna, claim ni política de área. El alcance es únicamente roles por usuario.
