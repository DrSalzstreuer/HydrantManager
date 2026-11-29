# REST-API, Versionierung, PATCH, Idempotenz & Security (`docs/ai/rest-api-and-security.md`)

## 1. Sprach- & Dokumentationspflichten
- Alle **öffentlichen** REST-Controller, Endpunkte, Request-/Response-Contracts, Enums und `ProblemDetails`-Fehlercodes müssen **zu 100 % auf Englisch** über XML-Summaries (`<summary>`, `<param>`, `<returns>`, `<response code="...">`) dokumentiert werden (`<GenerateDocumentationFile>true</GenerateDocumentationFile>`).
- Data Annotations (`[Required]`, `[Range]`, `[StringLength]`) und `[ProducesResponseType]` konsequent pflegen.
- **Interne** Klassen (Handler, Validators, Domain, Infrastructure, Tests) bleiben englisch benannt; Kommentare & XML-Summaries dürfen dort auf **Deutsch** verfasst werden.

## 2. OpenAPI 3.1, Scalar & FluentValidation-Export
- OpenAPI-Spezifikation über `Microsoft.AspNetCore.OpenApi` + interaktive Oberfläche via `Scalar.AspNetCore` (`/scalar/v1`, `/scalar/v2`, ...).
- `FluentValidationSchemaTransformer` (`IOpenApiSchemaTransformer`) überträgt `AbstractValidator<T>`-Regeln (Längen, Ranges, Pflichtfelder, Regex, Custom Rules) automatisch in die generierten OpenAPI-Schemas.

## 3. API-Versionierung & Expand/Contract
- Paketfamilie `Asp.Versioning.Mvc` + `Asp.Versioning.OpenApi` (Route `/api/v{version:apiVersion}/...`, Header `api-supported-versions` & `Sunset`).
- Mindestens **2–3 parallele Major-Versionen** pflegbar halten: eigene `Contracts/V1/`, `Contracts/V2/` inkl. eigener Mapperly-Mapper, die intern auf denselben Domain-/DB-Stand abbilden (**Expand & Contract** ohne Datenbank-Duplikation).

## 4. Saubere Adapter-Trennung (Externe REST-API vs. Telerik UI)
- **Externe REST-API (`/api/v1/hydrants`, `/api/v1/routes`, ...):** Rein standardkonformes REST + JWT Bearer Auth.
- **Telerik-/Kendo-Adapter:** Dedizierte `DataSourceRequest` / `ToDataSourceResultAsync`-Endpunkte bzw. Blazor-`OnRead`-Adapter für Server-Paging/Sorting/Filtering/Grouping — getrennt von den Standard-REST-Routen, aber ebenfalls vollständig auf Englisch dokumentiert.

## 5. Datensparsame Partial Updates (`PATCH` RFC 7396) & Optimistic Concurrency
- Für alle Änderungsmasken der eigenen UI sowie für externe API-Clients ist **`PATCH`** mit `Content-Type: application/merge-patch+json` (**RFC 7396**) Standard (`PUT` bleibt zusätzlich für Voll-Ersetzungen externer Clients erhalten).
- Request-Contracts nutzen `Optional<T>` (`IsSpecified` + `Value`), um **weggelassene Felder** sauber von **explizitem `null` (Feld löschen)** und **neuem Wert** zu unterscheiden.
- Kombination mit `If-Match` / `RowVersion` (`ThreeWayMergeDetector`) für konfliktfreies Parallel-Editing.

## 6. Idempotenz (`Idempotency-Key`, UUIDv7)
- Alle schreibenden Requests (`POST`, `PUT`, `PATCH`) akzeptieren bzw. verlangen einen Client-generierten `Idempotency-Key` (`UUIDv7`).
- `IdempotencyBehavior` in der Mediator-Pipeline prüft einen persistenten `IdempotencyRecords`-Speicher:
  - Gleicher Key + gleicher Payload-Hash → gespeicherte Antwort erneut liefern (`Idempotent-Replayed: true`), **keine** Doppelausführung.
  - Gleicher Key + abweichender Payload-Hash → `422 Unprocessable Entity` (`ProblemDetails`).
  - TTL-Cleanup erfolgt automatisch über Hangfire in `Hugin`.

## 7. HTTP-Security-Hardening (CSP & Anti-XSRF)
- **Strict CSP Level 3 mit per-Request-Nonce:** Angepasst für Blazor InteractiveServer (`connect-src 'self' wss:`), MapLibre GL JS (`worker-src 'self' blob:`, `https://tiles.openfreemap.org`) und Telerik UI (`style-src 'self' 'nonce-...'` bzw. kontrollierte Token-Styles) — zunächst per Report-Only validieren, danach aktiv durchsetzen.
- **Anti-XSRF:** Cookie-Flows (MVC `/Account/*` & Blazor) nutzen `__Host-`-Cookies, `SameSite=Lax`/`Strict` und `RequestVerificationToken`-Validierung; externe `/api/v*`-Clients nutzen zustandsloses JWT Bearer Auth (ohne Cookies).
- **Pflicht-Header:** `X-Content-Type-Options: nosniff`, `frame-ancestors 'none'`, `Referrer-Policy: strict-origin-when-cross-origin`, `Permissions-Policy` (z. B. `geolocation=(self)`), HSTS.
