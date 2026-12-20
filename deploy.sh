#!/usr/bin/env bash
# Eseguito sul server dalla chiave SSH di GitHub Actions (forced command in authorized_keys).
# Scarica l'ultima versione e ricostruisce solo i container cambiati; i dati restano nel volume.
set -euo pipefail

cd "$(dirname "$0")"
git pull --ff-only
docker compose -f compose.prod.yaml up -d --build
docker image prune -f
