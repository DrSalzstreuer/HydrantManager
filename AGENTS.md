# AGENTS.md – HydrantManager Leitlinien für KI-Agenten

Dieses Dokument definiert die verbindlichen Architektur-, Dokumentations-, Datenschutz-, Sicherheits- und Git-Regeln für die Weiterentwicklung von **HydrantManager**.

---

## 1. Projektziel & Fachdomäne
- **HydrantManager** verwaltet Hydranten (Stammdaten, Geo-Koordinaten, Typ/Status, technische Kennwerte) auf einer interaktiven Karte.
- **Hydrantendienst & Wartung:** Wartungspläne mit versionierten Checklisten-Templates, Tagesrouten mit zugewiesenen Benutzergruppen, Vor-Ort-Prüfungen inkl. Checklisten-Antworten, Foto-Upload (`IFileStorageService`) und behördentauglichem Protokoll-Export (`IInspectionPdfGenerator`).
- **Mandanten-Hierarchie:** Beliebig tief schachtelbare Organisationsstruktur (`Landesfeuerwehrbehörde` → `Region` → `Landkreis` → `Samtgemeinde` → `Gemeinde` → `Ort` → ...) über `ParentOrganizationId` und indexierten Materialized Path (`HierarchyPath`) mit Selbstverwaltung und vererbten Zugriffsrechten nach unten.
- **Parallelbearbeitung & Konfliktauflösung:** Optimistic Concurrency (`RowVersion`) + 3-Wege-Merge-Erkennung (`ThreeWayMergeDetector`) + Echtzeit-Bearbeitungshinweise.
- **Sicherheit, Self-Service & Worker:** ASP.NET Core Identity (Schema v3) mit feingranularem Claim-basiertem Rollen-/Rechtesystem (`SystemRoles`, `Permissions`), Selbstregistrierung mit Double-Opt-in, TOTP-2FA + Recovery Codes, WebAuthn-Passkeys, optionalem Google/Microsoft-OAuth, JWT Bearer für externe REST-Clients, User-Self-Service (`/Account/Manage`, inkl. Light/Dark/System-Auto & Custom Theme Builder), `HydrantManager.Worker` (Windows-Dienst mit Hangfire, E-Mail-Outbox & SQL-Backup-Jobs) sowie OpenTelemetry + Grafana LGTM für Diagnose & Tracing.

---

## 2. Nordische 4-DB-Architektur, Schemas & Backend (.NET 11 / C#)
- **4 SQL-Server-Datenbanken** (jeweils mit eigenem `DbContext`, eigenem ConnectionString inkl. Dev-Defaults und eigener `__EFMigrationsHistory` im Standardschema):
  1. **`Heimdall`** (`HeimdallDbContext`, Schemas `identity`, `tenants`, `security`, `HeimdallConnection`): ASP.NET Core Identity v3 (Passkeys, 2FA, OAuth), Selbstregistrierung, Admin-Resets, JWT-Refresh-Tokens, Rollen/Claims & Mandanten-Hierarchie.
  2. **`Yggdrasil`** (`YggdrasilDbContext`, Schemas `hydrants`, `maintenance`, `inspections`, `preferences`, `history`, `YggdrasilConnection`): Operative Fachdomäne, SQL Server **Temporal Tables** (`history`) sowie benutzerspezifische Themes & UI-Präferenzen (`preferences`).
  3. **`Munin`** (`MuninDbContext`, Schemas `audit`, `access`, `timeline`, `MuninConnection`): Revisionssicheres Write-Audit (Feld-Diffs), asynchrones Read-/Access-Logging (Temporal-Referenzen) & klickbare User-/Objekt-Timeline.
  4. **`Hugin`** (`HuginDbContext`, Schemas `hangfire`, `mail`, `jobs`, `HuginConnection`): App-übergreifender Hangfire-Job-Storage, Transactional E-Mail-Outbox & SQL-Backup-Steuerung für `HydrantManager.Worker`.
  - **Keine 5. SQL-Datenbank** für Telemetrie: Hochfrequente OpenTelemetry-Spans, Metriken und Klick-/Fehler-Logs fließen per OTLP direkt an den **Grafana LGTM-Stack** (Tempo, Prometheus, Loki).
