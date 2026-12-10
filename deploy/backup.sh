#!/bin/sh
# Run with: sudo sh deploy/backup.sh
set -eu
umask 077
cd "$(dirname "$0")/.."
mkdir -p backups
stamp=$(date -u +%Y%m%dT%H%M%SZ)
target="backups/olomove-$stamp.dump"
trap 'rm -f "$target.tmp"' EXIT HUP INT TERM
docker compose exec -T postgres pg_dump -U olomove -d olomove -Fc > "$target.tmp"
test -s "$target.tmp"
mv "$target.tmp" "$target"
printf 'Backup saved: %s\n' "$target"
