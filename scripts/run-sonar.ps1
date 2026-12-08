#Requires -Version 5.1
<#
.SYNOPSIS
  Run SonarScanner for .NET against this repo (C# solution + client JavaScript).

.DESCRIPTION
  Requires SONAR_HOST_URL and SONAR_TOKEN. When either is missing, prints that
  the live scan is blocked and exits 0 so configuration work is not blocked.

  Run from anywhere; the script resolves the repository root.
#>
$ErrorActionPreference = "Stop"

$repoRoot = Resolve-Path (Join-Path $PSScriptRoot "..")
Set-Location $repoRoot

$hostUrl = [Environment]::GetEnvironmentVariable("SONAR_HOST_URL")
$token = [Environment]::GetEnvironmentVariable("SONAR_TOKEN")

if ([string]::IsNullOrWhiteSpace($hostUrl) -or [string]::IsNullOrWhiteSpace($token)) {
    Write-Host "SonarQube live scan blocked: SONAR_HOST_URL and/or SONAR_TOKEN are not set (no server credentials)."
    Write-Host "Scanner config is present (SonarQube.Analysis.xml). Install a SonarQube server, set the env vars, and re-run this script to produce a report."
    exit 0
}

Write-Host "Ensuring dotnet-sonarscanner tool is available..."
$toolList = & dotnet tool list -g 2>$null
if ($toolList -notmatch "dotnet-sonarscanner") {
    & dotnet tool install --global dotnet-sonarscanner
    if ($LASTEXITCODE -ne 0) {
        throw "Failed to install dotnet-sonarscanner."
    }
}

Write-Host "Starting SonarScanner begin (C# + JavaScript via scanAll)..."
& dotnet sonarscanner begin `
    /k:"anjaam" `
    /n:"Anjaam" `
    /d:sonar.host.url="$hostUrl" `
    /d:sonar.token="$token" `
    /d:sonar.scanner.scanAll=true
if ($LASTEXITCODE -ne 0) {
    throw "sonarscanner begin failed."
}

try {
    Write-Host "Building TaskManagement.slnx..."
    & dotnet build TaskManagement.slnx --no-incremental
    if ($LASTEXITCODE -ne 0) {
        throw "dotnet build failed."
    }

    Write-Host "Ending SonarScanner analysis..."
    & dotnet sonarscanner end /d:sonar.token="$token"
    if ($LASTEXITCODE -ne 0) {
        throw "sonarscanner end failed."
    }

    Write-Host "SonarQube analysis finished. Check the server UI for the report."
}
catch {
    Write-Host "Analysis failed after begin. Attempting sonarscanner end to clean up..."
    try {
        & dotnet sonarscanner end /d:sonar.token="$token" 2>$null
    }
    catch {
        # Best-effort cleanup only.
    }
    throw
}
