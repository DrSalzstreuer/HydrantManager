# AGENTS.md – HydrantManager Leitlinien für KI-Agenten

Dieses Dokument definiert die verbindlichen Architektur-, Code-, Security- und Git-Regeln für die Weiterentwicklung von **HydrantManager**.

---

## 1. Projektziel & Fachdomäne
- **HydrantManager** verwaltet Hydranten (Stammdaten, Geo-Koordinaten, Typ/Status, technische Kennwerte) auf einer interaktiven Karte.
- **Hydrantendienst & Wartung:** Wartungspläne mit Versionierten Checklisten-Templates, Tagesrouten mit zugewiesenen Benutzergruppen, Vor-Ort-Prüfungen inkl. Checklisten-Antworten, Foto-Upload (`IFileStorageService`) und behördentauglichem Protokoll-Export (`IInspectionPdfGenerator`).
- **Parallelbearbeitung & Konfliktauflösung:** Optimistic Concurrency (`RowVersion`) + 3-Wege-Merge-Erkennung (`ThreeWayMergeDetector`) + Echtzeit-Bearbeitungshinweise.
- **Sicherheit:** ASP.NET Core Identity (Schema v3) mit feingranularem Claim-basiertem Rollen-/Rechtesystem (`SystemRoles`, `Permissions`), TOTP-2FA + Recovery Codes, WebAuthn-Passkeys, optionalem Google/Microsoft-OAuth und User-Self-Service (`/Account/Manage`).

---

## 2. Backend-Architektur (.NET 11 / C#)
- **Architekturstil:** Pragmatische Clean Architecture + Lightweight DDD + CQRS (`Domain` → `Application` → `Infrastructure` → `Web`).
  - Keine künstlichen Generic-Repository-Wrapper über EF Core; `IApplicationDbContext` wird direkt in Handlern genutzt.
  - **Multi-DbContext & SQL-Schemas (`Infrastructure`):** Saubere Trennung zwischen `IdentityAppDbContext` (Schema `identity`, optional über separaten `IdentityConnection`-String in eine dedizierte Sicherheits-DB auslagerbar) und `HydrantDbContext` (Schemas `hydrants`, `maintenance`, `inspections`). Jeder DbContext führt eine eigene `__EFMigrationsHistory` in seinem Standardschema (`identity` bzw. `hydrants`).
  - Queries nutzen `AsNoTracking()` und projizieren direkt auf DTOs.
  - Schreibende Operationen laufen über Domain-Entities, Value Objects, statische Factories (`Create(...)`) und Fluent Builders (`*Builder`).
- **Verbindliche Libraries (OSS, außer Telerik UI):**
  - CQRS / Mediator: `Mediator.SourceGenerator` + `Mediator.Abstractions` (**kein** kommerzielles MediatR).
  - Mapping: `Riok.Mapperly` (**kein** kommerzielles AutoMapper) — Source-generierte Mapper-Klassen pro Feature (`[Mapper]`), optional mit `IQueryable<TDto>`-Projektionsmethoden statt Runtime-Reflection-Profilen.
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
  - **JIT / ReadyToRun statt Native AOT:** Wegen Blazor InteractiveServer, ASP.NET Core Identity UI, EF Core und Telerik UI for Blazor ist `PublishAot` nicht unterstützt. Stattdessen setzen wir auf Source Generators + `sealed` + `.NET 11 Tiered JIT (Dynamic PGO)` und optional `PublishReadyToRun` für Release-Publish.

---

## 3. Web-UI, Blazor, TypeScript & SCSS
- **UI-Framework:** **Blazor Web App (.NET 11, InteractiveServer)** mit **Telerik UI for Blazor (`16.0.0`)** – **kein jQuery**.
  - Auth-/Identity-Flows (`/Account/*`, `/Account/Manage/*`) laufen über Static-SSR MVC Controllers/Views, damit `SignInManager` und externe OAuth-Challenges direkten Zugriff auf `HttpContext` & Cookies haben.
- **TypeScript (`6.0.3` für volle `typescript-eslint`-Kompatibilität) & Vite 8:**
  - Saubere ES-Module unter `src/HydrantManager.Web/ClientApp/src/` mit Path-Aliases: `@core/*`, `@shared/*`, `@widgets/*`, `@features/*`, `@pages/*`, `@styles/*`.
  - Blazor bindet TypeScript-Funktionen (z. B. MapLibre GL JS Karte, WebAuthn Passkeys, TOTP QR-Codes) über native ES-Module JS-Interop (`IJSObjectReference`) ein.
  - Keine jQuery-Nutzung im eigenen Client-Code; HTTP über `Axios` (`@core/http`), DOM-Helfer nur typisiert in `@core/dom`.
  - **ESLint 10 (`npm run lint`)** muss ohne Errors/Warnings durchlaufen (`no-explicit-any`, `consistent-type-imports`).
