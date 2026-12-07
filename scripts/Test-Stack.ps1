[CmdletBinding()]
param([string]$BaseUrl = 'http://localhost:5185')

$ErrorActionPreference = 'Stop'
$taskReady = Invoke-RestMethod "$BaseUrl/health/ready" -TimeoutSec 15
if ($taskReady.status -ne 'Healthy') { throw 'Altyapı servisleri hazır değil.' }

$taskHtml = Invoke-WebRequest "$BaseUrl/" -TimeoutSec 10
if ($taskHtml.Content -notmatch '<div id="root">') { throw 'React giriş sayfası alınamadı.' }

$taskContent = "Altyapı testi $([Guid]::NewGuid()) — Türkçe: ığüşöç İĞÜŞÖÇ"
$taskJson = @{ content = $taskContent } | ConvertTo-Json
$taskResponse = Invoke-WebRequest "$BaseUrl/api/diagnostics/messages/" -Method Post -ContentType 'application/json; charset=utf-8' -Body ([Text.Encoding]::UTF8.GetBytes($taskJson)) -TimeoutSec 20
if ([int]$taskResponse.StatusCode -ne 202) { throw 'Kafka mesajı kabul etmedi.' }
$taskSent = $taskResponse.Content | ConvertFrom-Json

$taskDeadline = (Get-Date).AddSeconds(60)
$taskStored = $null
while ((Get-Date) -lt $taskDeadline) {
    try {
        $taskStored = Invoke-RestMethod "$BaseUrl/api/diagnostics/messages/$($taskSent.id)" -TimeoutSec 10
        break
    } catch {
        if ([int]$_.Exception.Response.StatusCode -ne 404) { throw }
        Start-Sleep -Seconds 1
    }
}
if (!$taskStored -or $taskStored.content -ne $taskContent) { throw 'Kafka mesajı MSSQL kaydına dönüşmedi.' }

try {
    Invoke-WebRequest "$BaseUrl/api/diagnostics/messages/" -Method Post -ContentType 'application/json' -Body '{"content":"   "}' -TimeoutSec 10 | Out-Null
    throw 'Boş mesaj reddedilmedi.'
} catch {
    if ([int]$_.Exception.Response.StatusCode -ne 400) { throw }
}

Write-Host 'BAŞARILI: React/Nginx → .NET 10 API → Kafka → Consumer → MSSQL. Türkçe metin ve boş mesaj doğrulandı.'
Write-Host "Mesaj kimliği: $($taskSent.id)"
