# =====================================================================
# SRGMEE - publicar a aplicação e (se o Inno Setup estiver instalado)
# gerar o instalador SRGMEE-Setup-<versão>.exe.
#
# Uso (PowerShell, na pasta do repositório):
#   .\instalador\publicar.ps1
#
# Resultado:
#   instalador\publicado\SRGMEE.Desktop.exe (aplicação, já com o .NET incluído)
#   instalador\saida\SRGMEE-Setup-1.0.0.exe (instalador, se houver Inno Setup)
# =====================================================================
$ErrorActionPreference = "Stop"
$raiz = Split-Path -Parent $PSScriptRoot
$publicado = Join-Path $PSScriptRoot "publicado"

Write-Host "1/2  A publicar a aplicação (Release, win-x64, com o .NET incluído)..."
if (Test-Path $publicado) { Remove-Item $publicado -Recurse -Force }
dotnet publish (Join-Path $raiz "SRGMEE.Desktop\SRGMEE.Desktop.csproj") `
    -c Release -r win-x64 --self-contained true `
    -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true `
    -p:EnableCompressionInSingleFile=true -p:DebugType=none `
    -o $publicado
if ($LASTEXITCODE -ne 0) { throw "dotnet publish falhou." }

# Nunca incluir a configuração com a palavra-passe no instalador.
Remove-Item (Join-Path $publicado "appsettings.local.json") -ErrorAction SilentlyContinue

Write-Host "2/2  A gerar o instalador com o Inno Setup..."
$iscc = @(
    (Get-Command iscc.exe -ErrorAction SilentlyContinue | Select-Object -ExpandProperty Source),
    "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe",
    "$env:ProgramFiles\Inno Setup 6\ISCC.exe",
    "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe"
) | Where-Object { $_ -and (Test-Path $_) } | Select-Object -First 1

if (-not $iscc) {
    Write-Warning "Inno Setup 6 não encontrado. Instale-o (https://jrsoftware.org/isdl.php ou 'winget install JRSoftware.InnoSetup') e corra de novo este script."
    Write-Host "A aplicação publicada já está em: $publicado"
    exit 0
}
& $iscc (Join-Path $PSScriptRoot "SRGMEE.iss")
if ($LASTEXITCODE -ne 0) { throw "O Inno Setup falhou." }
Write-Host "Instalador criado em: $(Join-Path $PSScriptRoot 'saida')"
