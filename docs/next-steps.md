# Next Steps — Informes, API web, correos y PDF

Resumen corto
- Este documento propone un plan de trabajo para implementar: generación de recibos en PDF, envío de correos con adjuntos y auditoría, endpoints de informes (reportes), documentación OpenAPI/Swagger, métricas y CI. Incluye los artefactos que crearé si autorizas (migrations, servicios, controladores y tests).

1) Email + PDF (prioridad alta)

Objetivo:
- Generar PDFs de recibos (`Recibo`) desde datos de la aplicación y enviarlos por correo como adjunto.
- Registrar cada envío en una tabla `EmailLog` con estado, destinatario, asunto, tamaño adjunto, y respuesta/error.
- Permitir reintentos manuales vía endpoint.

Diseño propuesto:
- Nuevo servicio: `IReciboGeneradorPdfService`
  - Método: `Task<byte[]> GenerateReciboPdfAsync(Recibo recibo)`
  - Implementación: usar una librería ligera para PDF (p. ej. `QuestPDF` o `PdfSharpCore`) y devolver `byte[]` listo para adjuntar.
- Extender `IEmailService` (o crear `IEmailSender`) para aceptar attachments:
  - `Task SendEmailAsync(string to, string subject, string htmlBody, IEnumerable<EmailAttachment> attachments)`
  - `EmailAttachment { string FileName; string ContentType; byte[] Content; }`
- Nuevo modelo `EmailLog` y migration:
  - Columns: `Id`, `To`, `Subject`, `SentAt` (nullable), `Status` (Pending/Sent/Failed), `ErrorMessage`, `AttachmentFileName`, `AttachmentSizeBytes`, `AttemptCount`, `CreatedAt`.
- Endpoint para reintentos: `POST /api/emails/{id}/resend` que encola un trabajo o reenvía sincrónicamente (configurable).

Pruebas:
- Unit tests para `ReciboGeneradorPdfService` (genera byte[] con tamaño razonable y contiene texto clave).
- Integration test que mockee SMTP (o use a local SMTP server like `mailpit`/`mailhog`) y verifique `EmailLog` creado y status actualizado.

Comandos útiles:
```powershell
# agregar paquete de PDF (ejemplo QuestPDF)
dotnet add package QuestPDF
# crear migration para EmailLog
dotnet ef migrations add AddEmailLog -o Migrations/Auto_Email
# aplicar migración
dotnet ef database update
```

2) Informes (Reports API)

Objetivo:
- Crear endpoints REST para obtener reportes clave: ingresos por periodo, ocupación por piso/horario, distribución por tipo vehiculo, lista de reservas expiradas, etc.
- Habilitar export CSV y PDF para cada reporte.

Diseño propuesto:
- `IReportService` con métodos:
  - `Task<IncomeReportDto> GetIncomeReportAsync(DateTime from, DateTime to)`
  - `Task<OccupancyReportDto> GetOccupancyAsync(DateTime from, DateTime to, int? pisoId)`
  - `Task<Stream> GetIncomeReportCsvAsync(DateTime from, DateTime to)` (y PDF variant using `ReciboGeneradorPdfService` or a generic PDF helper)
- `ReportsController` con rutas:
  - `GET /api/reports/income?from=&to=&format=json|csv|pdf`
  - `GET /api/reports/occupancy?from=&to=&pisoId=&format=`
- Optimización: EF queries projectadas (Select new DTO) y uso de indexes en columnas fecha y foreign keys.

Pruebas:
- Unit tests con in-memory DB or real Postgres integration tests for correctness and performance.

3) API / Docs (OpenAPI + Swagger)

Objetivo: documentar la API y facilitar pruebas manuales.

Tareas:
- En `Program.cs` habilitar `builder.Services.AddEndpointsApiExplorer()` y `builder.Services.AddSwaggerGen()`.
- Documentar DTOs y endpoints con XML comments o `Swashbuckle` attributes.
- Añadir ejemplos en Swagger para los principales endpoints de Reports y Emails.

Comandos:
```powershell
dotnet add package Swashbuckle.AspNetCore
# en Program.cs: app.UseSwagger(); app.UseSwaggerUI();
```

4) Monitoring & Metrics

Objetivo: exponer métricas útiles para operación y alerting.

Métricas propuestas:
- jobs_ocr_queue_length
- jobs_ocr_processed_total{status}
- jobs_ocr_processing_duration_seconds (histogram)
- emails_sent_total{status}
- filtered_images_blob_size_bytes (summary)

Implementación:
- Usar `prometheus-net` exporter o `App.Metrics` y exponer endpoint `/metrics`.
- Instrumentar `OcrProcessingBackgroundService`, `ImageFilterService`, `EmailService`.

Comandos:
```powershell
dotnet add package prometheus-net
# Exponer metrics: app.UseMetricServer() (o similar)
```

5) Tests y E2E (emails + reports)

- Crear tests unitarios para PDF generation and Email sending (mock SMTP).
- Crear E2E integration tests that run against a test Postgres and a local SMTP like `mailhog` or `mailpit` in Docker Compose.
- Add test fixtures to seed DB with sample data for reports.

6) CI: GitHub Actions

Pipeline outline:
- jobs:
  - build: dotnet restore, build
  - test: run unit tests
  - integration: start postgres and mailhog services, run `dotnet ef database update` and run integration tests
  - publish: optional, publish artifacts (coverage, report PDFs)

Example service in workflow: `services: postgres: image: postgres:15` with ports and env vars.

7) Entregables que crearé si confirmas (por prioridad):
- `Services/Email/ReciboGeneradorPdfService.cs` (QuestPDF)
- `Models/EmailLog.cs` + EF migration `AddEmailLog`
- `Services/Email/EmailSenderExtensions` to attach byte[]
- `Controllers/ReportsController.cs` + `Services/Reports/ReportService.cs` + DTOs
- Swagger setup in `Program.cs` and minimal examples
- Prometheus instrumentation and `/metrics` endpoint
- Tests: unit and integration for email+pdf and reports
- GitHub Actions workflow skeleton `.github/workflows/ci.yml`

---

Siguiente paso
- Indica prioridad: 1) Email+PDF (auditoría + reenvíos) 2) Reports API 3) Metrics 4) CI.  Dime cuál quieres que implemente primero y empiezo a aplicar cambios de código y migrations.
