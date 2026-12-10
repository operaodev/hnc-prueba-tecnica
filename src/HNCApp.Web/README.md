# HNCApp.Web

Host Blazor Server del sistema interno: login, autorización, administración de
usuarios y gestión de contactos.

## Qué hace

- Hospeda la aplicación Blazor Server y las páginas del sistema.
- Implementa el login y el cierre de sesión con cookies de Identity.
- Redirige a login o acceso denegado según el estado de autenticación.
- Ofrece la administración de usuarios al rol `Administrador`.
- Ofrece listado, detalle, alta, edición y eliminación de contactos.
- Muestra y sube fotos de contactos a Cloudinary.
- Valida y normaliza teléfonos por país y arma enlaces de WhatsApp.
- Revisa planillas CSV/XLSX y muestra las filas listas y las que necesitan revisión.

## Cómo lo hace

### Modos de render

- El login es **SSR estático**, sin `@rendermode`, porque necesita `HttpContext`
  y `SignInManager` para escribir la cookie.
- Usuarios y contactos son **interactivos** (`InteractiveServer`) para usar
  servicios, JS de confirmación y carga de archivos.
- No convertir el login en interactivo sin rediseñar el flujo de cookies.

### Autenticación y sesión

- ASP.NET Core Identity con `SignInManager.PasswordSignInAsync`.
- Cookie de 30 días deslizantes.
- `SecurityStampValidatorOptions.ValidationInterval` y
  `RevalidatingAuthenticationStateProvider` revalidan cada 30 segundos.
- Desactivar un usuario o cambiar su contraseña rota el security stamp e
  invalida sus sesiones abiertas.
- Claves de Data Protection en `App_Data/keys`.
- Logout por `POST /logout` con validación de antiforgery.

### Autorización

- Política `AdministratorOnly` para `/admin/users`.
- El menú “Usuarios” se muestra solo a administradores.
- El menú “Contactos” se muestra a todos los usuarios autenticados.
- La UI oculta acciones según `ContactAccessPolicy`, pero los servicios de
  Application vuelven a validar el rol.
- Empleado: administra clientes y solo lee proveedores.
- Solo Administrador y Supervisor ven el selector de tipo de contacto.

### Contactos

- `/contacts`: directorio con foto o iniciales, documento, tipo, auditoría y
  acciones.
- Un clic en la fila abre `/contacts/{id}` en modo lectura.
- Los botones Editar y Eliminar de la fila detienen la propagación del clic.
- `/contacts/{id}`: detalle de solo lectura con documento, teléfonos, correos,
  auditoría y enlace de WhatsApp por teléfono.
- `/contacts/new` y `/contacts/{id}/edit`: formulario interactivo.
- El formulario valida nombres, apellidos y documento antes de llamar al
  servicio; muestra errores de dominio sin persistir.
- Eliminar pide confirmación con el `confirm` del navegador.

### Importación

- El botón “Importar contactos” aparece en `/contacts` para Administrador y
  Supervisor.
- `/contacts/import` usa la política `ContactsManager`.
- Acepta `.csv` y `.xlsx` de hasta 10 MB.
- Muestra el total, las filas completas y las incompletas.
- Cada fila se puede editar en memoria: nombres, apellidos, documento, teléfonos,
  correos, tipo y foto.
- Al cambiar un campo se revalida la fila y se actualiza su estado y sus errores
  sin volver a subir el archivo.
- La revalidación usa `ContactImportService.ValidateAsync`, que a su vez consulta
  `ContactExistsAsync` para marcar documentos ya existentes.
- **Agregar** llama a `ContactImportService.AddAsync`, guarda ese contacto y quita
  la fila de la lista.
- **Agregar los listos** llama a `ContactImportService.AddAllAsync`, guarda las filas
  completas y deja las incompletas para corregirlas.
- La validación de tamaño, formato y foto vive en Application; el componente solo
  la consume.
- La foto se adjunta por fila como archivo (JPEG/PNG/WebP, máximo 5 MB), no por
  URL; se sube al agregar el contacto.
- Cada fila incompleta muestra sus errores: campos faltantes, documento
  inválido o existente, documento repetido en el archivo, teléfonos/correos
  inválidos, tipo inválido o falta de canales.
- Los teléfonos y correos válidos se muestran normalizados para que el usuario
  pueda corregir la planilla y volver a analizarla.
- Las filas se numeran desde 1 para los datos; la fila 1 de la planilla es el
  encabezado.
- Todavía no se importa una Google Sheet directo; se exporta a CSV.
- La importación guarda contactos al usar Agregar o Agregar los listos.
- Planillas de prueba: [`docs/import-samples`](../docs/import-samples/README.md).

### Fotos

- `InputFile` acepta JPEG, PNG y WebP de hasta 5 MB.
- Al seleccionar el archivo se muestra una vista previa local (data URL).
- La subida ocurre recién al crear o guardar el contacto.
- El campo URL no se muestra al usuario; solo la foto, el botón para quitarla y
  los mensajes de error.
- Si el archivo está vacío o es inválido, se rechaza antes de subir.
- La URL segura la devuelve `ContactPhotoService` y se guarda en el contacto.

### Teléfonos

- `HNCApp.Application/Contacts/PhoneNumberService.cs` usa `libphonenumber-csharp`;
  Web solo consume el servicio.
- El selector muestra todos los países soportados, con Perú primero.
- Los nombres de país provienen de `System.Globalization.RegionInfo`.
- El usuario escribe el número local; se valida según el país y se guarda en
  E.164 (`+51...`, `+1...`, etc.).
- El placeholder muestra un número de ejemplo real del país.
- Al editar, se recupera el país y el número local desde el E.164 guardado.
- En el detalle, el teléfono es texto y el ícono de WhatsApp abre
  `https://wa.me/{número}` en una pestaña nueva.

