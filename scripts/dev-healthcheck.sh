#!/usr/bin/env bash
# Jaadi Pickles local dev health check. Run from repo root.
set -euo pipefail
REPO_ROOT="$(cd "$(dirname "$0")/.." && pwd)"
cd "$REPO_ROOT"
API_PORT="${API_PORT:-5080}"
WEB_PORT="${WEB_PORT:-4200}"

http_ok() {
  curl -fsS -o /dev/null -w "%{http_code}" "$1" 2>/dev/null | grep -q '^200$'
}

echo "== Jaadi Pickles dev health ($REPO_ROOT) =="
echo "Git: branch=$(git rev-parse --abbrev-ref HEAD) commit=$(git rev-parse --short HEAD)"

sql_ok=false
if status=$(docker inspect -f '{{.State.Health.Status}}' jaadi-sql 2>/dev/null) && [ "$status" = "healthy" ]; then
  sql_ok=true
elif nc -z localhost 1433 2>/dev/null; then
  sql_ok=true
fi

if [ "$sql_ok" = true ]; then
  echo "[OK] SQL Server (localhost:1433 / container jaadi-sql)"
else
  echo "[FAIL] SQL Server not ready. Fix: docker compose up -d sqlserver"
  exit 2
fi

if http_ok "http://localhost:${API_PORT}/health/live" \
  && http_ok "http://localhost:${API_PORT}/health/ready" \
  && http_ok "http://localhost:${API_PORT}/api/v1/storefront/homepage"; then
  echo "[OK] API http://localhost:${API_PORT}"
else
  echo "[FAIL] API not healthy. Fix: dotnet run --project backend/FoodCommerce.Api"
  exit 3
fi

if http_ok "http://localhost:${WEB_PORT}/" \
  && http_ok "http://localhost:${WEB_PORT}/api/v1/storefront/homepage"; then
  echo "[OK] Storefront http://localhost:${WEB_PORT}/"
  echo "All checks passed."
  exit 0
fi

echo "[FAIL] Storefront not loading. Fix: cd frontend/food-commerce-web && npm ci && npm start"
exit 4