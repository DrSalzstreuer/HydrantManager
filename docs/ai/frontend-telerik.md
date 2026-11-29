# Frontend, Telerik UI, Layouts, i18n & Themes (`docs/ai/frontend-telerik.md`)

## 1. 100 % Telerik UI for Blazor (`16.0.0`) & kein jQuery
- Alle datenintensiven Tabellen/Listen nutzen `TelerikGrid` mit `OnRead` und **`Telerik.DataSource`** (`DataSourceRequest` / `ToDataSourceResultAsync`) für Server-Paging, Sorting, Filtering und Grouping.
- Kein jQuery im gesamten Projekt.
- Static-SSR Razor-Views bleiben gezielt für `/Account/*` und `/Account/Manage/*` reserviert (`HttpContext` für `SignInManager`, Passkeys & OAuth).

## 2. Card-, Stack- & Grid-Layout-Framework + i18n + Themes
- Responsives Layout-System rund um `TelerikCard`, `TelerikStackLayout` und `TelerikGridLayout` (`RowSpan`/`ColSpan` für Desktop & Mobile) sowie passende Layout-TagHelper für Static-SSR-Views.
- **Globalisierung (`de-DE` / `en-US`):** `.resx`-Ressourcen, `IStringLocalizer`, lokalisierte `ValidationMessage`-Ausgaben und Sprachumschalter im Header ab Start konsequent pflegen.
- **User-Themes (`Yggdrasil.preferences`):** `System` (`prefers-color-scheme`), `Light`, `Dark` + Custom Theme Builder unter `/Account/Manage`, FOUC-frei injiziert via CSS Custom Properties + Kendo Fluent Tokens.

## 3. TypeScript `6.0.3` & Vite 8 Architektur
- TypeScript `6.0.3` (erforderlich wegen `typescript-eslint` `>=4.8.4 <6.1.0`).
- Strukturierte Klassen & Interfaces unter `ClientApp/src/`:
  - `BasePageController`: UI-Lifecycle, Event-Wiring, Validierungs-/Statusfeedback.
  - `BaseApiController`: typsichere Backend-Aufrufe (inkl. `PATCH` RFC 7396 & Telerik `DataSourceRequest`/`DataSourceResult`).
  - Zentraler `HttpClient`: Timeouts, `AbortController`, einheitliches Fehlerhandling, `Idempotency-Key` (UUIDv7), Anti-Forgery-/Bearer-Header & W3C-Trace-Korrelation (`traceparent`).
  - Wiederverwendbare Utility-Module (kein Duplikatcode).
- Blazor bindet Browser-Funktionen (z. B. MapLibre + OpenFreeMap, WebAuthn Passkeys, TOTP QR) über native ES-Module (`IJSObjectReference`) ein.

## 4. SCSS- & Code-Style-Regeln
- Aufbau auf `@progress/kendo-theme-fluent` unter `ClientApp/src/styles/` (`abstracts/`, `base/`, `layouts/`, `components/`, `widgets/`, `features/` – jeweils mit `_index.scss`).
- **Pflicht zu sprechenden Namen:** Immer `@use '../abstracts' as abstracts;` oder `@use './variables' as variables;` — **niemals** Ein-Buchstaben-Aliase (`as a`, `as v`).
- Vor jedem PR prüfen: `cd src/HydrantManager.Web/ClientApp && npm run format:check && npm run lint && npm run build`.
