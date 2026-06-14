# OCR Runbook (Extendido)

Este documento proporciona instrucciones prácticas y verificables para el pipeline OCR del proyecto (`PlateRecognizer` + fallback local `Tesseract`), opciones de almacenamiento (disco vs BD), ejecución de tests y un plan seguro para migrar imágenes existentes.

## Archivos clave
- `appsettings.json` — configuración principal (DB, tokens, OCR, paths)
- `Program.cs` — registro de servicios (`IImageStorage`, OCR services)
- `Services/OCR/*` — implementación de PlateRecognizer, Tesseract, ImageFilterService, DatabaseImageStorage
- `Migrations/` — migraciones EF (incluye `AddImageBlobs`)
- `Parqueadero.Tests/` — pruebas de integración (xUnit)

## 1) Referencia de configuración (ejemplo)

```json
{
  "ConnectionStrings": { "DefaultConnection": "Host=localhost;Database=parqueadero;Username=postgres;Password=12345" },
  "APITokens": { "platerecognizer": "<TOKEN>" },
  "ImageStorage": { "Mode": "FileSystem" },
  "Ocr": {
    "DegreeOfParallelism": 4,
    "RetryDelaySeconds": 5,
    "MaxRetries": 3,
    "ImageUploadPath": "uploads/ocr-images",
    "FilteredImagePath": "uploads/ocr-filtered",
    "RecognizerPriority": ["PlateRecognizer","Tesseract"],
    "FallbackConfidenceThreshold": 0.8,
    "MaxImageSizeBytes": 5242880,
    "TessdataPath": null,
    "TessLangs": "eng"
  }
}
```

- `ImageStorage:Mode`: `FileSystem` (por defecto) o `Database`.
- `Ocr:RecognizerPriority`: orden de intentos; la primera en la lista se prueba primero.
- `Ocr:FallbackConfidenceThreshold`: si la confianza devuelta por PlateRecognizer es menor, se dispara fallback local.
- `Ocr:TessdataPath`, `Ocr:TessLangs`: opcionales si quieres controlar el `tessdata` y los idiomas.

## 2) Instalar Tesseract (fallback local)

### Windows (UB Mannheim build recomendado)
1. Descargar el instalador desde: https://github.com/UB-Mannheim/tesseract/wiki
2. Ejecutar instalador (por defecto instala en `C:\Program Files\Tesseract-OCR`).
3. Asegurarse que la carpeta `tessdata` exista y contenga los archivos `.traineddata` para los idiomas que necesites (ej. `eng.traineddata`, `spa.traineddata`).
4. Configurar variable de entorno `TESSDATA_PREFIX` que apunte a la carpeta `tessdata`.

PowerShell (sólo para la sesión):

```powershell
$env:TESSDATA_PREFIX = 'C:\Program Files\Tesseract-OCR\tessdata'
tesseract --version
```

### Linux (Debian/Ubuntu)

```bash
sudo apt update
sudo apt install -y tesseract-ocr libtesseract-dev
# idiomas opcionales
sudo apt install -y tesseract-ocr-eng tesseract-ocr-spa
```

Verificar:

```bash
tesseract --version
tesseract sample.jpg stdout -l eng
```

## 3) Ejecutar la aplicación localmente

Desde la raíz del proyecto (`Parqueadero`):

```powershell
dotnet build
dotnet run
```

Esperar logs del `OcrProcessingBackgroundService` que indiquen inicio de workers y procesamiento de jobs.

## 4) Ejecutar pruebas de integración (Postgres)

### Opción A — usar Postgres local

```powershell
$env:TEST_POSTGRES_CONN = 'Host=localhost;Port=5432;Database=parqueadero_test;Username=postgres;Password=postgres'
dotnet test .\Parqueadero.Tests\Parqueadero.Tests.csproj --logger "console;verbosity=minimal"
```

Los tests aplican migraciones en la BD de pruebas; asegúrate de que el usuario tenga permisos para crear DB o crea la DB manualmente.

### Opción B — Docker Compose (aislado)

