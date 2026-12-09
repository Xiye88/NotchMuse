param(
    [string]$Configuration = "Release",
    [string]$Runtime = "win-x64",
    [string]$Version = "",
    [switch]$RequireInstaller
)
$ErrorActionPreference = "Stop"

# SmallestSize is available in PowerShell 7, including when CI starts this script with powershell.exe.
if ($PSVersionTable.PSEdition -eq "Desktop") {
    $pwsh = (Get-Command pwsh -ErrorAction Stop).Source
    $scriptArgs = @("-Configuration", $Configuration, "-Runtime", $Runtime)
    if ($Version) { $scriptArgs += @("-Version", $Version) }
    if ($RequireInstaller) { $scriptArgs += "-RequireInstaller" }
    & $pwsh -NoProfile -ExecutionPolicy Bypass -File $PSCommandPath @scriptArgs
    if ($LASTEXITCODE -ne 0) { throw "Windows release packaging failed" }
    return
}

$windowsRoot = Split-Path -Parent $PSScriptRoot
$project = Join-Path $windowsRoot "src\NotchMuse.App\NotchMuse.App.csproj"
$output = Join-Path $windowsRoot "artifacts\release"
$publishDir = Join-Path $output "publish"
$portableDir = Join-Path $output "portable"
$portableZip = Join-Path $output "NotchMuse-Windows-win-x64-portable.zip"
$installer = Join-Path $output "NotchMuse-Windows-Setup.exe"
$checksums = Join-Path $output "SHA256SUMS.txt"

$iscc = (Get-Command ISCC.exe -CommandType Application -ErrorAction SilentlyContinue).Source
if (-not $iscc -and ${env:ProgramFiles(x86)}) {
    $defaultIscc = Join-Path ${env:ProgramFiles(x86)} "Inno Setup 6\ISCC.exe"
    if (Test-Path -LiteralPath $defaultIscc -PathType Leaf) { $iscc = $defaultIscc }
}
if ($RequireInstaller -and -not $iscc) { throw "ISCC.exe is required to build the installer" }

$env:LIB = $null
$dotnet = (Get-Command dotnet -ErrorAction Stop).Source
$publishArgs = @(
    "publish", $project, "-c", $Configuration, "-r", $Runtime, "--self-contained", "true",
    "-p:PublishSingleFile=true", "-p:EnableCompressionInSingleFile=true",
    "-p:IncludeNativeLibrariesForSelfExtract=true", "-p:IncludeAllContentForSelfExtract=true",
    "-p:DebugType=none", "-p:DebugSymbols=false"
)
# Preserve the quotes around the semicolon-delimited MSBuild property in native argv.
if ($PSVersionTable.PSVersion -ge [version]"7.3") {
    $publishArgs += '-p:SatelliteResourceLanguages="en;zh-Hans"'
} else {
    $publishArgs += '-p:SatelliteResourceLanguages=\"en;zh-Hans\"'
}
$publishArgs += @("-o", $publishDir)
if ($Version) {
    $numericVersion = ($Version -split '[-+]', 2)[0]
    $publishArgs += @("-p:Version=$Version", "-p:AssemblyVersion=$numericVersion.0",
        "-p:FileVersion=$numericVersion.0", "-p:InformationalVersion=$Version")
}
& $dotnet @publishArgs
if ($LASTEXITCODE -ne 0) { throw "dotnet publish failed" }

New-Item -ItemType Directory -Force $portableDir | Out-Null
Copy-Item (Join-Path $publishDir "NotchMuse.App.exe") (Join-Path $portableDir "NotchMuse.exe") -Force
@'
NotchMuse for Windows / NotchMuse Windows 版

Extract the ZIP, then double-click NotchMuse.exe. No installation is required.
If SmartScreen appears, verify the download against SHA256SUMS.txt from the official source before choosing More info > Run anyway.

解压 ZIP 后双击 NotchMuse.exe，无需安装。
如果 SmartScreen 弹出提示，请先用官方来源提供的 SHA256SUMS.txt 校验下载文件，再选择「更多信息」>「仍要运行」。

https://notchmuse.com/windows/
'@ | Set-Content -LiteralPath (Join-Path $portableDir "README.txt") -Encoding utf8BOM

foreach ($path in @($checksums, $portableZip, $installer)) {
    if (Test-Path -LiteralPath $path -PathType Leaf) { Remove-Item -LiteralPath $path -Force }
}
[System.IO.Compression.ZipFile]::CreateFromDirectory(
    $portableDir, $portableZip, [System.IO.Compression.CompressionLevel]::SmallestSize, $false)

$assets = @($portableZip)
if ($iscc) {
    $installerArgs = @()
    if ($Version) { $installerArgs += "/DMyAppVersion=$Version" }
    $installerArgs += Join-Path $windowsRoot "installer\NotchMuse.iss"
    & $iscc @installerArgs
    if ($LASTEXITCODE -ne 0) { throw "ISCC failed" }
    $assets += $installer
} else {
    Write-Warning "ISCC.exe was not found. Built the portable ZIP only."
}

$hashLines = foreach ($path in $assets) {
    $file = Get-Item -LiteralPath $path
    $hash = (Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash.ToLowerInvariant()
    Write-Host ("{0}: {1} bytes ({2:F6} MB)" -f $file.Name, $file.Length, ($file.Length / 1000000))
    "$hash  $($file.Name)"
}
$hashLines | Set-Content -LiteralPath $checksums -Encoding ascii
Get-Content -LiteralPath $checksums
