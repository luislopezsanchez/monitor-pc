# Publica el ejecutable y arma el instalador MSI (por usuario, sin administrador).
# Requiere: SDK de .NET 10 y WiX 5 (dotnet tool install --global wix --version 5.0.2).
$ErrorActionPreference = 'Stop'
$raiz = Split-Path $PSScriptRoot -Parent
$env:Path += ';C:\Program Files\dotnet;' + (Join-Path $env:USERPROFILE '.dotnet\tools')

[xml]$proy = Get-Content (Join-Path $raiz 'src\MonitorPC\MonitorPC.csproj')
$version = $proy.Project.PropertyGroup.Version

dotnet publish (Join-Path $raiz 'src\MonitorPC') -c Release -r win-x64 --self-contained true `
    -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o (Join-Path $raiz 'publicado') --nologo -v q
if ($LASTEXITCODE -ne 0) { throw 'Falló la publicación' }

$msi = Join-Path $raiz "publicado\MonitorPC-$version.msi"
Push-Location $PSScriptRoot
try { wix build MonitorPC.wxs -arch x64 -d Version=$version -o $msi }
finally { Pop-Location }
if ($LASTEXITCODE -ne 0) { throw 'Falló el instalador' }
Get-Item $msi | Select-Object Name, @{ n = 'MB'; e = { [math]::Round($_.Length / 1MB, 1) } }
