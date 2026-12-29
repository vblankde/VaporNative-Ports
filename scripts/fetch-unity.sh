#!/usr/bin/env bash
set -euo pipefail

version=6000.0.61f1
changeset=74a0adb02c31
md5=0bf2ccdd763b2099183c20d6ee3f6023

root="${VAPORNATIVE_CACHE:-$HOME/.cache/vapornative}/unity-player"
[[ -d "$root/android/Variations" ]] && exit 0

tar="$(command -v bsdtar || command -v tar)"
"$tar" --version | grep -qi libarchive || { echo "bsdtar is missing. Install libarchive-tools." >&2; exit 1; }

mkdir -p "$root"
package="$root/android-support.pkg"
echo "Downloading Unity's Android player module (675 MB)"
curl -fL --retry 5 --retry-delay 5 -o "$package" \
    "https://download.unity3d.com/download_unity/$changeset/MacEditorTargetInstaller/UnitySetup-Android-Support-for-Editor-$version.pkg"
actual="$({ md5sum "$package" 2>/dev/null || md5 -q "$package"; } | cut -d' ' -f1)"
[[ "$actual" == "$md5" ]] || { rm -f "$package"; echo "The download is damaged: expected $md5, got $actual." >&2; exit 1; }

work="$(mktemp -d "$root/unpack.XXXXXX")"
trap 'rm -rf "$work"' EXIT
"$tar" -xf "$package" -C "$work"
payload="$(find "$work" -name Payload -exec ls -S {} + | head -1)"
mkdir "$work/android"
"$tar" -xf "$payload" -C "$work/android"
rm -rf "$root/android"
mv "$work/android" "$root/android"
rm -f "$package"
