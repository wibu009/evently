param(
    [switch]$All
)

$ErrorActionPreference = "Stop"
$RepoRoot = Resolve-Path (Join-Path $PSScriptRoot "..")

Push-Location $RepoRoot
try {
    Write-Host "Stopping Docker Compose stack..." -ForegroundColor Cyan
    docker compose down --remove-orphans

    $containersDir = Join-Path $RepoRoot ".containers"
    if (Test-Path $containersDir) {
        Write-Host "Removing ./.containers..." -ForegroundColor Cyan
        Remove-Item -Recurse -Force $containersDir
    }

    Write-Host "Removing evently-keycloak-data volume..." -ForegroundColor Cyan
    docker volume rm evently-keycloak-data 2>$null | Out-Null

    if ($All) {
        Write-Host "Removing Aspire/Docker data volumes matching 'evently*'..." -ForegroundColor Cyan
        $volumes = docker volume ls --format "{{.Name}}" | Where-Object { $_ -like "evently*" }
        foreach ($vol in $volumes) {
            docker volume rm $vol 2>$null | Out-Null
        }
    }

    Write-Host "Done. Next run will recreate databases and re-import the Keycloak realm." -ForegroundColor Green
}
finally {
    Pop-Location
}
