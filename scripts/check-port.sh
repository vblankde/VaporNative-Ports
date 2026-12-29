#!/usr/bin/env bash
set -euo pipefail
source "$(dirname "${BASH_SOURCE[0]}")/env.sh"

usage="usage: check-port.sh path/to/the/port path/to/the/game/Managed"
port="$(cd "${1:-}" && pwd)"
[[ -f "$port/port.json" ]] || { echo "$usage" >&2; exit 2; }
game="${2:-}"
[[ -f "$game/Assembly-CSharp.dll" ]] || { echo "$usage" >&2; exit 2; }
engine="$unity/Managed"
[[ -f "$engine/UnityEngine.CoreModule.dll" ]] || { echo "No Unity player module. Run 'make player'." >&2; exit 1; }

shared="$root/shared"
work="$(mktemp -d)"
trap 'rm -rf "$work"' EXIT
{
    echo '<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup>'
    echo '<TargetFramework>netstandard2.1</TargetFramework><LangVersion>9.0</LangVersion>'
    echo '<AllowUnsafeBlocks>true</AllowUnsafeBlocks><EnableDefaultCompileItems>false</EnableDefaultCompileItems>'
    echo '<DefineConstants>UNITY_ANDROID;ENABLE_INPUT_SYSTEM</DefineConstants><TreatWarningsAsErrors>false</TreatWarningsAsErrors>'
    echo '</PropertyGroup><ItemGroup>'
    echo "<Compile Include=\"$port/src/**/*.cs\"/><Compile Include=\"$shared/src/**/*.cs\"/>"
    for dll in "$game"/*.dll "$engine/UnityEngine.AndroidJNIModule.dll"; do
        name="$(basename "$dll" .dll)"
        case "$name" in System*|mscorlib|netstandard|Mono.*|Microsoft.*) continue ;; esac
        [[ -f "$engine/$name.dll" ]] && dll="$engine/$name.dll"
        echo "<Reference Include=\"$name\"><HintPath>$dll</HintPath></Reference>"
    done
    echo '</ItemGroup></Project>'
} > "$work/Port.csproj"
dotnet build "$work/Port.csproj" --nologo -v quiet -clp:ErrorsOnly
echo "$(basename "$port") compiles"