- **Architekturstil:** Pragmatische Clean Architecture + Lightweight DDD + CQRS (`Domain` → `Application` → `Infrastructure` → `Web` & `Worker`).
  - Keine künstlichen Generic-Repository-Wrapper über EF Core; `IApplicationDbContext` wird direkt in Handlern genutzt.
  - Queries nutzen `AsNoTracking()` und projizieren direkt auf DTOs (inkl. EF Global Query Filters für Mandanten-Isolation).
  - Schreibende Operationen laufen über Domain-Entities, Value Objects, statische Factories (`Create(...)`) und Fluent Builders (`*Builder`).
- **Verbindliche Libraries (OSS, außer Telerik UI):**
  - CQRS / Mediator: `Mediator.SourceGenerator` + `Mediator.Abstractions` (**kein** kommerzielles MediatR).
  - Mapping: `Riok.Mapperly` (**kein** kommerzielles AutoMapper) — Compile-time Source-Generator-Mapper pro Feature (`[Mapper]`), optional mit `IQueryable<TDto>`-Projektionsmethoden für direkte SQL-Übersetzung.
  - Validierung: `FluentValidation` über `ValidationBehavior` in der Mediator-Pipeline (liefert `Result.Failure(Error.Validation(...))` statt Exceptions).
  - Tests: `xUnit` + `Shouldly` (**kein** kommerzielles FluentAssertions).
  - Fehlerbehandlung: `Result` / `Result<TValue>` Pattern (kein Exception-Driven Control Flow).
- **Strikte File-per-Type / Type-per-File-Regel:**
  - **Jeder** C#-Typ (`class`, `record`, `struct`, `interface`, `enum`) erhält eine eigene Datei mit identischem Dateinamen (`TypName.cs`).
  - **Einzige Ausnahmen:**
    1. Generische Vererbungs-/Arity-Varianten desselben Konzepts (z. B. `Result` + `Result<TValue>` in `Result.cs`).
    2. Verschachtelte statische Konstanten-Klassen innerhalb einer einzigen Policy-Klasse (`Permissions.cs`).
- **Moderne, performante C#-Typformen:**
  - `readonly record struct` für kleine, unveränderliche Wert-/Event-/Konflikt-Typen (z. B. `HydrantNumber`, `FieldConflict`, `ThreeWayFieldInput<T>`, `ThreeWayFieldResolution<T>`, Domain Events, kleine Benachrichtigungs-Payloads).
  - `sealed record` für größere unveränderliche DTOs, Commands, Queries, ViewModels und EF-`ComplexProperty`-Typen wie `GeoLocation`.
  - `sealed class` für Aggregate Roots, Entities, Handler, Services, Validators und Controllers (ermöglicht JIT-Devirtualisierung).
- **SDK, Pakete & Compiler:**
  - `global.json` pinnt `.NET SDK 11.0.100` (`rollForward: latestFeature`).
  - Central Package Management (`Directory.Packages.props`) inkl. `<CentralPackageTransitivePinningEnabled>true</CentralPackageTransitivePinningEnabled>` — Paketversionen gehören **niemals** in `.csproj`-Dateien.
  - Strikte Nullability (`<Nullable>enable</Nullable>`, `CS8600`–`CS8629` als Build-Fehler), `<EnableNETAnalyzers>true</EnableNETAnalyzers>`, `<AnalysisLevel>latest-recommended</AnalysisLevel>`, `.editorconfig` beachten.
  - **JIT / ReadyToRun statt Native AOT:** Wegen Blazor InteractiveServer, ASP.NET Core Identity, EF Core und Telerik UI for Blazor ist `PublishAot` nicht unterstützt; stattdessen Source Generators + `sealed` + `.NET 11 Tiered JIT (Dynamic PGO)` und optional `PublishReadyToRun`.

