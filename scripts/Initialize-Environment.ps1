[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
$taskRoot = Split-Path $PSScriptRoot -Parent
$taskEnvPath = Join-Path $taskRoot '.env'

if (Test-Path -LiteralPath $taskEnvPath) {
    Write-Host '.env zaten mevcut; ayarlar korunuyor.'
    return
}

# Hex + sabit karmaşıklık karakterleri; connection string ve Compose için güvenli alfabe.
$taskBytes = New-Object byte[] 24
$taskRng = [System.Security.Cryptography.RandomNumberGenerator]::Create()
try { $taskRng.GetBytes($taskBytes) } finally { $taskRng.Dispose() }
$taskPassword = 'HR1!' + ([BitConverter]::ToString($taskBytes) -replace '-', '')
$taskContent = (Get-Content -LiteralPath (Join-Path $taskRoot '.env.example') -Raw).Replace('MSSQL_SA_PASSWORD=', "MSSQL_SA_PASSWORD=$taskPassword")
[System.IO.File]::WriteAllText($taskEnvPath, $taskContent, (New-Object System.Text.UTF8Encoding($false)))
Write-Host '.env oluşturuldu. MSSQL parolası bu dosyada tutuluyor ve Git tarafından yok sayılıyor.'
