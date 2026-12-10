# Planillas de ejemplo para importar contactos

Archivos de prueba para `/contacts/import`:

- `contactos-ejemplo.csv`
- `contactos-ejemplo.xlsx`

## Columnas

```text
Nombres, Apellidos, TipoDocumento, NumeroDocumento, Telefonos, Correos, Tipo
```

- `TipoDocumento`: `DNI`, `CE` o `Carnet de Extranjería`.
- `Tipo`: `Cliente` o `Proveedor`.
- Varios teléfonos o correos se separan con `;`, `|` o `,`.
- La foto no va en la planilla: se adjunta por fila como archivo.

## Resultado esperado

La aplicación numera las filas de datos desde 1; la fila 1 de la planilla es el
encabezado. Se esperan **3 completas** y **6 incompletas**:

| Fila | Caso | Resultado |
| --- | --- | --- |
| 1 | Cliente con dos teléfonos y dos correos | Completa |
| 2 | Proveedor con Carnet de Extranjería | Completa |
| 3 | DNI en minúsculas y valores separados por coma | Completa |
| 4 | Sin nombres ni apellidos | Incompleta |
| 5 | DNI inválido (`1234`) | Incompleta |
| 6 | Sin teléfonos ni correos | Incompleta |
| 7 | Tipo inválido (`Otro`) | Incompleta |
| 8 | Correo inválido | Incompleta |
| 9 | Documento repetido en el archivo | Incompleta |

Si el documento ya existe en la base, esa fila también aparecerá como incompleta
con el aviso “ya existe un contacto con ese documento”.

## Edición y agregado

- Cada fila se puede editar en memoria; al cambiar un campo se revalida y se
  actualiza el estado (`Listo` o `Revisar`).
- **Agregar** guarda ese contacto y lo quita de la lista.
- **Agregar los listos** guarda las filas completas y deja las incompletas para
  corregirlas.
- Las filas incompletas no se pueden agregar.
- Cada fila permite adjuntar una foto JPG, PNG o WebP de hasta 5 MB; se sube a
  Cloudinary al agregar el contacto.

## Google Sheets

Google Sheets exporta la hoja como CSV (Archivo → Descargar → CSV) y ese archivo
se sube con el mismo botón. La lectura directa desde una URL de Google Sheets
todavía no está implementada.

## Regenerar el Excel

El `.xlsx` se generó con ClosedXML a partir de los mismos datos del CSV. Si se
modifica el CSV, conviene regenerar el Excel para mantenerlos alineados.