---

## 3. REST-API, Telerik-Adapter, Sprach- & Namenskonventionen
- **Öffentliche REST-API (`/api/v1/**`) & OpenAPI — 100 % Englisch:**
  - Alle öffentlichen Controller, Endpunkte, Request-/Response-DTOs, Enums und Fehlercodes werden vollständig in **englischen XML-Summaries** (`<summary>`, `<param>`, `<returns>`, `<response code="...">`) mit `<GenerateDocumentationFile>true</GenerateDocumentationFile>`, sauberen Data Annotations (`[Required]`, `[Range]`, `[StringLength]`), `[ProducesResponseType]` sowie RFC-9457-`ProblemDetails` dokumentiert, sodass **OpenAPI 3.1 + Scalar** automatisch erstklassige Doku generieren.
  - **Saubere Adapter-Trennung:** Standardkonforme REST-Endpunkte für externe Clients (JWT Bearer) sind strikt von Telerik-/Kendo-`DataSourceRequest`/`ToDataSourceResultAsync`-Adaptern getrennt; beide öffentlichen Flächen sind vollständig auf Englisch dokumentiert.
- **Interner Code:**
  - Code-Identifier (Klassen, Methoden, Variablen) folgen den C#-/TS-Standards (Englisch).
  - Interne XML-Kommentare und Code-Kommentare in nicht-öffentlichen Modulen (Handler, Domain-Interna, Infrastruktur) dürfen auf **Deutsch** verfasst werden.
- **Sprechende Namen (Pflicht):**
  - Keine kryptischen Abkürzungen oder Ein-Buchstaben-Aliase in C#, TypeScript oder SCSS (z. B. `@use '../abstracts' as abstracts;` und `@use './variables' as variables;` statt `as a` / `as v`).

---

## 4. Web-UI, Telerik Blazor, i18n, Themes, TypeScript & SCSS
- **100 % Telerik UI for Blazor (`16.0.0`) & kein jQuery:**
  - Grids und Listen arbeiten über `Telerik.DataSource` (`DataSourceRequest` / `ToDataSourceResultAsync`) konsequent mit Server-Operationen (Paging, Sorting, Filtering, Grouping).
  - Responsives **Card-, Stack- & Grid-Layout-Framework** (`TelerikCard`, `TelerikStackLayout`, `TelerikGridLayout` inkl. `RowSpan`/`ColSpan` für Desktop & Mobile sowie passende Layout-TagHelper für Static-SSR-Views) und lokalisierte `ValidationMessage`.
  - Auth-/Identity-Flows (`/Account/*`, `/Account/Manage/*`) laufen über Static-SSR MVC Controllers/Views, damit `SignInManager` und externe OAuth-Challenges direkten Zugriff auf `HttpContext` & Cookies haben.
- **Globalisierung & Lokalisierung (`de-DE` / `en-US`):**
  - Durchgängig von Anfang an über `AddLocalization`, `RequestLocalizationOptions`, `.resx`-Ressourcen, `IStringLocalizer`, lokalisierte Validierungen und Sprachumschalter im Header.
- **Themes & Settings (`Yggdrasil.preferences`):**
  - `Light`, `Dark`, `System (Auto via prefers-color-scheme)` + **Custom Theme Builder** in `/Account/Manage`, FOUC-frei injiziert über CSS Custom Properties & Kendo Fluent Tokens.
