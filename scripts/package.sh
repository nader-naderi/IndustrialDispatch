#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/.."
runtime="${1:-linux-x64}"
case "$runtime" in linux-x64|win-x64) ;; *) echo "Unsupported runtime: $runtime" >&2; exit 2 ;; esac
out="${2:-$(pwd)/artifacts/package/$runtime}"
mkdir -p "$out"
out="$(cd "$out" && pwd)"
dotnet restore IndustrialDispatch.sln --disable-parallel -m:1
dotnet publish Platforms/DesktopGL -c Release -r "$runtime" --self-contained true -m:1 -o "$out"
binary=IndustrialDispatch
[[ "$runtime" == win-x64 ]] && binary=IndustrialDispatch.exe
for asset in "$binary" Content/Levels/01-repair.json Content/Textures/Tilesets/Factory.xnb Content/Scenarios/parallel.json IndustrialDispatch.Simulation.dll Content/Levels/06-warehouse.json Content/Levels/07-city-merge.json Content/Levels/08-night-network.json Content/Levels/09-fair-junction.json Content/Textures/Tilesets/CityExtension.xnb Content/Textures/Tilesets/ModernCity/Spritesheet/roguelikeCity_magenta.xnb Content/Textures/Tilesets/Indoor/Spritesheet/roguelikeIndoor_transparent.xnb; do
  test -f "$out/$asset" || { echo "Package missing $asset" >&2; exit 1; }
done
for i in 1 2 3 4 5; do
  test -f "$out/Content/Textures/Vehicles/Vehicle$i.xnb" || { echo "Package missing vehicle $i" >&2; exit 1; }
done
for i in 1 2 3 5 6 7 8 9 10; do
  test -f "$out/Content/Textures/Props/Freight/Freight-$i.xnb" || { echo "Package missing freight $i" >&2; exit 1; }
done
cp README.md THIRD_PARTY_ASSETS.md docs/PLAY.md "$out/"
echo "Verified package layout: $out"
