# Datenschutz (DSGVO), Auditierung & Observability (`docs/ai/gdpr-and-observability.md`)

## 1. 2-Stufen-DSGVO-Modell (Deutschland)
- **Stufe 1 — Default aktiv (Art. 6 Abs. 1 lit. c / f DSGVO):**
  - Revisionssicheres Fach- & Admin-Audit (`Munin` + `Yggdrasil` Temporal Tables), Security-Logs (Login, 2FA, Passkey, Lockout) und technische Fehlerdiagnose ohne Personen-Klick-Profilierung.
  - Versionierte Datenschutz-/Audit-Kenntnisnahme bei Registrierung in `Heimdall`.
  - Dezente Hinweisbanner in auditierten Masken (*Rechtstexte vor Go-Live juristisch prüfen lassen*).
  - PII-Pseudonymisierung bei Kontolöschung unter Wahrung behördlicher Protokollkonsistenz.
- **Stufe 2 — Explizites User-Opt-in (Art. 6 Abs. 1 lit. a DSGVO):**
  - Detailliertes Browser-Klick-/UX-Tracing nur bei aktivem User-Opt-in (`X-Diagnostic-Consent`, steuerbar & widerrufbar unter `/Account/Manage`).
  - Double-Opt-in per E-Mail (`Hugin`) für Selbstregistrierung und optionale Benachrichtigungen.

## 2. Performantes Audit für 1.000+ User (Temporal-Referenz-Audit)
- `Munin.audit`: Kompakte Feld-Diffs (nur geänderte Spalten) inkl. Admin-Aktionen (Passwort-Reset, Rollen-/Org-Änderung).
- `Munin.access`: **Keine großen Datenkopien!** Nur kompakte Referenzen (`EntityType`, `EntityId`, `TemporalSnapshotAtUtc`, `ActorUserId`, `TraceId`). Bei Einsicht in der Timeline rekonstruiert EF Core per `.TemporalAsOf(snapshotUtc)` exakt den historischen Zustand aus `Yggdrasil.history`.
- `Munin`-Writes laufen **asynchron im Batch** über `System.Threading.Channels`, um Requests nicht zu blockieren.

## 3. End-to-End-Tracing & Grafana LGTM
- W3C `traceparent` + `CorrelationId` verbindet Browser-Aktion → HTTP/Blazor → Mediator → Handler → SQL-Parameter → Rückweg in **Grafana LGTM** (Tempo, Prometheus, Loki — **keine 5. SQL-DB!**).
- **Tail-Based Sampling:** Standardbetrieb schlank gesampelt; bei Fehlern/Exceptions oder Slow Requests 100 % voller Trace.
- **PII-Scrubbing:** Tokens, Passwörter, 2FA-/Recovery-Codes werden vor dem Export durch `[REDACTED]` ersetzt.

## 4. Konfigurierbare Aufbewahrungsfristen (Defaults via Hangfire)
- **30 Tage:** Detaillierte Diagnose- & Opt-in-Klick-Traces (Grafana Tempo/Loki)
- **180 Tage:** Read-/Access-Logs (`Munin.access`)
- **10 Jahre:** Revisionssicheres Fach-/Admin-Audit & behördliche Prüfprotokolle (`Munin.audit`, `Yggdrasil`)
