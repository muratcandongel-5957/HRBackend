[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
$taskRoot = Split-Path $PSScriptRoot -Parent
& (Join-Path $PSScriptRoot 'Initialize-Environment.ps1')
Push-Location $taskRoot
try {
    docker compose up -d --build --wait --wait-timeout 240
    if ($LASTEXITCODE -ne 0) { throw 'Container kurulumu tamamlanamadı. docker compose logs ile kontrol edin.' }
    docker compose ps
} finally {
    Pop-Location
}
