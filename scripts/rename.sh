#!/usr/bin/env bash
# Renames the product after forking: replaces "Honu.Starter" in file contents, file names and folder names
# (projects, namespaces, the solution, the scripts). Run it once, in a clean working tree, then scripts/verify.sh.
#
#   scripts/rename.sh Acme.Maintenance
#
# The name must be a valid .NET namespace: dot separated parts starting with a letter, e.g. Acme.Maintenance.
# The OData service name ("app"), AppDbContext and app.db come from the model name in model.blueprint.yaml
# and stay as they are.
set -euo pipefail

old="Honu.Starter"
new="${1:-}"

if [ -z "$new" ] || [ "$new" = "-h" ] || [ "$new" = "--help" ]; then
    sed -n '2,10p' "${BASH_SOURCE[0]}" | sed 's/^# \{0,1\}//'
    [ -n "$new" ] && exit 0 || exit 2
fi

if ! [[ "$new" =~ ^[A-Za-z_][A-Za-z0-9_]*(\.[A-Za-z_][A-Za-z0-9_]*)*$ ]]; then
    echo "rename.sh: '$new' is not a valid .NET namespace (e.g. Acme.Maintenance)" >&2
    exit 2
fi

root="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
cd "$root"

if [ ! -f "$old.slnx" ]; then
    echo "rename.sh: $old.slnx not found, already renamed?" >&2
    exit 1
fi

# text files containing the old name, without build output and the git folder
files="$(grep -rlI --exclude-dir=.git --exclude-dir=bin --exclude-dir=obj --exclude-dir=.vs --exclude-dir=TestResults -F "$old" . || true)"
count=0
if [ -n "$files" ]; then
    while IFS= read -r file; do
        sed -i.bak "s/${old//./\\.}/$new/g" "$file" && rm -f "$file.bak"
        count=$((count + 1))
    done <<< "$files"
fi
echo "contents: $count files"

# files and folders named after the old name, deepest first so parents are renamed last
renamed=0
while IFS= read -r path; do
    name="$(basename "$path")"
    mv "$path" "$(dirname "$path")/${name//$old/$new}"
    renamed=$((renamed + 1))
done < <(find . -depth -name "*$old*" -not -path './.git/*' -not -path '*/bin/*' -not -path '*/obj/*' -not -path './.vs/*')
echo "names:    $renamed files and folders"

rm -rf .vs
find . -type d \( -name bin -o -name obj \) -prune -exec rm -rf {} +

echo "renamed $old -> $new; next: scripts/verify.sh"
