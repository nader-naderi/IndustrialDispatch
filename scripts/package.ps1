param(
    [ValidateSet('win-x64','linux-x64')]
    [string]$Runtime = 'win-x64',
    [string]$Output = ''
)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
Push-Location $root
try {
    if (-not $Output) { $Output = Join-Path $root "artifacts/package/$Runtime" }
    $Output = [IO.Path]::GetFullPath($Output, $root)
    dotnet restore IndustrialDispatch.sln --disable-parallel -m:1
    if ($LASTEXITCODE -ne 0) { throw 'Solution restore failed' }
    dotnet publish Platforms/DesktopGL -c Release -r $Runtime --self-contained true -m:1 -o $Output
    if ($LASTEXITCODE -ne 0) { throw 'Publish failed' }
    $binary = if ($Runtime -eq 'win-x64') { 'IndustrialDispatch.exe' } else { 'IndustrialDispatch' }
    foreach ($required in @($binary,'Content/Levels/01-repair.json','Content/Textures/Tilesets/Factory.xnb',
                            'Content/Scenarios/parallel.json','IndustrialDispatch.Simulation.dll')) {
        if (-not (Test-Path (Join-Path $Output $required) -PathType Leaf)) { throw "Package missing $required" }
    }
    foreach ($asset in @('Content/Levels/06-warehouse.json','Content/Levels/07-city-merge.json','Content/Levels/08-night-network.json','Content/Levels/09-fair-junction.json','Content/Textures/Tilesets/CityExtension.xnb',
                         'Content/Textures/Tilesets/ModernCity/Spritesheet/roguelikeCity_magenta.xnb','Content/Textures/Tilesets/Indoor/Spritesheet/roguelikeIndoor_transparent.xnb')) {
        if (-not (Test-Path (Join-Path $Output $asset) -PathType Leaf)) { throw "Package missing $asset" }
    }
    foreach ($i in 1..5) {
        if (-not (Test-Path (Join-Path $Output "Content/Textures/Vehicles/Vehicle$i.xnb") -PathType Leaf)) { throw "Package missing vehicle $i" }
    }
    foreach ($i in @(1,2,3,5,6,7,8,9,10)) {
        if (-not (Test-Path (Join-Path $Output "Content/Textures/Props/Freight/Freight-$i.xnb") -PathType Leaf)) { throw "Package missing freight $i" }
    }
    Copy-Item README.md,THIRD_PARTY_ASSETS.md,docs/PLAY.md -Destination $Output
    Write-Host "Verified package layout: $Output"
} finally { Pop-Location }
