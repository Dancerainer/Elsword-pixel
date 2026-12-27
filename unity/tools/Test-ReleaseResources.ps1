param([string]$Project = (Split-Path -Parent $PSScriptRoot))
$ErrorActionPreference = 'Stop'
$assets = Join-Path $Project 'Assets'
$pixel = Join-Path $assets 'Resources/Pixel'
$catalog = Get-Item -LiteralPath (Join-Path $pixel 'runtime-catalog.json')
$hash = (Get-FileHash -LiteralPath $catalog.FullName -Algorithm SHA256).Hash.ToLowerInvariant()
$size = $catalog.Length

function Test-ResourceBinding([string]$file, [string]$script, [bool]$checkSize = $false) {
    $resource = Get-Item -LiteralPath (Join-Path $pixel $file)
    $actual = (Get-FileHash -LiteralPath $resource.FullName -Algorithm SHA256).Hash.ToLowerInvariant()
    $source = [IO.File]::ReadAllText((Join-Path $assets "Scripts/$script.cs"))
    if (!$source.Contains($actual) -or ($checkSize -and !$source.Contains([string]$resource.Length))) {
        throw "$file does not match the bytes expected by $script."
    }
}

Test-ResourceBinding 'runtime-catalog.json' 'DemoSceneCompletedRedrawCatalogV31' $true
Test-ResourceBinding 'feedback-v29/completed-started7/catalog-delta.json' 'DemoSceneCompletedRedrawCatalogV31' $true
Test-ResourceBinding 'feedback-v29/white-chicken-a1/trajectory.json' 'FemaleRoot17A1DrawnPartsV29' $true
Test-ResourceBinding 'feedback-v25/started-native-context-v28/chicken-female/native-display.json' 'DemoSceneFemaleNativePresentationV28'
Test-ResourceBinding 'dungeons/altera-below-tunnel/route-v1130.json' 'BelowProductResourcesR1130'
Test-ResourceBinding 'dungeons/altera-core-hard/route-v1147.json' 'CoreProductResourceIndexR1143'
Test-ResourceBinding 'dungeons/altera-nasod-factory/route-v1168.json' 'FactoryProductResourceIndexR1168'
Test-ResourceBinding 'dungeons/bethma-richie-mine/route-v1211.json' 'Mine2ProductResourceIndexR1211'
$routes = @(Get-ChildItem -LiteralPath (Join-Path $pixel 'dungeons') -Filter 'route-*.json' -File -Recurse)
if ($routes.Count -ne 6) { throw 'Expected six dungeon resource maps.' }
foreach ($map in $routes + @(Get-Item -LiteralPath (Join-Path $pixel 'feedback-v29/completed-started7/catalog-delta.json'))) {
    $data = [IO.File]::ReadAllText($map.FullName)
    if ($data -cnotmatch ('"(current|base)CatalogSha256"\s*:\s*"' + $hash + '"') -or
        $data -cnotmatch ('"(current|base)CatalogBytes"\s*:\s*' + $size + '\b')) {
        throw "The installed catalog does not match $($map.FullName)."
    }
}
Write-Output "Verified the packaged catalog ($size bytes), art and dungeon resources."
