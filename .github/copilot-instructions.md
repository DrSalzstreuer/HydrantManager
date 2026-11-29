# GitHub Copilot Instructions – HydrantManager

Verbindliche Gesamt-Leitlinien stehen in [AGENTS.md](../AGENTS.md). Die wichtigsten Regeln in Kurzform:

1. **Architektur & Sprache:**
   - .NET 11 (Clean Architecture + Lightweight DDD + CQRS mit `Mediator.SourceGenerator`, `Riok.Mapperly`, `FluentValidation`, `Result`/`Result<TValue>`).
   - Strikte **File-per-Type**-Regel in C# (einzige Ausnahmen: `Result.cs`, `Permissions.cs`).
   - 4 nordische SQL-Server-Datenbanken: `Heimdall` (Identity/Tenants/Security), `Yggdrasil` (Fachdomäne/Temporal History/User-Themes), `Munin` (Write-/Read-Audit & Timeline), `Hugin` (Hangfire/Mail-Outbox). OpenTelemetry exportiert an Grafana LGTM (keine 5. SQL-DB).
   - **Öffentliche REST-API (`/api/v*/**`) & Kendo-Adapter:** 100 % englische XML-Summaries, Data Annotations, FluentValidation → OpenAPI, `PATCH` (RFC 7396 `Optional<T>`), `Idempotency-Key` (UUIDv7) und strikte Adapter-Trennung.
   - **Interner Code & Tests:** Code-Identifier Englisch; interne Kommentare/XML-Doku auf Deutsch; Tests mit englischen Methodennamen + deutscher XML-Summary **und** `[Fact(DisplayName = "...")]`.
2. **TDD, Style & Verifikation:**
   - Red → Green → Refactor (Details: `docs/ai/testing-tdd.md`).
   - Immer sprechende Namen (keine Ein-Buchstaben-Aliase in SCSS/TS/C#).
   - Frontend: Telerik UI for Blazor (`16.0.0`), kein jQuery, TypeScript `6.0.3`, Vite 8, Prettier + ESLint 10.
   - Vor Abschluss immer ausführen:
     - `cd src/HydrantManager.Web/ClientApp && npm run format:check && npm run lint && npm run build`
     - `dotnet build HydrantManager.slnx && dotnet test HydrantManager.slnx --no-build`
3. **GitFlow:** Branches `<typ>/<ticket-nr>`, deutsche Commit-Messages (`<typ>(<bereich>): #<ticket-nr> Beschreibung`), deutsche PRs gegen `develop`. Niemals `telerik-license.*` oder Secrets committen.
