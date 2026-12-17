#!/usr/bin/env bash
# Regenerates everything that comes from model.blueprint.yaml:
#   src/api/Honu.Starter.Api.Model/Entities        EF Core entities and AppDbContext (server)
#   src/mobile/Honu.Starter.Mobile.Model/Entities  DTOs (mobile client; templates/dto)
#   src/mobile/Honu.Starter.Mobile/ViewModels      view models and OData stores of the app (templates/mauiviewmodels)
#   src/mobile/Honu.Starter.Mobile/Pages           pages, providers and menu of the app (templates/mauiviews)
#   docs                                           mermaid diagram
# Only files whose content changes are rewritten; *.g.* files the model no longer produces are deleted.
#
#   scripts/generate.sh              regenerate
#   scripts/generate.sh --reset-db   regenerate and delete the local database (an existing one is not recreated)
set -euo pipefail

root="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
cd "$root"

reset_db=false
for arg in "$@"; do
    case "$arg" in
        --reset-db) reset_db=true ;;
        -h|--help) sed -n '2,11p' "${BASH_SOURCE[0]}" | sed 's/^# \{0,1\}//'; exit 0 ;;
        *) echo "generate.sh: unknown argument '$arg' (see --help)" >&2; exit 2 ;;
    esac
done

model=model.blueprint.yaml
app=src/mobile/Honu.Starter.Mobile

dotnet tool restore > /dev/null
# built-in targets of honu-blueprint
dotnet honu-blueprint "$model" -t ef      -o src/api/Honu.Starter.Api.Model/Entities
dotnet honu-blueprint "$model" -t mermaid -o docs
# targets of this repository (templates/, see templates/README.md)
dotnet honu-blueprint "$model" -t templates/dto            -o src/mobile/Honu.Starter.Mobile.Model/Entities
dotnet honu-blueprint "$model" -t templates/mauiviewmodels -o "$app/ViewModels"
dotnet honu-blueprint "$model" -t templates/mauiviews      -o "$app/Pages"

if [ "$reset_db" = true ]; then
    rm -f src/api/Honu.Starter.Api/app.db src/api/Honu.Starter.Api/app.db-shm src/api/Honu.Starter.Api/app.db-wal
    echo "database src/api/Honu.Starter.Api/app.db deleted, the api creates it on the next start"
fi
