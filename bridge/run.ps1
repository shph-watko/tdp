$ErrorActionPreference = "Stop"
$project = Join-Path $PSScriptRoot "TdpBridge.csproj"
Write-Host "Starting TDP Local Bridge..." -ForegroundColor Green
dotnet run --project $project
