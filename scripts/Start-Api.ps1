[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
$taskRoot = Split-Path $PSScriptRoot -Parent
$taskSettings = @{}
Get-Content -LiteralPath (Join-Path $taskRoot '.env') | ForEach-Object {
    if ($_ -match '^([A-Z_]+)=(.*)$') { $taskSettings[$matches[1]] = $matches[2] }
}
if (!$taskSettings.MSSQL_SA_PASSWORD) { throw 'Önce scripts/Initialize-Environment.ps1 çalıştırın.' }

# Ortam değişkenleri yalnızca bu script'in başlattığı API sürecine aktarılır.
$taskKeys = @('ConnectionStrings__MainDatabase', 'Kafka__BootstrapServers', 'Database__MigrateOnStartup', 'ASPNETCORE_ENVIRONMENT', 'ASPNETCORE_URLS')
$taskPrevious = @{}
foreach ($taskKey in $taskKeys) { $taskPrevious[$taskKey] = [Environment]::GetEnvironmentVariable($taskKey, 'Process') }

try {
    $taskSqlPort = if ($taskSettings.MSSQL_PORT) { $taskSettings.MSSQL_PORT } else { '14335' }
    $taskKafkaPort = if ($taskSettings.KAFKA_PORT) { $taskSettings.KAFKA_PORT } else { '19095' }
    $taskApiPort = if ($taskSettings.API_PORT) { $taskSettings.API_PORT } else { '5085' }
    $taskEscapedPassword = $taskSettings.MSSQL_SA_PASSWORD.Replace('"', '""')
    $env:ConnectionStrings__MainDatabase = "Server=localhost,$taskSqlPort;Database=HRDb;User Id=sa;Password=`"$taskEscapedPassword`";Encrypt=True;TrustServerCertificate=True"
    $env:Kafka__BootstrapServers = "localhost:$taskKafkaPort"
    $env:Database__MigrateOnStartup = 'true'
    $env:ASPNETCORE_ENVIRONMENT = 'Development'
    $env:ASPNETCORE_URLS = "http://localhost:$taskApiPort"
    dotnet run --project (Join-Path $taskRoot 'src/backend/HR.Api') --no-launch-profile
    if ($LASTEXITCODE -ne 0) { throw 'API başlatılamadı.' }
} finally {
    foreach ($taskKey in $taskKeys) { [Environment]::SetEnvironmentVariable($taskKey, $taskPrevious[$taskKey], 'Process') }
}