- **Karten-Stack:** **100 % kostenlos** – **MapLibre GL JS** + **OpenFreeMap** (Vektor-Tiles ohne API-Key) und perspektivisch OSRM/Valhalla für Routing.
- **Modulare SCSS-Architektur (`src/styles/`):**
  - Aufgebaut auf `@progress/kendo-theme-fluent` (SCSS) mit modernem Card-Design.
  - Struktur: `abstracts/`, `base/`, `layouts/`, `components/`, `widgets/`, `features/` – jeweils mit `_index.scss` (`@forward`) gebündelt.
  - Kein Plain CSS für eigene Styles; Bundle wird über Vite 8 minifiziert inkl. Source Maps (`.map`) und `.vite/manifest.json` nach `wwwroot/dist/` gebaut.

---

## 4. Sicherheit, Lizenzen & Datenbanken
- **Telerik-Lizenzschutz:** Dateien wie `telerik-license.txt`, `telerik-license.js`, `kendo-ui-license.txt` dürfen **niemals** in dieses öffentliche Repository committed werden (siehe `.gitignore`).
- **Datenbanken:** Bestehende lokale Datenbanken (z. B. eine ältere `HydrantManagerDb` auf `MSSQLLocalDB`) dürfen **niemals** ungefragt gelöscht oder überschrieben werden. Für lokale Entwicklung wird `HydrantManager_Dev` verwendet.
- **OAuth-Secrets:** Google-/Microsoft-ClientIds und -Secrets gehören ausschließlich in `dotnet user-secrets` oder Umgebungsvariablen – niemals in `appsettings.json` einchecken.

---

## 5. GitFlow, GitHub Issues & Pull Requests
- **Branches:**
  - `main`: produktive, stabile Releases.
  - `develop`: Haupt-Entwicklungsbranch.
  - `feature/<issue-nr>-<slug>`: für jedes GitHub-Issue von `develop` abzweigen.
  - `release/<version>`: für Release-Vorbereitungen vor Merge in `main` und `develop`.
- **Issues, Commits & Pull Requests:**
  - **GitHub Issues:** Jede neue Aufgabe / jedes Feature erhält vorab ein GitHub Issue in `DrSalzstreuer/HydrantManager`.
  - **Commits:** Immer feingranular und feature-bezogen (Conventional Commits wie `feat(domain): ...`, `refactor(application): ...`, `style(scss): ...`, `test(...): ...`, `chore(...): ...`). Keine riesigen Bulk-Commits.
  - **Pull Requests:** Feature-Branches werden per Pull Request gegen `develop` (mit `Closes #<nr>` in der PR-Beschreibung) via `--no-ff` (`gh pr merge --merge --delete-branch`) gemergt; danach den lokalen Feature-Branch löschen.
  - Hinweis für headless/agentische Terminals: Falls interaktive GPG-Pinentry-Abfragen blockieren, mit `git -c commit.gpgsign=false` committen.

---

## 6. Lokale Entwicklung (JetBrains Rider) & Pflicht-Verifikation
- **Kestrel Ports:** Direkt auf **`https://localhost:443`** und **`http://localhost:80`** (`src/HydrantManager.Web/Properties/launchSettings.json`) – **kein IIS Express**.
- **Rider Shared Run Configs:** `.run/`-Verzeichnis im Repo (`HydrantManager Full Dev`, `HydrantManager (HTTPS Debug)`, `HydrantManager (Release)`, `ClientApp Watch (Vite)`, `ClientApp Build (Vite)`, `ClientApp Lint (ESLint)`).
- **Vor jedem Abschluss / Pull Request auf `develop` verifizieren:**
  1. `cd src/HydrantManager.Web/ClientApp && npm run lint && npm run build`
  2. `dotnet build HydrantManager.slnx`
  3. `dotnet test HydrantManager.slnx --no-build`
  4. Bei Schema-Änderungen (je betroffenem Kontext `IdentityAppDbContext` oder `HydrantDbContext`): `dotnet ef migrations add <Name> --context <Context> ...` & `dotnet ef database update --context <Context> ...`
