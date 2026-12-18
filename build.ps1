param(
    [string]$Configuration = 'Release',
    [switch]$NoInstall
)
$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot

Write-Host "==> Building StarCitizenLibrary ($Configuration)..." -ForegroundColor Cyan
$buildArgs = @('build', (Join-Path $root 'StarCitizenLibrary.csproj'), '-c', $Configuration, '-m:4')
if ($Configuration -eq 'Release') {
    $buildArgs += @('-p:DebugType=none', '-p:DebugSymbols=false')
}
& dotnet @buildArgs
if ($LASTEXITCODE -ne 0) { throw "Build failed." }

$outDir = Join-Path $root "bin\$Configuration\net462"
# Defensively strip Playnite host assemblies before packaging
Get-ChildItem -Path $outDir -Include "Playnite*.dll" -Recurse | Remove-Item -Force

$toolbox = "$env:LOCALAPPDATA\Playnite\Toolbox.exe"
if (Test-Path $toolbox) {
    Write-Host "==> Packaging extension (.pext)..." -ForegroundColor Cyan
    $tempPackDir = Join-Path ([System.IO.Path]::GetTempPath()) ("StarCitizenLibrary_pack_" + [guid]::NewGuid().ToString('N'))
    New-Item -ItemType Directory -Path $tempPackDir -Force | Out-Null
    try {
        & $toolbox pack $outDir $tempPackDir
        if ($LASTEXITCODE -ne 0) { throw "Packaging failed." }

        # Rename to clean versioned name (e.g. StarCitizenLibrary_v1.0.0.pext)
        $version = if ((Get-Content (Join-Path $outDir 'extension.yaml') -Raw) -match '(?m)^Version:\s*([^\r\n]+)') { $Matches[1].Trim() } else { "0.1.0" }
        $rawPext = Get-ChildItem -Path $tempPackDir -Filter "*.pext" | Select-Object -First 1
        if ($rawPext) {
            $cleanName = "StarCitizenLibrary_v${version}.pext"
            $destPath = Join-Path $root $cleanName
            Move-Item $rawPext.FullName -Destination $destPath -Force
            Write-Host "==> Successfully packaged $cleanName in $root" -ForegroundColor Green
        }
    } finally {
        Remove-Item -Path $tempPackDir -Recurse -Force -ErrorAction SilentlyContinue
    }
} else {
    Write-Host "Toolbox.exe not found at $toolbox; skipping packaging." -ForegroundColor Yellow
}

if (-not $NoInstall) {
    $extTarget = "$env:APPDATA\Playnite\Extensions\StarCitizenLibrary_d2146b15-4cfc-40cc-93dd-1297e2e0aa49"

    # Close Playnite if running so loaded DLLs are not locked
    $playniteProcs = Get-Process -Name "Playnite.DesktopApp", "Playnite" -ErrorAction SilentlyContinue
    if ($playniteProcs) {
        Write-Host "==> Closing Playnite to unlock extension DLLs..." -ForegroundColor Yellow
        $playniteProcs | Stop-Process -Force -ErrorAction SilentlyContinue
        Start-Sleep -Milliseconds 700
    }

    Write-Host "==> Installing to Playnite extensions directory: $extTarget..." -ForegroundColor Cyan
    if (!(Test-Path $extTarget)) {
        New-Item -ItemType Directory -Path $extTarget -Force | Out-Null
    }
    # Remove any stale Playnite host assemblies or debug symbols from previous installs
    Get-ChildItem -Path $extTarget -Include "Playnite*.dll","*.pdb" -Recurse -ErrorAction SilentlyContinue | Remove-Item -Force
    Copy-Item -Path "$outDir\*" -Destination $extTarget -Recurse -Force
    Write-Host "==> Extension successfully installed to $extTarget" -ForegroundColor Green
}
