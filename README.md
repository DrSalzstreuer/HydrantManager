# HydrantManager

ASP.NET Core **.NET 11** Web-Applikation zur Verwaltung von Hydranten auf einer interaktiven Karte, zur Planung und Abarbeitung von Wartungsrouten (Hydrantendienst) sowie zur Erstellung behördentauglicher Wartungsprotokolle.

## Architektur & Tech-Stack

- **Backend:** .NET 11 (C#), Pragmatische Clean Architecture + Lightweight DDD & CQRS
  - `HydrantManager.Domain`: Entities, Aggregate Roots, Value Objects, Factories, Fluent Builders, Result Pattern, Domain Events
  - `HydrantManager.Application`: CQRS Commands/Queries (`Mediator.SourceGenerator`), `FluentValidation`, `Riok.Mapperly`, 3-Wege-Merge-Konflikterkennung, RBAC-Rollen/Claims
  - `HydrantManager.Infrastructure`: EF Core 11 Code First (SQL Server), ASP.NET Core Identity (inkl. TOTP 2FA, Passkeys Schema v3, Google/Microsoft OAuth), `IFileStorageService`, Protokoll-Generator
  - `HydrantManager.Web`: **Blazor Web App (InteractiveServer)** + **Telerik UI for Blazor (`16.0.0`)** (ohne jQuery) sowie Static-SSR Identity-/Self-Service-Endpunkte
- **Frontend:**
  - **TypeScript 6.0.3** (für volle `typescript-eslint` + IDE-Kompatibilität) + **Vite 8** + **ESLint 10** (gebündelt, minifiziert, Source Maps in `wwwroot/dist`)
  - **Modulare SCSS-Architektur** (`abstracts/`, `base/`, `layouts/`, `components/`, `widgets/`, `features/`) auf Basis von `@progress/kendo-theme-fluent`
  - **MapLibre GL JS** + **OpenFreeMap** (100 % kostenlos, ohne API-Key)
  - **PWA** (Web App Manifest + Service Worker)
- **Tooling & Qualität:**
  - `global.json` (`.NET SDK 11.0.100`), Central Package Management inkl. `CentralPackageTransitivePinningEnabled`, strikte C#-Nullability (`WarningsAsErrors`) & `.editorconfig`
  - `.NET 11 Tiered JIT + Dynamic PGO` (optional `PublishReadyToRun` für Release; Native AOT ist wegen Blazor/MVC/Telerik/EF Core nicht eingesetzt)

## Voraussetzungen & HTTPS-Dev-Zertifikat

- [.NET 11 SDK](https://dotnet.microsoft.com/) (`11.0.100`+)
- SQL Server / SQL Server LocalDB (`MSSQLLocalDB`)
- Node.js 22+ / 24+ & npm
- Telerik NuGet Feed (`https://nuget.telerik.com/v3/index.json`)
- Lokales HTTPS-Zertifikat für `https://localhost:443` vertrauen:
  ```powershell
  dotnet dev-certs https --trust
  ```

## Telerik-Lizenz einrichten

Die Telerik-Lizenzdatei darf **nicht** in dieses öffentliche Repository eingecheckt werden (sie steht in `.gitignore`).

1. Lege deine `telerik-license.txt` im Projekt-Root oder unter `src/HydrantManager.Web/telerik-license.txt` ab (alternativ Umgebungsvariable `TELERIK_LICENSE`).

## JetBrains Rider & Lokal starten

Im Verzeichnis `.run/` liegen freigegebene Rider Run-Konfigurationen (reines Kestrel auf `https://localhost:443` und `http://localhost:80` – **kein IIS Express**):
- **`HydrantManager Full Dev`** *(Empfohlen)*: Startet parallel `ClientApp Watch (Vite)` + `HydrantManager (HTTPS Debug)` inkl. Browser-Start.
- **`HydrantManager (HTTPS Debug)`** / **`HydrantManager (Release)`**
- **`ClientApp Build (Vite)`** / **`ClientApp Watch (Vite)`** / **`ClientApp Lint (ESLint)`**

### Per Terminal

```powershell
# 1. Frontend installieren, linten & bauen
cd src/HydrantManager.Web/ClientApp
npm install
npm run lint
npm run build
cd ../../..

# 2. Datenbank migrieren (SQL Server LocalDB)
dotnet tool restore
dotnet ef database update --project src/HydrantManager.Infrastructure --startup-project src/HydrantManager.Web

# 3. Build & Tests ausführen
dotnet build HydrantManager.slnx
dotnet test HydrantManager.slnx --no-build

# 4. Web-App auf https://localhost:443 starten
dotnet run --project src/HydrantManager.Web --launch-profile "HydrantManager (HTTPS)"
```

## GitFlow-Konvention

- `main`: produktive Releases
- `develop`: Integrations-Branch
- `feature/<name>`: Feature-Branches von `develop`, kleine thematische Commits, `--no-ff`-Merge zurück in `develop`
- `release/<version>`: Release-Vorbereitung vor Merge in `main` und `develop`

## Standard-Admin (Development-Seed)

Beim Start in `Development` werden automatisch Demo-Konten angelegt:
- **Admin:** `admin@hydrantmanager.local` / `Admin123!`
- **Hydrantendienst:** `dienst1@hydrantmanager.local` / `Dienst123!`
