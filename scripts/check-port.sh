#!/usr/bin/env bash
set -euo pipefail
source "$(dirname "${BASH_SOURCE[0]}")/env.sh"

usage="usage: check-port.sh path/to/the/port path/to/the/game/Managed"
port="$(cd "${1:-}" && pwd)"
[[ -f "$port/port.json" ]] || { echo "$usage" >&2; exit 2; }
game="${2:-}"
compgen -G "$game/*.dll" > /dev/null || { echo "$usage" >&2; exit 2; }
engine="$unity/Managed"
[[ -f "$engine/UnityEngine.CoreModule.dll" ]] || { echo "No Unity player module. Run 'make player'." >&2; exit 1; }

versions="$(python3 - "$port/port.json" <<'PYTHON'
import json
import sys

major, minor = map(int, json.load(open(sys.argv[1]))["unityVersion"].split(".")[:2])
for year, stream in [(year, stream) for year in range(2017, 2024) for stream in range(1, 4)] + [(6000, 0)]:
    if (year, stream) <= (major, minor):
        print(f"UNITY_{year}_{stream}_OR_NEWER", end=";")
PYTHON
)"
work="$(mktemp -d)"
trap 'rm -rf "$work"' EXIT
python3 - "$root" "$port" "$work/port" <<'PYTHON'
import shutil
import sys
from pathlib import Path

root, port, target = map(Path, sys.argv[1:])
sys.path.insert(0, str(root / "scripts"))
from pack import files

for name, path in files(root, port).items():
    copy = target / name
    copy.parent.mkdir(parents=True, exist_ok=True)
    shutil.copyfile(path, copy)
PYTHON
compile() {
    local folder="$1" project="$work/$1.csproj"
    shift
    {
        echo '<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup>'
        echo '<TargetFramework>netstandard2.1</TargetFramework><LangVersion>9.0</LangVersion>'
        echo '<AllowUnsafeBlocks>true</AllowUnsafeBlocks><EnableDefaultCompileItems>false</EnableDefaultCompileItems>'
        echo '<DefineConstants>UNITY_ANDROID;ENABLE_INPUT_SYSTEM;'"$versions"'</DefineConstants><TreatWarningsAsErrors>false</TreatWarningsAsErrors>'
        echo "<BaseIntermediateOutputPath>$work/obj-$folder/</BaseIntermediateOutputPath>"
        echo '</PropertyGroup><ItemGroup>'
        echo "<Compile Include=\"$work/port/$folder/**/*.cs\"/>"
        for dll in "$@"; do
            name="$(basename "$dll" .dll)"
            case "$name" in System*|mscorlib|netstandard|Mono.*|Microsoft.*) continue ;; esac
            [[ -f "$engine/$name.dll" ]] && dll="$engine/$name.dll"
            echo "<Reference Include=\"$name\"><HintPath>$dll</HintPath></Reference>"
        done
        echo '</ItemGroup></Project>'
    } > "$project"
    dotnet build "$project" --nologo -v quiet -clp:ErrorsOnly -o "$work/out-$folder"
}

compile src "$game"/*.dll "$engine/UnityEngine.AndroidJNIModule.dll"
[[ ! -d "$work/port/fixes" ]] || compile fixes "$engine"/UnityEngine*.dll
echo "$(basename "$port") compiles"
