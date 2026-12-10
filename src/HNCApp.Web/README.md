# HNCApp.Web

Host Blazor Server, login, autorización y páginas del sistema interno.

## Páginas

- `/login`: login anónimo, SSR estático.
- `/access-denied`: aviso de permisos insuficientes.
- `/`: inicio autenticado; muestra nombre, email y rol.
- `/account/password`: cambio de contraseña del usuario autenticado.
- `/admin/users`: gestión de usuarios, solo política `AdministratorOnly`.
- `/contacts`: listado de clientes y proveedores.
- `/contacts/new`: alta de contacto.
- `/contacts/{id}`: vista de detalle de solo lectura.
- `/contacts/{id}/edit`: edición de contacto.
- Las páginas de contactos son interactivas; el empleado solo ve acciones sobre clientes.
- En el detalle, cada teléfono se muestra como texto y al costado tiene un ícono de
  WhatsApp que abre `https://wa.me/{número}` en una pestaña nueva.
- Un clic en la fila abre el detalle de solo lectura; para modificar hay que usar el
  botón “Editar”. Los botones de la fila no disparan la navegación.
- Teléfonos: cada fila tiene un selector con todos los países (Perú primero) usando
  `libphonenumber-csharp`. Se escribe el número local, se valida según el país y se
  guarda en formato E.164 (`+51...`, `+1...`, etc.). Los nombres de país provienen de
  `System.Globalization`.
- El listado muestra quién creó y quién actualizó por última vez, con fecha y hora.
- La edición muestra un panel de auditoría de solo lectura.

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
- `Components/Shared/ContactAvatar.razor`: foto del contacto o iniciales.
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
- El menú “Contactos” se muestra a todos los usuarios autenticados.
- En contactos, la UI oculta acciones según `ContactAccessPolicy` y `ContactService`
  vuelve a validar el rol: el empleado administra clientes y solo lee proveedores.
- Solo Administrador y Supervisor ven el selector para cambiar el tipo de contacto.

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

## Fotos de contactos

- La foto es opcional y se sube a Cloudinary desde el formulario de contacto.
- Al seleccionar un archivo se muestra la vista previa; la subida ocurre recién
  al crear o guardar el contacto.
- Se aceptan JPEG, PNG y WebP de hasta 5 MB.
- `ContactPhotoService` valida el archivo; `CloudinaryContactPhotoStorage` lo sube y
  devuelve la URL segura que se guarda en el contacto.
- La URL no se muestra al usuario; solo la foto y el botón para quitarla.
- Credenciales por variables de entorno: `Cloudinary__CloudName`,
  `Cloudinary__ApiKey`, `Cloudinary__ApiSecret` y `Cloudinary__Folder`.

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
Playwright. Los tests de contactos cubren listado, alta/edición, borrado,
avatar y restricciones por rol.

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
12. Como admin, crear un cliente y un proveedor en `/contacts`.
13. Como empleado, confirmar que puede crear/editar/eliminar clientes y que los
    proveedores aparecen como “Solo lectura”.
14. Seleccionar una foto JPEG/PNG/WebP, confirmar la vista previa y guardar para
    verificar que se sube y queda asociada al contacto.

## Sin áreas

No hay selector, columna, claim ni política de área. El alcance es únicamente roles por usuario.
