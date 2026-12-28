#Requires -Version 5.1
<#
    Baixa o pacote oficial da MAXSUN, extrai o driver de ponte I2C sem executar
    o instalador e confere todos os hashes SHA-256. O driver não é
    redistribuído neste repositório.
    Fluxo baseado em NeneNyann/maxsun-b580-rgb (MIT).

    Se o download falhar, baixe o ZIP pelo navegador e use:
        .\get-driver.ps1 -ZipPath C:\caminho\Light_Controller_Driver.zip

    O instalador usa -DriverDir e -WorkDir para trabalhar só em pastas protegidas.
#>
param([string]$ZipPath, [string]$DriverDir, [string]$WorkDir)

$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'

$Root = Split-Path -Parent $MyInvocation.MyCommand.Path
if (-not $DriverDir) { $DriverDir = Join-Path $Root 'src\RGBIcraft\Resources\Driver' }
if (-not $WorkDir) { $WorkDir = $env:TEMP }

# O endereço oficial passou a servir outro driver, por isso o Internet Archive vem primeiro.
$OfficialUrl = 'https://download.maxsun.com.cn:8443/vga/intel/Graphic_Light_Controller/Light_Controller_Driver.zip'
$DriverUrls = @("https://web.archive.org/web/20250607024956if_/$OfficialUrl", $OfficialUrl)
$InnoUrl = 'https://github.com/UserUnknownFactor/innoextract_win/releases/download/670/innoextract670.zip'

$ZipHash = '253E7CB9695BAA5D1CD500A4CBD6BF4AE2728830138432A2B29671A1239E09D9'
$SetupHash = '386FC59F82FE1F921816227976715C6E4E1CA68AC038F14786D2140ED0F8373F'
$InnoHash = '79B69B9B1FCD98F42CCD4B245EFDF6A03BCFB674BA6AF482F5A46891C9ED4D14'
$DriverHashes = @{
    'IntelXeGraphicI2cDeviceDriver.sys' = 'B3E9B76DA94FA1B6D3DBD19593238D0C841F191E628776B41A8754019CCBC6AC'
    'IntelXeGraphicI2cDeviceDriver.inf' = '9DEB9A88F15031025A947413D4954EFB6938B6DB71D26ECFBE75B6CB3DF12CD7'
    'IntelXeGraphicI2cDeviceDriver.cat' = '440EF8D11BFC4B03096F029BD37527A5955F93BBE4D6970B6A42D9AC29AB3995'
}

function Assert-Hash([string]$Path, [string]$Expected) {
    $actual = (Get-FileHash -LiteralPath $Path -Algorithm SHA256).Hash
    if ($actual -ne $Expected) {
        throw "SHA-256 diferente para $Path`nEsperado: $Expected`nAtual:    $actual"
    }
}

function Find-File([string]$Directory, [string]$Name) {
    $file = Get-ChildItem -LiteralPath $Directory -Recurse -File -Filter $Name | Select-Object -First 1
    if (-not $file) { throw "$Name não foi encontrado no pacote." }
    return $file.FullName
}

$missing = $DriverHashes.Keys | Where-Object {
    $path = Join-Path $DriverDir $_
    -not (Test-Path -LiteralPath $path) -or (Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash -ne $DriverHashes[$_]
}
if (-not $missing) {
    Write-Host "Driver ja conferido em $DriverDir"
    return
}

[Net.ServicePointManager]::SecurityProtocol = [Net.ServicePointManager]::SecurityProtocol -bor [Net.SecurityProtocolType]::Tls12
$Work = Join-Path $WorkDir ('rgbicraft-driver-' + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Force -Path $Work, $DriverDir | Out-Null

try {
    $zip = Join-Path $Work 'driver.zip'
    if ($ZipPath) {
        Copy-Item -LiteralPath $ZipPath -Destination $zip
        Assert-Hash $zip $ZipHash
    }
    else {
        $ready = $false
        foreach ($url in $DriverUrls) {
            Write-Host "[1/3] Baixando $url"
            try {
                Invoke-WebRequest -UseBasicParsing -Uri $url -OutFile $zip
                Assert-Hash $zip $ZipHash
                $ready = $true
                break
            }
            catch { Write-Warning $_.Exception.Message }
        }
        if (-not $ready) { throw 'Nenhum endereço entregou o pacote esperado. Baixe o ZIP manualmente e use -ZipPath.' }
    }

    Write-Host '[2/3] Extraindo sem executar o instalador...'
    $vendor = Join-Path $Work 'vendor'
    Expand-Archive -LiteralPath $zip -DestinationPath $vendor
    $setup = Find-File $vendor 'MaxSun Xe Graphic Light Controller Setup.exe'
    Assert-Hash $setup $SetupHash

    $innoZip = Join-Path $Work 'innoextract.zip'
    Invoke-WebRequest -UseBasicParsing -Uri $InnoUrl -OutFile $innoZip
    Assert-Hash $innoZip $InnoHash
    $innoDir = Join-Path $Work 'innoextract'
    Expand-Archive -LiteralPath $innoZip -DestinationPath $innoDir
    $inno = Find-File $innoDir 'innoextract.exe'

    $out = Join-Path $Work 'out'
    New-Item -ItemType Directory -Path $out | Out-Null
    & $inno -d $out $setup | Out-Null
    if ($LASTEXITCODE -ne 0) { throw "innoextract falhou com código $LASTEXITCODE." }

    Write-Host '[3/3] Conferindo e copiando o driver...'
    foreach ($name in $DriverHashes.Keys) {
        $file = Find-File $out $name
        Assert-Hash $file $DriverHashes[$name]
        Copy-Item -Force -LiteralPath $file -Destination (Join-Path $DriverDir $name)
    }

    Write-Host "Driver pronto em $DriverDir"
}
finally {
    Remove-Item -LiteralPath $Work -Recurse -Force -ErrorAction SilentlyContinue
}