- **TypeScript (`6.0.3` für volle `typescript-eslint`-Kompatibilität) & Vite 8:**
  - Saubere ES-Module unter `src/HydrantManager.Web/ClientApp/src/` mit Path-Aliases: `@core/*`, `@shared/*`, `@widgets/*`, `@features/*`, `@pages/*`, `@styles/*`.
  - Strukturierte, strikt typisierte Klassenarchitektur (`BasePageController`, `BaseApiController`, zentraler `HttpClient` mit einheitlichem Fehlerhandling, Timeouts, AbortController, Anti-Forgery-/Auth-Headern & W3C-Trace-Korrelation sowie modulare Utility-Funktionen).
  - Blazor bindet TypeScript-Module (z. B. MapLibre GL JS Karte, WebAuthn Passkeys, TOTP QR-Codes) über native ES-Module JS-Interop (`IJSObjectReference`) ein.
  - Keine jQuery-Nutzung; **ESLint 10 (`npm run lint`)** muss ohne Errors/Warnings durchlaufen (`no-explicit-any`, `consistent-type-imports`).
- **Karten-Stack:** **100 % kostenlos** – **MapLibre GL JS** + **OpenFreeMap** (Vektor-Tiles ohne API-Key) und perspektivisch OSRM/Valhalla für Routing.
- **Modulare SCSS-Architektur (`src/styles/`):**
  - Aufgebaut auf `@progress/kendo-theme-fluent` (SCSS) im modernen Card-Design (`abstracts/`, `base/`, `layouts/`, `components/`, `widgets/`, `features/` – jeweils mit `_index.scss`).
  - Kein Plain CSS für eigene Styles; Vite 8 Build inkl. Source Maps (`.map`) und `.vite/manifest.json` nach `wwwroot/dist/`.

---

## 5. Datenschutz (DSGVO), Auditierung, Tracing & Lizenzschutz
- **2-Stufen-DSGVO-Modell (Deutschland):**
  - **Stufe 1 — Default aktiv (Berechtigtes Interesse & rechtliche Pflicht, Art. 6 Abs. 1 lit. c/f DSGVO):** Revisionssicheres Fach-/Admin-Audit (`Munin` + `Yggdrasil` Temporal Tables), Security-Logs (Login/2FA/Passkey/Lockout), technische Fehlerdiagnose, transparente Registrierungs-Zustimmung (versioniert mit Zeitstempel in `Heimdall`), UI-Hinweise an auditierten Masken sowie PII-Pseudonymisierung bei Kontolöschung (unter Erhalt behördlicher Protokollkonsistenz). *Hinweistexte werden zunächst als klar markierte Platzhalter für die juristische Endprüfung gepflegt.*
  - **Stufe 2 — Explizites User-Opt-in (Einwilligung, Art. 6 Abs. 1 lit. a DSGVO):** Freiwilliges, detailliertes Browser-Klick-/UX-Tracing (`X-Diagnostic-Consent`, steuerbar & widerrufbar unter `/Account/Manage`) sowie Double-Opt-in für Selbstregistrierung und optionale E-Mails (`Hugin`).
- **Temporal-Referenz-Audit & Performance (1.000+ User):**
  - `Munin.access` speichert **keine** großen Datenkopien, sondern nur kompakte Referenzen (`EntityType`, `EntityId`, `TemporalSnapshotAtUtc`, `ActorUserId`, `TraceId`); bei Timeline-Inspektion rekonstruiert EF Core den damaligen Stand via `.TemporalAsOf(snapshotUtc)`.
  - `Munin`-Writes laufen asynchron im Batch über `System.Threading.Channels` ohne Request-Blockade.
- **End-to-End-Tracing (Client → Server → DB → Rückweg):**
  - W3C `traceparent` + `CorrelationId` korreliert Browser-Aktion, HTTP/Blazor, Mediator, Handler, SQL-Parameter und Rückweg nach Grafana LGTM mit automatischem **PII-Scrubbing (`[REDACTED]`)** und **Tail-Based Sampling** (100 % Detail-Trace bei Fehlern und Slow Requests).
