#!/usr/bin/env bash
# Deletes everything scripts/generate.sh generates from model.blueprint.yaml: the *.g.* files in src/ and the
# diagram in docs/. The model, hand-written code and the local database stay. The solution does not build until
# scripts/generate.sh creates the files again.
#
#   scripts/clean.sh
set -euo pipefail

case "${1:-}" in
    "") ;;
    -h|--help) sed -n '2,6p' "${BASH_SOURCE[0]}" | sed 's/^# \{0,1\}//'; exit 0 ;;
    *) echo "clean.sh: unknown argument '$1' (see --help)" >&2; exit 2 ;;
esac

root="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
cd "$root"

count=0
while IFS= read -r file; do
    rm -f "$file"
    count=$((count + 1))
done < <(find src -name '*.g.*' -type f -not -path '*/bin/*' -not -path '*/obj/*')

# the diagram is named after the model
name="$(sed -n 's/^model:[[:space:]]*\([A-Za-z0-9_]*\).*/\1/p' model.blueprint.yaml)"
if [ -n "$name" ] && [ -f "docs/$name.md" ]; then
    rm -f "docs/$name.md"
    count=$((count + 1))
fi

echo "deleted $count generated files; scripts/generate.sh creates them again"
