#!/usr/bin/env bash
# Mirror only Unity inputs into an idle, disposable Android project. Preview by default.
set -euo pipefail
cd "$(dirname "$0")/../.."
usage() { echo "Usage: $0 Artifacts/<...>/project [--apply]" >&2; exit 2; }
[[ $# == 1 || ( $# == 2 && $2 == --apply ) ]] || usage
[[ -f ProjectSettings/ProjectVersion.txt && -d Assets && -f Packages/manifest.json ]] || usage
copy=$(realpath -m -- "$1")
[[ $copy == "$PWD"/Artifacts/*/project ]] || usage
if [[ -e $copy/.git || -e $copy/Temp/UnityLockfile ]]; then
    echo "Use an idle build copy, never a Git checkout or a running Editor." >&2
    exit 1
fi
inputs=(Assets Packages ProjectSettings)
for tree in "${inputs[@]}"; do
    for dir in "$tree" "$copy/$tree"; do
        [[ -e $dir || -L $dir ]] || continue
        unsafe=$(find "$dir" \( -name .git -o -type l \) -print -quit)
        if [[ ! -d $dir || -n $unsafe ]]; then
            echo "Refusing nested Git checkout, link or non-directory in $dir" >&2
            exit 1
        fi
    done
done
# Do not touch timestamps on identical files. Never mirror Library or UserSettings.
mirror() { rsync -rci --delete "$@" "${inputs[@]}" "$copy/"; }
if [[ $# == 1 ]]; then
    if [[ -d $copy ]]; then mirror --dry-run; else echo "New Android copy: $copy"; fi
    exit 0
fi
mkdir -p "$copy" Artifacts/Diagnostics
backup=$(mktemp -d "$PWD/Artifacts/Diagnostics/quest-backup-XXXXXXXX")
echo "Replaced/deleted files saved under $backup"
mirror --backup --backup-dir="$backup"
pending=$(mirror --dry-run)
if [[ -n $pending ]]; then
    echo "Snapshot changed during sync. Check files and repeat." >&2
    echo "$pending" >&2
    exit 1
fi
