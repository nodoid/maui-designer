#!/usr/bin/env bash
# Build the Rider plugin and copy the installable ZIP into dist/.
set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
ROOT="$(cd "$SCRIPT_DIR/.." && pwd)"
RIDER_PATH="${RIDER_PATH:-/Applications/Rider.app}"

cd "$ROOT"

echo "Publishing the designer surface..."
dotnet publish src/MauiDesigner.Surface/MauiDesigner.Surface.csproj -c Release -o src/MauiDesigner.Rider/surface

echo "Building the Rider plugin..."
cd src/MauiDesigner.Rider
./gradlew buildPlugin -PriderPath="$RIDER_PATH"

cd "$ROOT"
mkdir -p dist
cp src/MauiDesigner.Rider/build/distributions/MauiDesigner.Rider-1.0.0.zip dist/
echo "Built dist/MauiDesigner.Rider-1.0.0.zip"
