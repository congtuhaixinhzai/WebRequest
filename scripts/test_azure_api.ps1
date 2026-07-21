param(
    [Parameter(Mandatory = $true)]
    [string]$BaseUrl,

    [string]$UserName = "Key",

    [Parameter(Mandatory = $true)]
    [string]$Password
)

$ErrorActionPreference = "Stop"
$BaseUrl = $BaseUrl.TrimEnd("/")

Write-Host "Testing health..." -ForegroundColor Cyan
Invoke-RestMethod `
    -Uri "$BaseUrl/health" `
    -Method Get `
    -TimeoutSec 30 |
    ConvertTo-Json -Depth 6

Write-Host ""
Write-Host "Testing login..." -ForegroundColor Cyan

$body = @{
    userName = $UserName
    password = $Password
} | ConvertTo-Json

Invoke-RestMethod `
    -Uri "$BaseUrl/Account/Login" `
    -Method Post `
    -ContentType "application/json" `
    -Body $body `
    -TimeoutSec 30 |
    ConvertTo-Json -Depth 6