- **Konfigurierbare Standard-Aufbewahrungsfristen (Defaults, durch Hangfire durchgesetzt):**
  - **30 Tage:** Detaillierte Diagnose- & Opt-in-Klick-Traces (Grafana Tempo/Loki).
  - **180 Tage:** Read-/Access-Logs (`Munin.access`).
  - **10 Jahre:** Revisionssicheres Write-/Admin-Audit & behördliche Prüfprotokolle (`Munin.audit`, `Yggdrasil`).
- **Telerik-Lizenzschutz, Datenbanken & Secrets:**
  - `telerik-license.txt`, `telerik-license.js`, `kendo-ui-license.txt` dürfen **niemals** in dieses öffentliche Repository committed werden (`.gitignore`).
  - Bestehende lokale Datenbanken (z. B. `HydrantManagerDb` auf `MSSQLLocalDB`) dürfen **niemals** ungefragt gelöscht oder überschrieben werden.
  - OAuth-/JWT-/SMTP-Secrets gehören ausschließlich in `dotnet user-secrets` oder Umgebungsvariablen – niemals in `appsettings.json`.

---

## 6. GitFlow, GitHub Issues, Branches & Commits (Deutsch)
- **Sprache:** Alle GitHub Issues, Pull-Request-Beschreibungen und Commit-Messages werden vollständig auf **Deutsch** verfasst.
- **Branches:**
  - `main`: produktive, stabile Releases.
  - `develop`: Haupt-Entwicklungsbranch.
  - `<typ>/<ticket-nr>` (nur Präfix + Ticketnummer ohne langen Slug, z. B. `feature/22`, `fix/18`, `chore/21`): für jedes GitHub-Issue von `develop` abzweigen (automatische Rider-/Jira-/GitHub-Zuordnung).
  - `release/<version>`: für Release-Vorbereitungen vor Merge in `main` und `develop`.
- **Commits & Pull Requests:**
  - **Commit-Format (verbindlich):** `<typ>(<bereich>): #<ticket-nr> Kurze Beschreibung auf Deutsch` (z. B. `feat(datenbanken): #22 Nordische 4-DB-Architektur eingerichtet`, `fix(telerik): #18 DataSource-Filter korrigiert`). Immer feingranular, keine riesigen Bulk-Commits.
  - **Issues & Hierarchien:** Native GitHub Sub-Issues, `blocked_by`-Abhängigkeiten, Labels & Milestones in `DrSalzstreuer/HydrantManager` konsequent pflegen.
  - **Pull Requests:** Feature-Branches werden per Pull Request gegen `develop` (Beschreibung auf Deutsch mit `Closes #<nr>` bzw. `Refs #<nr>`) via `--no-ff` (`gh pr merge --merge --delete-branch`) gemergt.
  - Hinweis für headless/agentische Terminals: Falls interaktive GPG-Pinentry-Abfragen blockieren, mit `git -c commit.gpgsign=false` committen.

---

## 7. Lokale Entwicklung (JetBrains Rider) & Pflicht-Verifikation
- **Kestrel Ports:** Direkt auf **`https://localhost:443`** und **`http://localhost:80`** (`src/HydrantManager.Web/Properties/launchSettings.json`) – **kein IIS Express**.
- **Rider Shared Run Configs:** `.run/`-Verzeichnis im Repo (`HydrantManager Full Dev`, `HydrantManager (HTTPS Debug)`, `HydrantManager (Release)`, `ClientApp Watch (Vite)`, `ClientApp Build (Vite)`, `ClientApp Lint (ESLint)`).
- **Vor jedem Abschluss / Pull Request auf `develop` verifizieren:**
  1. `cd src/HydrantManager.Web/ClientApp && npm run lint && npm run build`
  2. `dotnet build HydrantManager.slnx`
  3. `dotnet test HydrantManager.slnx --no-build`
  4. Bei Schema-Änderungen je betroffenem Kontext (`HeimdallDbContext`, `YggdrasilDbContext`, `MuninDbContext`, `HuginDbContext`): `dotnet ef migrations add <Name> --context <Context> ...` & `dotnet ef database update --context <Context> ...`
