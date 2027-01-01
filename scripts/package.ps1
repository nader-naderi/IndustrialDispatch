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
    Copy-Item README.md,THIRD_PARTY_ASSETS.md,docs/PLAY.md -Destination $Output
    Write-Host "Verified package layout: $Output"
} finally { Pop-Location }
