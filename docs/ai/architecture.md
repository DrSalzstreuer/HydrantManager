# Architektur & Datenbanken (`docs/ai/architecture.md`)

## 1. Schichtenmodell (Clean Architecture + Lightweight DDD + CQRS)
- **`HydrantManager.Domain`**: Aggregate Roots, Entities, Value Objects (`GeoLocation`, `HydrantNumber`), Domain Events (`readonly record struct`), statische Factories (`Create`), Fluent Builders (`*Builder`), `Result` / `Result<TValue>`, `Optional<T>` (für RFC-7396-`PATCH`). Keine Abhängigkeiten auf EF Core oder ASP.NET.
- **`HydrantManager.Application`**: CQRS Commands & Queries (`Mediator.SourceGenerator`), `FluentValidation` Validators + `ValidationBehavior`, `Riok.Mapperly` Mapper-Klassen (inkl. `IQueryable<TDto>`-Projektionen), `ThreeWayMergeDetector`, `IdempotencyBehavior`, `ReadAccessAuditBehavior`. Nutzt `IApplicationDbContext` direkt (keine Generic-Repository-Wrapper) und fragt **datensparsam in einem SQL-Roundtrip** ab (`AsNoTracking()`, direkte Projektion/`JOIN`, kein `.Include(...)` nur zum Zählen).
- **`HydrantManager.Infrastructure`**: EF Core `DbContext`e, Migrations, Konfigurationen, Identity v3, Temporal-/Audit-/Tenancy-Interceptors, `IFileStorageService`, `IInspectionPdfGenerator`, E-Mail-Versand.
- **`HydrantManager.Web`**: Blazor Web App (.NET 11, InteractiveServer) + `Telerik.UI.for.Blazor`, Static-SSR `/Account/*` & `/Account/Manage/*`, versionierte REST-API (`/api/v*/**`), Telerik-`DataSource`-Adapter, SignalR (`CollaborationHub`), ClientApp (TypeScript 6 + Vite 8 + SCSS).
- **`HydrantManager.Worker`**: Eigenständiger Windows-Dienst (`Microsoft.Extensions.Hosting.WindowsServices`) mit Hangfire-Server, E-Mail-Outbox-Verarbeitung, SQL-Backup-Jobs & DSGVO-Retention-Jobs.

## 2. Nordische 4-DB-Architektur
| Datenbank | DbContext | SQL-Schemas | ConnectionString | Inhalt |
| :--- | :--- | :--- | :--- | :--- |
| **`Heimdall`** | `HeimdallDbContext` | `identity`, `tenants`, `security` | `HeimdallConnection` | Identity v3 (Passkeys, 2FA, OAuth), Selbstregistrierung, Admin-Resets, JWT-Refresh-Tokens, Rollen/Claims, Mandanten-Hierarchie |
| **`Yggdrasil`** | `YggdrasilDbContext` | `hydrants`, `maintenance`, `inspections`, `preferences`, `history` | `YggdrasilConnection` | Operative Fachdomäne, SQL Server Temporal Tables (`history`), User-Themes/Einstellungen (`preferences`) |
| **`Munin`** | `MuninDbContext` | `audit`, `access`, `timeline` | `MuninConnection` | Write-Audit (Feld-Diffs), asynchrones Read-/Access-Logging (Temporal-Referenzen) & klickbare User-/Objekt-Timeline |
| **`Hugin`** | `HuginDbContext` | `hangfire`, `mail`, `jobs` | `HuginConnection` | App-übergreifender Hangfire-Job-Storage, Transactional E-Mail-Outbox & Backup-Steuerung |

- Jeder `DbContext` führt seine eigene `__EFMigrationsHistory` in seinem Standardschema.
- **Keine 5. SQL-DB:** Telemetrie/Klick-Tracing läuft per OTLP direkt an **Grafana LGTM**.

## 3. Mandanten-Hierarchie (`Heimdall.tenants`)
- Beliebig tiefe Baumstruktur (`Landesfeuerwehrbehörde` → `Region` → `Landkreis` → `Samtgemeinde` → `Gemeinde` → `Ort` → ...) via `ParentOrganizationId` und indexiertem Materialized Path (`HierarchyPath`, z. B. `/rootId/regionId/districtId/`).
- Übergeordnete Organisationen sehen und verwalten automatisch alle darunterliegenden Knoten (`HierarchyPath LIKE @prefix + '%'`), durchgesetzt via EF Global Query Filters in `YggdrasilDbContext`.

## 4. Verbindliche C#-Typ- & Dateiregeln
- **File-per-Type:** Jeder C#-Typ liegt in `<TypName>.cs`. Einzige Ausnahmen: `Result.cs` und `Permissions.cs`.
- **`readonly record struct`:** Kleine Value Objects, Events, Konflikt-/Merge-Strukturen, `Optional<T>`.
- **`sealed record`:** DTOs, Commands, Queries, ViewModels, `ComplexProperty`-Typen.
- **`sealed class`:** Entities, Aggregate Roots, Handler, Validators, Services, Controllers.
