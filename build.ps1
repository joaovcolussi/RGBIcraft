#Requires -Version 5.1
<#
    Gera o executável portátil do RGBIcraft em .\dist\RGBIcraft.exe.
    Requer o SDK do .NET 10 (https://dotnet.microsoft.com/download).

    Com -Installer, gera .\dist\RGBIcraft-Setup-<versão>.exe, que não contém o
    driver: ele é baixado durante a instalação. Requer também o NSIS 3
    (https://nsis.sourceforge.io).
#>
param([switch]$Installer)

$ErrorActionPreference = 'Stop'
$Root = Split-Path -Parent $MyInvocation.MyCommand.Path
Set-Location $Root

$DriverDir = Join-Path $Root 'src\RGBIcraft\Resources\Driver'
if ($Installer) {
    $makensis = (Get-Command makensis -ErrorAction SilentlyContinue).Source
    if (-not $makensis) { $makensis = Join-Path ${env:ProgramFiles(x86)} 'NSIS\makensis.exe' }
    if (-not (Test-Path -LiteralPath $makensis)) { throw 'NSIS 3 não encontrado. Instale de https://nsis.sourceforge.io.' }

    [xml]$csproj = Get-Content -LiteralPath (Join-Path $Root 'src\RGBIcraft\RGBIcraft.csproj')
    $version = [string]($csproj.Project.PropertyGroup.Version | Where-Object { $_ })
    dotnet publish 'src\RGBIcraft\RGBIcraft.csproj' -c Release -r win-x64 --self-contained true `
        -p:PublishSingleFile=true -p:EnableCompressionInSingleFile=true `
        -p:IncludeNativeLibrariesForSelfExtract=true -p:EmbedDriver=false -o 'dist\app'
    if ($LASTEXITCODE -ne 0) { throw "dotnet publish falhou com código $LASTEXITCODE." }

    & $makensis "-DVERSION=$version" 'installer\RGBIcraft.nsi'
    if ($LASTEXITCODE -ne 0) { throw "makensis falhou com código $LASTEXITCODE." }
    Write-Host "Pronto: dist\RGBIcraft-Setup-$version.exe"
    return
}

$ExpectedHashes = @{
    'IntelXeGraphicI2cDeviceDriver.sys' = 'B3E9B76DA94FA1B6D3DBD19593238D0C841F191E628776B41A8754019CCBC6AC'
    'IntelXeGraphicI2cDeviceDriver.inf' = '9DEB9A88F15031025A947413D4954EFB6938B6DB71D26ECFBE75B6CB3DF12CD7'
    'IntelXeGraphicI2cDeviceDriver.cat' = '440EF8D11BFC4B03096F029BD37527A5955F93BBE4D6970B6A42D9AC29AB3995'
}

if ($ExpectedHashes.Keys | Where-Object { -not (Test-Path -LiteralPath (Join-Path $DriverDir $_)) }) {
    & (Join-Path $Root 'get-driver.ps1')
}

foreach ($name in $ExpectedHashes.Keys) {
    $path = Join-Path $DriverDir $name
    if (-not (Test-Path -LiteralPath $path)) {
        throw "Arquivo de driver ausente: $path"
    }

    $actual = (Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash
    if ($actual -ne $ExpectedHashes[$name]) {
        throw "SHA-256 diferente para $name.`nEsperado: $($ExpectedHashes[$name])`nAtual:    $actual"
    }
}

$Output = Join-Path $Root 'dist'
$Project = Join-Path $Root 'src\RGBIcraft\RGBIcraft.csproj'

Write-Host '[1/2] Compilando e publicando (win-x64, arquivo único, autor contido)...'
dotnet publish $Project `
    -c Release `
    -r win-x64 `
    --self-contained true `
    -p:PublishSingleFile=true `
    -p:EnableCompressionInSingleFile=true `
    -p:IncludeNativeLibrariesForSelfExtract=true `
    -p:DebugType=none `
    -p:DebugSymbols=false `
    -o $Output

if ($LASTEXITCODE -ne 0) {
    throw "dotnet publish falhou com código $LASTEXITCODE."
}

$Exe = Join-Path $Output 'RGBIcraft.exe'
if (-not (Test-Path -LiteralPath $Exe)) {
    throw "O executável não foi gerado em $Exe."
}

$Size = [Math]::Round((Get-Item -LiteralPath $Exe).Length / 1MB, 1)
Write-Host "[2/2] Pronto: $Exe ($Size MB)"
