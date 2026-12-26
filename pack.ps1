param(
    [string]$Version,
    [string]$OutputFolder = (Join-Path $PSScriptRoot 'releases')
)

$ErrorActionPreference = 'Stop'

function Invoke-Dotnet {
    & dotnet @args
    if ($LASTEXITCODE -ne 0) { throw "dotnet $($args[0]) failed." }
}

$sourceFolder = Join-Path $PSScriptRoot 'src'
$buildFolder = Join-Path $sourceFolder 'obj/release'
$appFolder = Join-Path $buildFolder 'app'
$notesPath = Join-Path $buildFolder 'notes.md'

$changelog = Get-Content (Join-Path $PSScriptRoot 'CHANGELOG.md') -Raw -Encoding UTF8
if (-not $Version) { $Version = [regex]::Match($changelog, '(?m)^## (\S+)').Groups[1].Value }
$notes = [regex]::Match($changelog, ('(?ms)^## ' + [regex]::Escape($Version) + '\s*$(.*?)(?=^## |\z)')).Groups[1].Value.Trim()
if (-not $notes) { throw "CHANGELOG.md has no entry for version $Version." }

if (Test-Path $buildFolder) { Remove-Item $buildFolder -Recurse -Force }
New-Item $buildFolder -ItemType Directory | Out-Null
[IO.File]::WriteAllText($notesPath, $notes)

Push-Location $sourceFolder
try {
    Invoke-Dotnet publish ClipShelf.App --configuration Release --runtime win-x64 --self-contained --output $appFolder "-p:Version=$Version"
    Invoke-Dotnet tool restore
    Invoke-Dotnet vpk pack `
        --packId ClipShelf `
        --packTitle ClipShelf `
        --packAuthors srenner06 `
        --packVersion $Version `
        --packDir $appFolder `
        --runtime win-x64 `
        --mainExe ClipShelf.exe `
        --icon (Join-Path $sourceFolder 'ClipShelf.App/ClipShelf.ico') `
        --releaseNotes $notesPath `
        --framework webview2 `
        --shortcuts StartMenuRoot `
        --noPortable `
        --outputDir $OutputFolder
}
finally {
    Pop-Location
}
