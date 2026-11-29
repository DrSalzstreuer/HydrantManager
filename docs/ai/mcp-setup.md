# MCP-Server-Setup (`docs/ai/mcp-setup.md`)

Das Repository enthält eine deklarative Client-Vorlage in [`.mcp.json`](../../.mcp.json) **ohne Secrets** (`${...}`-Umgebungsvariablen). Jeder KI-Client (Antigravity, Claude Code, Cursor, Windsurf, Copilot) kann diese Server nutzen.

## 1. In `.mcp.json` vorkonfigurierte Server
| Server | Zweck für KI-Agenten | Voraussetzungen / Env |
| :--- | :--- | :--- |
| **`context7`** | Aktuelle Original-Doku für .NET 11, EF Core, Telerik, MapLibre, OpenAPI, Scalar, Vitest, Playwright direkt nachschlagen (verhindert Halluzinationen) | `npx` (kein Token zwingend nötig) |
| **`github`** | Issues, Sub-Issues, `blocked_by`, Labels, Milestones & Pull Requests auf `DrSalzstreuer/HydrantManager` verwalten | `GITHUB_PERSONAL_ACCESS_TOKEN` lokal setzen (oder lokal `gh` CLI nutzen) |
| **`playwright`** | Automatisierte Browser-Verifikation & E2E-Tests gegen `https://localhost:443` | Node.js / `npx` |

## 2. Empfohlene optionale lokale Server (nicht in `.mcp.json` hart verdrahtet)
- **JetBrains Rider MCP Server (`refactoring-mcp`):** Ermöglicht semantische Roslyn-/PSI-Symbol-Umbenennungen (`safe-rename`), `finding-tests` und IDE-Inspektionen, während Rider geöffnet ist.
- **Read-Only SQL Server / LocalDB MCP:** Für Schema-Inspektion auf `HydrantManager_Dev` (nur `db_datareader`-Rechte; niemals mit Schreibrechten und niemals gegen eine bestehende `HydrantManagerDb`!).
- **Grafana MCP (ab Milestone `M4`):** Zum Abfragen von OTLP-Traces, Metriken und Loki-Logs direkt durch Diagnose-Agenten.

> **Sicherheitshinweis:** Niemals echte Tokens, ConnectionStrings mit Passwörtern oder `telerik-license.*` in `.mcp.json` oder in dieses öffentliche Repository eintragen.
