#!/usr/bin/env bash
# Quick smoke checks for Azure SWA + App Service (see docs/deployment/AZURE_SWA_API_LINK.md).
set -euo pipefail

SWA="${SWA_BASE_URL:-https://brave-bay-09f8d9400.6.azurestaticapps.net}"
API="${API_BASE_URL:-https://jaadipickles-cgftf7d5etdderfy.centralindia-01.azurewebsites.net}"

fail=0
check() {
  local name="$1" url="$2" expect="$3"
  local body hdr
  body="$(mktemp)"
  hdr="$(mktemp)"
  local code
  code=$(curl -sS -m 25 -D "$hdr" -o "$body" -w "%{http_code}" "$url" || echo "000")
  local ctype
  ctype=$(grep -i '^content-type:' "$hdr" | head -1 || true)
  echo "== $name =="
  echo "   $url"
  echo "   HTTP $code ${ctype:-}"
  case "$expect" in
    html)
      if [[ "$code" == "200" ]] && grep -q '<html' "$body"; then echo "   OK (HTML)"; else echo "   FAIL (expected HTML 200)"; fail=1; fi
      ;;
    json)
      if [[ "$code" == "200" ]] && grep -qE '^[\[{]' "$body"; then
        echo "   OK (JSON)"
        head -c 120 "$body"
        echo
      else
        echo "   FAIL (expected JSON 200; SWA API link missing or backend down?)"
        head -c 120 "$body"
        echo
        fail=1
      fi
      ;;
    healthy)
      if [[ "$code" == "200" ]]; then
        echo "   OK"
        head -c 200 "$body"
        echo
      else
        echo "   FAIL (App Service not healthy — check settings, SQL, Jwt__SigningKey, logs)"
        fail=1
      fi
      ;;
  esac
  echo
  rm -f "$body" "$hdr"
}

check "SWA home" "$SWA/" html
check "App Service ready" "$API/health/ready" healthy
check "SWA proxied navigation API" "$SWA/api/v1/storefront/navigation" json

exit "$fail"