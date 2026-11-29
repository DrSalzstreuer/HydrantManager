# GitFlow, GitHub Issues, Hooks & CI (`docs/ai/git-and-github.md`)

## 1. Verbindliche Sprache & Branch-Schema
- **Sprache:** Alle GitHub Issues, Pull-Request-Beschreibungen und Commit-Messages werden auf **Deutsch** verfasst.
- **Branches:**
  - `main`: produktive, stabile Releases.
  - `develop`: Haupt-Entwicklungsbranch (Ziel aller Feature-/Fix-PRs).
  - `<typ>/<ticket-nr>` (nur Präfix + Issue-Nummer ohne langen Slug, z. B. `feature/22`, `fix/18`, `chore/38`) für die direkte Rider-/GitHub-Zuordnung.
  - `release/<version>`: Release-Vorbereitung vor Merge in `main` und `develop`.

## 2. Commit-Format & optionaler lokaler Git-Hook
- **Format:** `<typ>(<bereich>): #<ticket-nr> Kurze Beschreibung auf Deutsch`
  - Gültige Typen: `feat`, `fix`, `docs`, `style`, `refactor`, `perf`, `test`, `build`, `ci`, `chore`.
  - Beispiel: `feat(datenbanken): #22 Nordische 4-DB-Architektur eingerichtet`
- **Commit-Hook aktivieren (einmalig lokal empfohlen):**
  ```powershell
  git config core.hooksPath .githooks
  ```
  `.githooks/commit-msg` prüft das Format vor jedem Commit automatisch (lässt `Merge ...` und `Revert ...` durch).
- **Headless / GPG:** Falls ein Terminal bei GPG-Pinentry hängt, mit `git -c commit.gpgsign=false commit ...` arbeiten.

## 3. GitHub Issues, Hierarchien & Pull Requests
- Repository: `DrSalzstreuer/HydrantManager` (public).
- Native **Sub-Issues**, **`blocked_by`-Abhängigkeiten**, Labels und Milestones pflegen.
- Immer **feingranulare Commits** pro Teilaufgabe erstellen (keine Bulk-Commits).
- Feature-Branches immer per Pull Request (Beschreibung auf Deutsch mit `Closes #<nr>` / `Refs #<nr>`) via `--no-ff` (`gh pr merge --merge --delete-branch`) in `develop` mergen und Issues nach Merge in `develop` sauber schließen.
- GitHub Actions CI-Vorlage ([docs/ai/ci.workflow.yml](ci.workflow.yml)): Prüft automatisch `ClientApp` (`format:check`, `lint`, `build`) und `.NET 11` (`Domain.Tests`, `Application.Tests`; optional mit `TELERIK_NUGET_API_KEY` die volle Solution). Zur Aktivierung einmalig `gh auth refresh -h github.com -s workflow` ausführen und die Datei nach `.github/workflows/ci.yml` kopieren/verschieben.
