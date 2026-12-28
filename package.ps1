# PowerShell 7, .NET 10 SDK, NSIS 3. Run in a clean checkout.
param([string]$MakeNSIS = 'makensis.exe')
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
Push-Location -LiteralPath $PSScriptRoot
try {
    $version = ([xml](Get-Content -Raw StarlitPad.csproj)).Project.PropertyGroup.Version
    $dist = Join-Path $PSScriptRoot 'dist'
    $app = Join-Path $dist 'app'
    $checks = Join-Path $dist ('checks-' + [guid]::NewGuid().ToString('N'))
    New-Item -Type Directory -Force $app, $checks | Out-Null

    dotnet publish StarlitPad.csproj -r win-x64 --self-contained true -c Release -o $app `
        -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true `
        -p:EnableCompressionInSingleFile=true -p:EnableSingleFileAnalyzer=false `
        -p:UseSharedCompilation=false -p:DebugType=None --disable-build-servers --nologo
    if ($LASTEXITCODE) { throw 'Publish failed' }

    $test = Start-Process -FilePath "$app\StarlitPad.exe" -ArgumentList '--check-offline' `
        -WindowStyle Hidden -WorkingDirectory $checks -PassThru
    if (!$test.WaitForExit(150000)) { throw 'Offline checks timed out' }
    if ($test.ExitCode -ne 0 -or !(Test-Path "$checks\offline-check.txt")) { throw "Offline checks failed ($checks)" }

    $assets = Get-Content -Raw obj/project.assets.json | ConvertFrom-Json
    $packages = $assets.packageFolders.PSObject.Properties.Name
    $requirements = $assets.project.frameworks.PSObject.Properties.Value.downloadDependencies
    function Find-RuntimeFile([string]$id, [string]$file) {
        $runtime = ($requirements | Where-Object name -eq $id).version.Trim('[',']').Split(',')[0]
        foreach ($folder in $packages) {
            $path = Join-Path $folder "$id\$runtime\$file"
            if (Test-Path -LiteralPath $path -PathType Leaf) { return $path }
        }
        throw "Missing notice for $id"
    }
    $core = 'microsoft.netcore.app.runtime.win-x64'
    $desktop = 'microsoft.windowsdesktop.app.runtime.win-x64'
    Copy-Item -LiteralPath (Find-RuntimeFile $core 'LICENSE.TXT') -Destination "$app\Dotnet-LICENSE.txt"
    Copy-Item -LiteralPath (Find-RuntimeFile $desktop 'LICENSE') -Destination "$app\Desktop-LICENSE.txt"
    Copy-Item -LiteralPath (Find-RuntimeFile $core 'THIRD-PARTY-NOTICES.TXT') -Destination "$app\ThirdPartyNotices.txt"
    Copy-Item -LiteralPath 'docs\Kullanim.md','LICENSE','HidSharp-LICENSE.txt' -Destination $app

    $files = 'StarlitPad.exe','Kullanim.md','LICENSE','HidSharp-LICENSE.txt','Dotnet-LICENSE.txt','Desktop-LICENSE.txt','ThirdPartyNotices.txt'
    $zip = "$dist\Starlit-Pad-Portable.zip"
    $setup = "$dist\Starlit-Pad-Setup.exe"
    $paths = $files | ForEach-Object { Join-Path $app $_ }
    Compress-Archive -LiteralPath $paths -DestinationPath $zip -Force
    & $MakeNSIS /V2 /INPUTCHARSET UTF8 "/DVERSION=$version" installer\Pad.nsi
    if ($LASTEXITCODE) { throw 'NSIS failed' }
    $entries = foreach ($file in $setup, $zip) {
        $hash = (Get-FileHash -LiteralPath $file -Algorithm SHA256).Hash.ToLowerInvariant()
        "$hash  $([IO.Path]::GetFileName($file))"
    }
    Set-Content -LiteralPath "$dist\SHA256SUMS.txt" -Value $entries -Encoding ascii
    $entries
} finally {
    Pop-Location
}