```powershell
docker-compose -f docker-compose.test.yml up -d
# esperar salud de servicio (o usar run-tests.ps1)
dotnet test .\Parqueadero.Tests\Parqueadero.Tests.csproj
docker-compose -f docker-compose.test.yml down
```

> Nota: en entornos donde `docker` no esté disponible, usa la opción A con un Postgres local.

## 5) Aplicar migraciones

```powershell
dotnet ef database update
```

**Precaución**: no ejecutar migraciones en producción sin backups y ventana de mantenimiento.

## 6) Comandos SQL útiles

```sql
-- Últimos OCR Jobs
SELECT id, placadetectada, confianza, recognizerused, octet_length(originalimagedata) as original_bytes
FROM "OcrJobs" ORDER BY id DESC LIMIT 20;

-- Filtered images for an OCR job
SELECT id, ocrjobid, imagepath, octet_length(data) as size_bytes
FROM "FilteredImages" WHERE ocrjobid = <id>;

-- Buscar archivos en disco referenciados por ImagePath
SELECT id, imagepath FROM "FilteredImages" WHERE imagepath IS NOT NULL LIMIT 100;
```

## 7) Migración de imágenes existentes — plan y utilitario

### Objetivo
Mover archivos desde `wwwroot/uploads/*` a la BD (`FilteredImages.Data` y opcionalmente `OcrJobs.OriginalImageData`), actualizando `ImagePath` a `filtered/{id}` y manteniendo idempotencia.

### Recomendaciones previas
- Hacer backup completo de `wwwroot/uploads` y backup de la base de datos.
- Probar el proceso en staging con una copia de la BD y un subset de archivos.
- Ejecutar en modo `--dry-run` primero para validar acciones.
- Trabajar por lotes (ej. `--batch-size 200`) para reducir impacto.

### Especificación del utilitario (recomendado)
- Ruta propuesta: `Tools/MigrateUploadsToDb/` (aplicación console .NET minimal)
- Parámetros:
  - `--conn "<connectionString>"`  (opcional)
  - `--filter "uploads/ocr-filtered/*"` (pattern)
  - `--batch-size N` (default 200)
  - `--dry-run` (list actions, no write)
  - `--delete-after` (borra archivos tras verificación exitosa)
- Comportamiento idempotente: salta registros donde `Data IS NOT NULL`.
- Logging: archivo CSV/JSON con filas procesadas y errores.

### Ejemplo de uso (dry-run):

```powershell
dotnet run --project Tools/MigrateUploadsToDb -- --conn "Host=localhost;Database=parqueadero;Username=postgres;Password=12345" --filter "uploads/ocr-filtered/*" --batch-size 200 --dry-run
```

Si confirmas, puedo implementar este utilitario y añadir `run-migrate.ps1` que haga despliegue por lotes y logging.

## 8) Checklist previo a migración
- [ ] Backup archivos `wwwroot/uploads` (copiar a lugar seguro)
- [ ] Backup base de datos
- [ ] Probar utilitario en staging (dry-run)
- [ ] Verificar que `ImageStorage:Mode` sea `Database` (si quieres servir desde BD)
- [ ] Revisar permisos de la cuenta DB y permisos FS para la app
- [ ] Plan de rollback (restaurar backups)

## 9) Troubleshooting común
- PlateRecognizer 401/403: revisar `APITokens:platerecognizer` y límites de cuota.
- Tesseract errors: comprobar `tesseract --version` y `TESSDATA_PREFIX`.
- Tests fallando al crear DB: crear la base `parqueadero_test` manualmente o dar permisos de creación al usuario.
- Files not found: confirmar `appsettings.json:Ocr:ImageUploadPath` y la existencia de `wwwroot/<path>`.

## 10) Siguientes pasos posibles (elige uno)
1. Implementar utilitario C# `Tools/MigrateUploadsToDb` (recomendado) — puedo hacerlo ahora.
2. Añadir guía de CI (GitHub Actions) para build + tests + migraciones.
3. Añadir tests E2E para fallback Tesseract con imágenes de muestra.

---

Documento creado por el asistente. Si quieres que implemente el utilitario de migración, dime y lo creo (con `--dry-run`, logs y `run-migrate.ps1`).
