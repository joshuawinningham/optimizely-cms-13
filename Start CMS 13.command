#!/bin/bash
set -euo pipefail
umask 077
cd "$(dirname "$0")"
if [[ -d optimizely-cms-13 ]]; then cd optimizely-cms-13; fi
cms="$PWD"
web="${PORTFOLIO_FRONTEND:-$cms/../optimizely-nextjs-portfolio}"
export PATH="/opt/homebrew/bin:/usr/local/bin:$HOME/.docker/bin:$PATH:/usr/sbin"
for nodebin in "$HOME"/.nvm/versions/node/v24.*/bin /opt/homebrew/opt/node@24/bin; do
  if [[ -x "$nodebin/node" ]]; then export PATH="$nodebin:$PATH"; fi
done
fail() { echo "$*" >&2; exit 1; }
export NEXT_TELEMETRY_DISABLED=1
[[ -f "$web/package.json" ]] && grep -q '"dev:cms13"' "$web/package.json" || fail 'Use the Next.js branch with the dev:cms13 script.'
node -e 'process.exit(Number(process.versions.node.split(".")[0] !== "24"))' || fail 'Node.js 24 is required.'
[[ -x "$web/node_modules/.bin/next" ]] || fail "Run npm ci in $web first."
busy() { lsof -nP -iTCP:"$1" -sTCP:LISTEN >/dev/null 2>&1; }
readPage() { curl --noproxy '*' -fsS --max-time 10 "$1" 2>/dev/null; }
cmsReady() {
  local feed
  feed=$(readPage http://127.0.0.1:5088/api/projects) && [[ "$feed" == "["* ]] &&
    readPage http://localhost:5088/ | grep -F 'Optimizely CMS 13' >/dev/null
}
galleryReady() {
  readPage http://127.0.0.1:5089/ | grep -F 'published locally with Optimizely CMS 13' >/dev/null
}
server=''
gallery=''
cleanup() {
  if [[ -n "$gallery" ]]; then kill -TERM "$gallery" 2>/dev/null || true; fi
  if [[ -n "$server" ]]; then kill -TERM "$server" 2>/dev/null || true; fi
}
trap cleanup EXIT
trap 'exit 130' INT TERM HUP
if busy 5088; then
  cmsReady || fail 'Another app is on port 5088 or CMS 13 is still starting.'
else
  echo 'Starting Optimizely CMS 13 and the separate local SQL database...'
  if ! docker --context desktop-linux inspect optimizely-portfolio13-db >/dev/null 2>&1; then
    docker --context desktop-linux info >/dev/null 2>&1 || fail 'Open Docker Desktop and try again.'
    if [[ "${ACCEPT_EULA:-}" != Y ]]; then
      read -r -p 'Accept Microsoft SQL terms (https://aka.ms/useterms) for the new local database? Type YES: ' answer
      [[ "$answer" == YES ]] || fail 'Database creation cancelled.'
      export ACCEPT_EULA=Y
    fi
  fi
  ./scripts/start &
  server=$!
  for i in {1..150}; do
    kill -0 "$server" 2>/dev/null || fail 'CMS 13 stopped. See the messages above.'
    if cmsReady; then break; fi
    sleep 1
  done
  cmsReady || fail 'CMS 13 did not start in time.'
fi
if busy 5089; then
  galleryReady || fail 'Another app is on port 5089 or the gallery is still starting.'
else
  # Start the Next CLI directly so closing this window also stops its child server.
  (cd "$web" && export CONTENT_SOURCE=local CMS_LOCAL_VERSION=13 && exec ./node_modules/.bin/next dev --webpack --hostname 127.0.0.1 --port 5089) &
  gallery=$!
  for i in {1..90}; do
    kill -0 "$gallery" 2>/dev/null || fail 'Next.js stopped. Check the messages above.'
    if galleryReady; then break; fi
    sleep 1
  done
  galleryReady || fail 'Next.js did not start in time.'
fi
echo
echo 'Ready. Use your Developer Chrome profile.'
echo 'Next.js   http://127.0.0.1:5089/'
echo 'Editor    http://localhost:5088/Optimizely/CMS/  (editor13)'
echo 'Razor     http://localhost:5088/'
echo 'JSON      http://localhost:5088/api/projects'
if [[ -n "$server$gallery" ]]; then
  echo 'Keep this window open. Control-C stops only the servers launched here.'
  while true; do
    if [[ -n "$server" ]]; then kill -0 "$server" 2>/dev/null || fail 'CMS 13 exited.'; fi
    if [[ -n "$gallery" ]]; then kill -0 "$gallery" 2>/dev/null || fail 'Next.js exited.'; fi
    sleep 3
  done
else
  echo 'Both servers were already running.'
fi
