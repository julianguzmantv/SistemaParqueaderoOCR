# OCR Runbook

Resumen rápido
- Este documento explica cómo configurar y verificar el pipeline OCR (PlateRecognizer + Tesseract fallback), cómo cambiar entre almacenamiento en disco y en la base de datos, cómo ejecutar pruebas de integración contra Postgres y cómo planear la migración de imágenes existentes en `wwwroot/uploads` hacia la base de datos.

Archivos relevantes
- `appsettings.json` — configuración principal de la app (conexión DB, tokens, opciones OCR)
- `Program.cs` — registro de servicios (IImageStorage, OCR services)
- `Services/OCR/*` — servicios PlateRecognizer, Tesseract, ImageFilterService, DatabaseImageStorage

1) Configuración mínima (ejemplo)

Este proyecto ya contiene un `appsettings.json`. Asegúrate que las claves relevantes estén presentes:

```json
"ConnectionStrings": {
  "DefaultConnection": "Host=localhost;Database=parqueadero;Username=postgres;Password=12345"
},
"APITokens": {
  "platerecognizer": "<TU_TOKEN_PLATERECOGNIZER>"
},
"ImageStorage": {
  "Mode": "FileSystem" // o "Database"
},
"Ocr": {
  "DegreeOfParallelism": 4,
  "FallbackConfidenceThreshold": 0.8,
  "FilteredImagePath": "uploads/ocr-filtered",
  "ImageUploadPath": "uploads/ocr-images"
}
```

Nota: tu `appsettings.json` actual tiene valores de ejemplo y tokens; confirma que los tokens son válidos o remuévelos antes de subir a repositorios.

2) Instalar Tesseract (fallback local)

- Windows: descarga e instala Tesseract (por ejemplo, UB Mannheim builds). URL: https://github.com/UB-Mannheim/tesseract/wiki
- Añade la ruta de `tessdata` a la variable de entorno `TESSDATA_PREFIX`, o crea una carpeta `tessdata` en la raíz del proyecto con los `.traineddata` necesarios.

PowerShell (temporal para la sesión):
```powershell
$env:TESSDATA_PREFIX = 'C:\Program Files\Tesseract-OCR\tessdata'
tesseract --version
```

3) Ejecutar la aplicación localmente

Desde la carpeta del proyecto `Parqueadero`:
```powershell
dotnet build
dotnet run
```

Observa la consola: el `OcrProcessingBackgroundService` imprimirá que arrancaron los workers y las llamadas a PlateRecognizer/Tesseract.

4) Ejecutar pruebas de integración (Postgres)

Requisitos: PostgreSQL corriendo y accesible (local o remoto). El test project usa la variable `TEST_POSTGRES_CONN`.

Comandos (PowerShell):
```powershell
# Ejemplo de cadena de conexión para la variable de entorno
$env:TEST_POSTGRES_CONN = 'Host=localhost;Port=5432;Database=parqueadero_test;Username=postgres;Password=postgres'
dotnet test .\Parqueadero.Tests\Parqueadero.Tests.csproj --logger "console;verbosity=minimal"
```

Los tests de integración crearán la base `parqueadero_test` si no existe y aplicarán las migraciones.

5) Aplicar migraciones manualmente

Si prefieres aplicar la migración que añadimos (`AddImageBlobs`) manualmente:
```powershell
dotnet ef database update
```

Advertencia: no ejecutar migraciones contra la BD de producción sin backup y ventana de mantenimiento.

6) Verificaciones en la base de datos

Conéctate con `psql`, DBeaver o PgAdmin y ejecuta consultas para validar:

```sql
-- Últimos OCR Jobs
SELECT id, placadetectada, confianza, recognizerused, octet_length(originalimagedata) as original_bytes
FROM "OcrJobs" ORDER BY id DESC LIMIT 20;

-- Filtered images for an OCR job
SELECT id, ocrjobid, imagepath, octet_length(data) as size_bytes
FROM "FilteredImages" WHERE ocrjobid = <id>;
```

7) Plan seguro para migrar imágenes existentes (resumen)

Situación: tienes imágenes en disco (`wwwroot/uploads/...`) y quieres moverlas a la BD (llenar `FilteredImages.Data` y `OcrJobs.OriginalImageData`). Recomendación: hacerlo por lotes y con backup.

Pasos propuestos (manual/seguro):

- Hacer backup de la carpeta `wwwroot/uploads` y de la base de datos actual.
- Identificar filas existentes en `FilteredImages` cuyo `ImagePath` apunta a archivos físicos:
  ```sql
  SELECT id, imagepath FROM "FilteredImages" WHERE imagepath IS NOT NULL LIMIT 1000;
  ```
- Para cada archivo (por lotes de N=200):
  - Leer el archivo desde disco
  - Insertar los bytes en la columna `Data` del registro (o crear un nuevo registro con `Data`), y luego actualizar `ImagePath` a `filtered/{id}`
  - Verificar que `octet_length(data)` > 0
  - Opcional: luego borrar el archivo de disco

Automatización: puedo crear un pequeño utilitario en C# que use `ApplicationDbContext` para:
 - buscar `FilteredImages` con `ImagePath` que exista en disco
 - leer bytes y escribirlos en `Data`, setear `ImagePath = filtered/{id}` y guardar
 - trabajar por lotes, logear y ser idempotente (si `Data` ya existe, saltar)

Si quieres que implemente este utilitario ahora te lo hago (requiere ~30–90 minutos y pruebas mínimas). Indica si prefieres:

- **Script seguro en C# (recomendado)**: usa EF Core para migrar por lotes y es idempotente.
- **PowerShell + psql**: más rápido pero menos portable/seguro (depende de `psql` y permisos).

8) Diagnóstico rápido de fallos comunes

- PlateRecognizer devuelve error o 401: revisa token en `APITokens:platerecognizer`.
- Tesseract falla: instala Tesseract nativo y configura `TESSDATA_PREFIX`.
- Tests fallan creando DB: comprueba que el usuario en la cadena de conexión tiene permiso para crear bases o crea `parqueadero_test` manualmente.
- Permisos de archivos: la app necesita permiso para leer/escribir `wwwroot/uploads`.

9) Referencias y siguientes pasos

- ¿Quieres que implemente ahora el utilitario C# para migrar archivos? (te lo dejo en `Tools/MigrateUploadsToDb/` y un `run-migrate.ps1` que ejecuta por lotes). Dime y lo creo.
- ¿Prefieres que priorice crear tests adicionales para fallback heuristics or preparar CI with GitHub Actions?

---
Documento generado automáticamente por el asistente de desarrollo. Puedo implementar el utilitario de migración o los tests de integración adicionales según me indiques.
