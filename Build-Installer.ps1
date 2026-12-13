[CmdletBinding()]
param(
    [Parameter(Mandatory)] [string] $AppPublishDir,
    [Parameter(Mandatory)] [string] $InnoCompiler,
    [string] $Version = '0.1.0-beta.1',
    [string] $OutputDir = (Join-Path $PSScriptRoot 'artifacts/release')
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

if ($Version -notmatch '^\d+\.\d+\.\d+(?:-[A-Za-z0-9.-]+)?$') {
    throw "Invalid package version: $Version"
}

$AppPublishDir = (Get-Item -LiteralPath $AppPublishDir).FullName
$InnoCompiler = (Get-Item -LiteralPath $InnoCompiler).FullName
$OutputDir = [IO.Path]::GetFullPath($OutputDir)
foreach ($name in @('Astreis.UI.exe', 'Astreis.UI.dll', 'Microsoft.UI.Xaml.dll', 'hostfxr.dll')) {
    if (!(Test-Path -LiteralPath (Join-Path $AppPublishDir $name) -PathType Leaf)) {
        throw "A self-contained Astreis x64 publish directory is required. Missing $name."
    }
}

$publishedVersion = (Get-Item -LiteralPath (Join-Path $AppPublishDir 'Astreis.UI.dll')).VersionInfo.ProductVersion.Split('+')[0]
if ($publishedVersion -ne $Version) {
    throw "The Astreis build is version $publishedVersion, but the installer was requested for $Version."
}

$intermediate = Join-Path $PSScriptRoot 'artifacts/build'
$engineDir = Join-Path $intermediate 'engine'
$bootstrapDir = Join-Path $intermediate 'bootstrap'
New-Item -ItemType Directory -Path $OutputDir, $engineDir, $bootstrapDir -Force | Out-Null

& $InnoCompiler /Qp "/O$engineDir" "/DAppVersion=$Version" "/DAppPublishDir=$AppPublishDir" (Join-Path $PSScriptRoot 'Install.iss')
if ($LASTEXITCODE -ne 0) { throw "Inno Setup compilation failed ($LASTEXITCODE)." }

$engine = Join-Path $engineDir 'Astreis.Install.exe'
$digestFile = "$engine.sha256"
(Get-FileHash -LiteralPath $engine -Algorithm SHA256).Hash | Set-Content -LiteralPath $digestFile -Encoding ascii

$project = Join-Path $PSScriptRoot 'Setup/Astreis.Setup.csproj'
dotnet publish $project -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true `
    -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -p:DebugType=None -p:DebugSymbols=false `
    "-p:Version=$Version" "-p:SetupPayload=$engine" "-p:SetupPayloadHash=$digestFile" -o $bootstrapDir --nologo
if ($LASTEXITCODE -ne 0) { throw "The setup interface build failed ($LASTEXITCODE)." }

$setup = Join-Path $OutputDir "Astreis-Win-Setup-$Version-x64.exe"
Copy-Item -LiteralPath (Join-Path $bootstrapDir 'Astreis-Setup.exe') -Destination $setup -Force
$probe = Start-Process -FilePath $setup -ArgumentList '--verify-payload' -WindowStyle Hidden -Wait -PassThru
if ($probe.ExitCode -ne 0) { throw 'The published installer could not verify its embedded payload.' }

$hash = (Get-FileHash -LiteralPath $setup -Algorithm SHA256).Hash.ToLowerInvariant()
"$hash  $([IO.Path]::GetFileName($setup))" | Set-Content -LiteralPath "$setup.sha256" -Encoding ascii
Get-Item -LiteralPath $setup, "$setup.sha256" | Select-Object FullName, Length
