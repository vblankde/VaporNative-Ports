root="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
export VAPORNATIVE_CACHE="${VAPORNATIVE_CACHE:-$HOME/.cache/vapornative}"
export DOTNET_ROLL_FORWARD=Major
unity="${UNITY_PLAYER:-$VAPORNATIVE_CACHE/unity-player/android}/Variations/il2cpp"
