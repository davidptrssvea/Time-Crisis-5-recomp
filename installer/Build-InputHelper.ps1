param(
    [Parameter(Mandatory)][string]$Output,
    [string]$SourceZip,
    [string]$FrameworkPathOverride
)
$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$vswhere = Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio\Installer\vswhere.exe'
$msbuild = & $vswhere -latest -products '*' -requires Microsoft.Component.MSBuild -find 'MSBuild\**\Bin\MSBuild.exe' | Select-Object -First 1
if (-not $msbuild) { throw 'MSBuild and the .NET Framework 4.8 Developer Pack are required.' }
$stage = Join-Path ([IO.Path]::GetTempPath()) ('TC5HelperBuild-' + [Guid]::NewGuid().ToString('N'))
[void][IO.Directory]::CreateDirectory($stage)
try {
    if (-not $SourceZip) {
        $SourceZip = Join-Path $stage 'upstream.zip'
        Invoke-WebRequest -UseBasicParsing -Uri 'https://codeload.github.com/argonlefou/DemulShooter/zip/refs/tags/v17.10' -OutFile $SourceZip
    }
    $archive = (Resolve-Path -LiteralPath $SourceZip).Path
    if ((Get-FileHash -LiteralPath $archive).Hash -ne '5F8E4D2E02B9EAB7E5169F62DC4E8FF45D9324CAEE2732747EE5FC18EDDFE9BE') {
        throw 'Use the original GitHub v17.10 source ZIP.'
    }
    Expand-Archive -LiteralPath $archive -DestinationPath $stage
    $source = Join-Path $stage 'DemulShooter-17.10'
    $edits = Get-Content -Raw -LiteralPath (Join-Path $root 'input-helper-edits.json') | ConvertFrom-Json
    $utf8 = [Text.UTF8Encoding]::new($false)
    foreach ($spec in $edits) {
        $file = Join-Path $source $spec.path
        $text = [IO.File]::ReadAllText($file).Replace("`r`n","`n")
        $crypto = [Security.Cryptography.SHA256]::Create()
        try { $hash = [BitConverter]::ToString($crypto.ComputeHash($utf8.GetBytes($text))).Replace('-', '') }
        finally { $crypto.Dispose() }
        if ($hash -ne $spec.sha256) { throw "Unexpected source revision: $($spec.path)" }
        $lines = [Collections.Generic.List[string]]::new()
        $lines.AddRange([string[]]$text.TrimEnd("`n").Split("`n"))
        for ($i = $spec.edits.Count - 1; $i -ge 0; $i--) {
            $op = $spec.edits[$i]
            $lines.RemoveRange($op.start,$op.count)
            $lines.InsertRange($op.start,[string[]]$op.lines)
        }
        [IO.File]::WriteAllText($file, (($lines -join "`n") + "`n"), $utf8)
    }
    Copy-Item -LiteralPath (Join-Path (Split-Path $root) 'Input\TC5CursorResponse.cs') -Destination (Join-Path $source 'DemulShooterX64\Games')
    $Output = [IO.Path]::GetFullPath($Output)
    [void][IO.Directory]::CreateDirectory($Output)
    $arguments = @('/nologo','/v:minimal','/p:Configuration=Release')
    if ($FrameworkPathOverride) { $arguments += "/p:FrameworkPathOverride=$FrameworkPathOverride" }
    function Build-HelperProject([string]$name, [string]$platform) {
        & $msbuild (Join-Path $source "$name\$name.csproj") @arguments "/p:Platform=$platform"
        if ($LASTEXITCODE -ne 0) { throw "Build failed for $name." }
    }
    Build-HelperProject 'DsCore' 'AnyCPU'
    $library = Join-Path $source 'DemulShooterX64\lib'
    [void][IO.Directory]::CreateDirectory($library)
    Copy-Item -LiteralPath (Join-Path $source 'DsCore\bin\Release\DsCore.dll') -Destination $library
    Build-HelperProject 'DemulShooterX64' 'x64'
    Build-HelperProject 'DemulShooter_GUI' 'AnyCPU'
    foreach ($name in 'DemulShooterX64.exe','DemulShooterX64.exe.config','DsCore.dll') {
        Copy-Item -LiteralPath (Join-Path $source "DemulShooterX64\bin\x64\Release\$name") -Destination $Output
    }
    Copy-Item -LiteralPath (Join-Path $source 'DemulShooter_GUI\bin\Release\DemulShooter_GUI.exe') -Destination $Output
} finally {
    $expectedRoot = [IO.Path]::GetFullPath([IO.Path]::GetTempPath()).TrimEnd('\') + '\'
    $resolved = (Resolve-Path -LiteralPath $stage).Path
    if ($resolved.StartsWith($expectedRoot, [StringComparison]::OrdinalIgnoreCase) -and
        (Split-Path -Leaf $resolved) -match '^TC5HelperBuild-[a-f0-9]{32}$') {
        Remove-Item -LiteralPath $resolved -Recurse -Force
    }
}
