#!/usr/bin/env bash
set -euo pipefail
source "$(dirname "${BASH_SOURCE[0]}")/env.sh"
cd "$root"

work="$(cd "$(mktemp -d)" && pwd -P)"
trap 'rm -rf "$work"' EXIT
logs="$work/logs"
export TMPDIR="$work/tmp"
mkdir "$logs" "$TMPDIR"
names=()
pids=()
suite() {
    local name="$1"; shift
    "$@" > "$logs/$name" 2>&1 &
    names+=("$name")
    pids+=($!)
}

silksong_screen() {
    dotnet build games/hollow-knight-silksong/tests/DualScreenTests.csproj -o "$work/screen" --nologo -v quiet \
        "-p:Player=$unity/Managed" "-p:BaseIntermediateOutputPath=$work/obj/"
    dotnet "$work/screen/DualScreenTests.dll"
}

suite ports dotnet test tests/SharedPatches.Tests.csproj -c Release --nologo
suite fixtures python3 -m unittest discover -s tests
suite pack python3 -m unittest discover -s scripts/tests
suite silksong-screen silksong_screen
for port in games/*/port.json; do
    port="$(dirname "$port")"
    game="$(basename "$port")"
    managed="$VAPORNATIVE_CACHE/games/$game"
    if [[ -d "$managed" ]]; then suite "$game-code" bash scripts/check-port.sh "$port" "$managed"
    else echo "skipped $game-code: no game files in $managed"; fi
done

failed=0
for i in "${!pids[@]}"; do
    if wait "${pids[$i]}"; then echo "passed  ${names[$i]}"
    else failed=1; echo "FAILED  ${names[$i]}"; tail -60 "$logs/${names[$i]}"; fi
done
exit "$failed"