## Páginas

| Ruta | Descripción |
| --- | --- |
| `/login` | Login anónimo, SSR estático. |
| `/access-denied` | Aviso de permisos insuficientes. |
| `/` | Inicio autenticado con nombre, email y rol. |
| `/account/password` | Cambio de contraseña propio. |
| `/admin/users` | Gestión de usuarios, solo `AdministratorOnly`. |
| `/contacts` | Directorio de clientes y proveedores. |
| `/contacts/new` | Alta de contacto. |
| `/contacts/{id}` | Detalle de solo lectura. |
| `/contacts/{id}/edit` | Edición de contacto. |
| `/contacts/import` | Análisis de planillas CSV/XLSX, solo `ContactsManager`. |

## Componentes y servicios propios

- `Components/Shared/AlertMessage.razor`: mensajes de éxito y error.
- `Components/Shared/ContactAvatar.razor`: foto del contacto o iniciales.
- `Components/Shared/PasswordInput.razor` y `PasswordFields.razor`: contraseñas
  con visibilidad y generación automática.
- `Security/CurrentUser.cs`: implementa `ICurrentUser` desde claims de Blazor;
  es el adaptador del host para el puerto de Application.
- `wwwroot/js/password-toggle.js`: toggle para el login SSR.

La normalización de teléfonos, la generación de contraseñas y la orquestación de
importación viven en Application; Web solo las consume.

## Configuración y ejecución

- `appsettings.Development.json` define la connection string y
  `Seed:Enabled = true`.
- `appsettings.json` deja el seed desactivado por defecto.
- Cloudinary se configura con `Cloudinary__CloudName`, `Cloudinary__ApiKey`,
  `Cloudinary__ApiSecret` y `Cloudinary__Folder`.

Todo el stack con Docker:

```powershell
Copy-Item .env.example .env
# editar .env y definir POSTGRES_PASSWORD y las claves de Cloudinary
docker compose up -d --build --wait
```

Desarrollo local con hot reload:

```powershell
Copy-Item .env.example .env
docker compose up -d postgres
dotnet watch run --project src/HNCApp.Web
```

URLs de `launchSettings.json`:

- HTTP: `http://localhost:5121`
- HTTPS: `https://localhost:7213`

`.env` está ignorado por Git. No commitear credenciales reales.

## Tests

`HNCApp.Web.Tests` incluye componentes con bUnit y flujos completos con
Playwright:

```powershell
dotnet test test/HNCApp.Web.Tests/HNCApp.Web.Tests.csproj
```

Cubre:

- avatar de contacto;
- listado, navegación por fila, acciones por rol y borrado;
- detalle de solo lectura y enlaces de WhatsApp;
- formulario de contacto: creación, edición, límites de texto, documento,
  correo, teléfono, foto y canales;
- servicio de teléfonos por país;
- importación: lectura CSV/XLSX, filas válidas e incompletas y documento
  existente;
- E2E de login, usuarios, CRUD de contactos y análisis de una planilla CSV.

Los E2E usan Edge (`channel: msedge`), requieren PostgreSQL y reutilizan la app
si ya está corriendo en `http://localhost:5121`. Si no está corriendo, el
fixture la inicia con `dotnet run` y la detiene al terminar.

## Verificación manual

1. Sin sesión, `/` y `/admin/users` redirigen a `/login`.
2. Login con `admin@hnc.local` / `Admin123!`.
3. `/admin/users` lista los usuarios del seed.
4. Crear un usuario Empleado, iniciar sesión con él y confirmar que no entra a
   `/admin/users`.
5. Volver como admin y desactivar al usuario; su sesión se invalida en menos de
   30 segundos.
6. Reiniciar la app y confirmar que la sesión del admin sigue activa y el seed no
   se duplica.
7. Como admin, crear un cliente y un proveedor en `/contacts`.
8. Como empleado, confirmar que administra clientes y que los proveedores
   aparecen como “Solo lectura”.
9. Clic en una fila: abre el detalle; editar solo con el botón “Editar”.
10. Seleccionar una foto JPEG/PNG/WebP, ver el preview y guardar para confirmar
    la subida.
11. Elegir Perú y un país extranjero, verificar placeholder y normalización a
    E.164.
12. Abrir el ícono de WhatsApp desde el detalle.

## Limitaciones

- No hay búsqueda, paginación, filtros ni ordenamiento configurable en el
  directorio.
- No hay acciones masivas, exportación ni impresión.
- La importación acepta `.csv` y `.xlsx`, hasta 10 MB; `.xls` y Google Sheets
  directo quedan pendientes.
- La verificación de documento existente en la importación hace una consulta por
  fila.
- No hay internacionalización: los textos están en español fijo.
- La vista previa de la foto mantiene el archivo en memoria como base64; un
  archivo de 5 MB ocupa varios MB en el circuito.
- No se elimina la foto anterior en Cloudinary.
- Si la subida de foto tiene éxito y el alta/edición falla después, la imagen
  queda huérfana en Cloudinary.
- El listado no muestra teléfonos ni correos; están en el detalle.
- La auditoría visible es solo creador y último editor, sin historial.
- Los nombres de país dependen de la cultura del servidor; en un entorno
  invariante pueden verse en inglés salvo Perú.
- El enlace de WhatsApp depende de que el número tenga cuenta de WhatsApp.
- Los E2E usan los usuarios del seed y una base PostgreSQL real; no cubren
  Cloudinary real salvo el test de Infrastructure marcado como `Cloudinary`.
- No hay edición de usuarios ni reactivación; solo alta, desactivación y reseteo.

## Dependencias

Web referencia Application e Infrastructure. No contiene reglas de negocio: las
delega en Application y Domain.
