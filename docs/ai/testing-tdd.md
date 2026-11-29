# Test-Driven Development (TDD) & Test-Stack (`docs/ai/testing-tdd.md`)

## 1. Verbindlicher TDD-Zyklus (Red → Green → Refactor)
Jedes neue Feature und jeder Bugfix folgt strikt:
1. **Red:** Zuerst einen aussagekräftigen Test schreiben, der das gewünschte Verhalten beschreibt und fehlschlägt.
2. **Green:** Minimale, saubere Produktionsimplementierung schreiben, bis der Test grün ist.
3. **Refactor:** Code, Lesbarkeit, Dokumentation und Formatierung bereinigen, ohne Tests zu brechen.

## 2. Benennung & Lesbarkeit von Tests (Pflicht!)
Damit jede Test-Suite für Menschen in JetBrains Rider, `dotnet test` und CI-Reports sofort verständlich ist:
- **Testklassen & Testmethoden (C#):** Englische Methodennamen im klaren Muster (z. B. `Handle_ShouldReturnConflict_WhenRowVersionDiffers`), **kombiniert** mit:
  1. Deutscher **XML-Summary** (`/// <summary>...</summary>`), und
  2. explizitem deutschem **`DisplayName`** (`[Fact(DisplayName = "Speichert Hydranten nicht erneut, wenn RowVersion veraltet ist")]` bzw. `[Theory(DisplayName = "...")]`).
- **Frontend-Tests (TypeScript):** Englische Symbol-/Dateinamen, deutsche `describe(...)` / `it(...)`-Beschreibungen.
- **Assertions:** Ausschließlich **`Shouldly`** in C# (**kein** FluentAssertions).

## 3. Test-Pyramide & Tools im Tech-Stack
| Ebene | Server (.NET 11) | Client (TypeScript 6 / Blazor) |
| :--- | :--- | :--- |
| **Unit-Tests** | `xUnit` + `Shouldly` + `NSubstitute` (`HydrantManager.Domain.Tests`, `HydrantManager.Application.Tests`) | `Vitest` + `happy-dom` (PageController, ApiController, HttpClient, Passkey-Client, Utilities) |
| **Komponenten-Tests** | `bUnit` (Blazor- & Telerik-Komponenten inkl. i18n, Validierung & JS-Interop-Mocks) | — |
| **Integrations-Tests** | `Testcontainers.MsSql` (echter SQL Server für Schemas, Temporal Tables, Global Query Filters, `RowVersion`) + `WebApplicationFactory` (API-Versionierung, `PATCH`, Idempotenz, CSP-Header, Auth) | `MSW` (Mock Service Worker für API-/Retry-/Fehlerpfade) |
| **E2E-Tests** | ← | `Playwright` (kritische User-Journeys auf Desktop & Mobile: Login/Passkey, Karte, Wartungsroute, `/Account/Manage`) |

## 4. Test-Befehle
- Backend: `dotnet test HydrantManager.slnx --no-build`
- Client Unit-Tests (sobald eingerichtet): `cd src/HydrantManager.Web/ClientApp && npm run test`
