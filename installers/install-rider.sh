#!/usr/bin/env bash
# Install the MAUI Designer plugin into JetBrains Rider.
set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
ROOT="$(cd "$SCRIPT_DIR/.." && pwd)"
ZIP="${1:-$ROOT/dist/MauiDesigner.Rider-1.0.0.zip}"

if [[ ! -f "$ZIP" ]]; then
  echo "Plugin archive not found: $ZIP" >&2
  echo "Build it first with installers/build-rider.sh." >&2
  exit 1
fi

case "$(uname -s)" in
  Darwin)
    BASE="$HOME/Library/Application Support/JetBrains"
    ;;
  Linux)
    BASE="${XDG_DATA_HOME:-$HOME/.local/share}/JetBrains"
    ;;
  *)
    echo "This script supports macOS and Linux." >&2
    echo "On Windows, use Rider: Settings > Plugins > Install Plugin from Disk." >&2
    exit 1
    ;;
esac

TARGET=""
for dir in "$BASE"/Rider*; do
  [[ -d "$dir" ]] || continue
  if [[ -z "$TARGET" || "$dir" > "$TARGET" ]]; then
    TARGET="$dir"
  fi
done

if [[ -z "$TARGET" ]]; then
  TARGET="$BASE/Rider2026.3"
fi

PLUGINS="$TARGET/plugins"
mkdir -p "$PLUGINS"
rm -rf "$PLUGINS/MauiDesigner.Rider"
unzip -q -o "$ZIP" -d "$PLUGINS"

echo "Installed MAUI Designer into $PLUGINS/MauiDesigner.Rider"
echo "Restart Rider to load the plugin."
