#!/usr/bin/env bash
set -euo pipefail
list="$1"
openssl dgst -sha256 -sign /dev/stdin -out "$list.sig" "$list" <<< "$PORTS_KEY"
openssl dgst -sha256 -verify "$(dirname "${BASH_SOURCE[0]}")/../signing/ports.pub" -signature "$list.sig" "$list"
