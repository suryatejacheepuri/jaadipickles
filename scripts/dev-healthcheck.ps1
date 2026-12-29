# Jaadi Pickles local dev health check (PowerShell). Run from repo root.
# Exit 0 when SQL, API, and storefront are reachable; non-zero with hints otherwise.
param(
  [string]$RepoRoot = (Resolve-Path (Join-Path $PSScriptRoot "..")).Path,
  [int]$ApiPort = 5080,
  [int]$WebPort = 4200
)

$ErrorActionPreference = "Stop"
Set-Location $RepoRoot

function Test-HttpOk([string]$Url) {
  try {
    $r = Invoke-WebRequest -Uri $Url -UseBasicParsing -TimeoutSec 5
    return $r.StatusCode -eq 200
  } catch {
    return $false
  }
}

Write-Host "== Jaadi Pickles dev health ($RepoRoot) =="

# Git branch
$branch = (git rev-parse --abbrev-ref HEAD 2>$null)
$sha = (git rev-parse --short HEAD 2>$null)
Write-Host "Git: branch=$branch commit=$sha"
if ($branch -ne "main") {
  Write-Warning "Expected branch 'main' for latest fixes. Run: git checkout main; git pull origin main"
}

# Docker / SQL Server
$sqlHealthy = $false
try {
  $status = docker inspect -f "{{.State.Health.Status}}" jaadi-sql 2>$null
  if ($status -eq "healthy") { $sqlHealthy = $true }
  elseif ($status) { Write-Warning "Container jaadi-sql health=$status (wait ~30s after docker compose up -d sqlserver)" }
} catch { }

if (-not $sqlHealthy) {
  $tcp = Test-NetConnection -ComputerName localhost -Port 1433 -WarningAction SilentlyContinue
  if ($tcp.TcpTestSucceeded) { $sqlHealthy = $true }
}

if ($sqlHealthy) {
  Write-Host "[OK] SQL Server (localhost:1433 / container jaadi-sql)"
} else {
  Write-Host "[FAIL] SQL Server not ready."
  Write-Host "  Fix: Start Docker Desktop, then: docker compose up -d sqlserver"
  exit 2
}

# API
$apiLive = Test-HttpOk "http://localhost:${ApiPort}/health/live"
$apiReady = Test-HttpOk "http://localhost:${ApiPort}/health/ready"
$apiHome = Test-HttpOk "http://localhost:${ApiPort}/api/v1/storefront/homepage"

if ($apiLive -and $apiReady -and $apiHome) {
  Write-Host "[OK] API http://localhost:${ApiPort} (live, ready, storefront/homepage)"
} else {
  Write-Host "[FAIL] API not healthy (live=$apiLive ready=$apiReady homepage=$apiHome)."
  Write-Host "  Fix: In repo root: dotnet run --project backend\FoodCommerce.Api"
  Write-Host "  Check API console for migration/SQL errors; ensure SQL is healthy first."
  exit 3
}

# Storefront (dev server must be running; proxies /api)
$webRoot = Test-HttpOk "http://localhost:${WebPort}/"
$webApi = Test-HttpOk "http://localhost:${WebPort}/api/v1/storefront/homepage"

if ($webRoot -and $webApi) {
  Write-Host "[OK] Storefront http://localhost:${WebPort}/ (and proxied /api)"
  Write-Host "All checks passed."
  exit 0
}

Write-Host "[FAIL] Storefront not loading (root=$webRoot proxied-api=$webApi)."
Write-Host "  Fix: cd frontend\food-commerce-web; npm ci; npm start"
Write-Host "  Keep API running on port ${ApiPort}. Open http://localhost:${WebPort} (not port 4000 unless using SSR build)."
exit 4