# SonarQube status

## Configuration

- Scanner: **SonarScanner for .NET** (see [SonarQube.Analysis.xml](../SonarQube.Analysis.xml) and [scripts/run-sonar.ps1](../scripts/run-sonar.ps1)).
- **C#**: analyzed from `TaskManagement.slnx` projects under `src/` and `tests/`.
- **JavaScript**: analyzed from `client/` via `sonar.scanner.scanAll=true` when the scan runs from the repo root.
- Project key / name: `anjaam` / `Anjaam`.

## Live scan

**Blocked.** No SonarQube server credentials were available (`SONAR_HOST_URL` / `SONAR_TOKEN` unset). No analysis report was produced.

To run a scan when a server is available:

```powershell
$env:SONAR_HOST_URL = "http://localhost:9000"
$env:SONAR_TOKEN = "<token>"
.\scripts\run-sonar.ps1
```

Without those variables, the script exits 0 and prints that the live scan is blocked.
