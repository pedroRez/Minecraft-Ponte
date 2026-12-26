param(
    [string]$Version = "1.1.0",
    [string]$Configuration = "Release"
)

$ErrorActionPreference = "Stop"

$repoRoot = Split-Path -Parent $MyInvocation.MyCommand.Path
$projectPath = Join-Path $repoRoot "Minecraft Ponte\Minecraft Ponte.csproj"

$msbuildCandidates = @(
    "C:\Program Files (x86)\Microsoft Visual Studio\2022\BuildTools\MSBuild\Current\Bin\MSBuild.exe",
    "C:\Program Files\Microsoft Visual Studio\2022\Community\MSBuild\Current\Bin\MSBuild.exe",
    "C:\Program Files\Microsoft Visual Studio\2022\Professional\MSBuild\Current\Bin\MSBuild.exe",
    "C:\Program Files\Microsoft Visual Studio\2022\Enterprise\MSBuild\Current\Bin\MSBuild.exe",
    "C:\Program Files (x86)\Microsoft Visual Studio\18\BuildTools\MSBuild\Current\Bin\MSBuild.exe",
    "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\MSBuild.exe"
)

$msbuild = $msbuildCandidates | Where-Object { Test-Path $_ } | Select-Object -First 1
if (-not $msbuild) {
    throw "MSBuild nao encontrado nesta maquina."
}

Write-Host "Compilando com: $msbuild"
$msbuildArgs = @(
    $projectPath,
    "/t:Rebuild",
    "/p:Configuration=$Configuration",
    "/p:Platform=AnyCPU",
    "/nologo",
    "/v:minimal"
)

$refAssemblies472 = "C:\Program Files (x86)\Reference Assemblies\Microsoft\Framework\.NETFramework\v4.7.2"
if (-not (Test-Path $refAssemblies472)) {
    $frameworkFallback = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319"
    if (Test-Path $frameworkFallback) {
        $msbuildArgs += "/p:FrameworkPathOverride=$frameworkFallback"
    }
}

& $msbuild @msbuildArgs
if ($LASTEXITCODE -ne 0) {
    throw "Falha na compilacao (exit code $LASTEXITCODE)."
}

$exeSource = Join-Path $repoRoot "Minecraft Ponte\bin\$Configuration\Minecraft Ponte.exe"
if (-not (Test-Path $exeSource)) {
    throw "Executavel nao encontrado em: $exeSource"
}

$releaseRoot = Join-Path $repoRoot "release"
$portableName = "Minecraft-Ponte-Portatil-v$Version"
$portableDir = Join-Path $releaseRoot $portableName
$zipPath = Join-Path $releaseRoot "$portableName.zip"

if (Test-Path $portableDir) {
    Remove-Item -Path $portableDir -Recurse -Force
}
if (Test-Path $zipPath) {
    Remove-Item -Path $zipPath -Force
}

New-Item -ItemType Directory -Path $portableDir -Force | Out-Null
Copy-Item -Path $exeSource -Destination (Join-Path $portableDir "Minecraft Ponte.exe") -Force

$readme = @"
Minecraft Ponte (Versao Portatil v$Version)
==========================================

Como usar:
1. Extraia ou copie "Minecraft Ponte.exe" para qualquer pasta (ou pendrive).
2. Execute "Minecraft Ponte.exe" (nao precisa instalar nem rodar como administrador).
3. O icone aparecera na bandeja do sistema (perto do relogio do Windows).
4. Clique com o botao direito no icone da bandeja para ajustar o CPS de XButton1 e XButton2.

Persistencia automatica:
- Sempre que voce alterar o CPS, o programa salva automaticamente em "config.json" na mesma pasta do executavel.
- Mesmo que voce feche o programa ou desligue o computador, seus CPS continuam salvos ao abrir novamente.
"@

[System.IO.File]::WriteAllText((Join-Path $portableDir "LEIA-ME.txt"), $readme, [System.Text.UTF8Encoding]::new($false))

Compress-Archive -Path (Join-Path $portableDir "*") -DestinationPath $zipPath -Force

Write-Host ""
Write-Host "Build portatil concluido com sucesso!"
Write-Host "Pasta portatil: $portableDir"
Write-Host "Arquivo ZIP:    $zipPath"
Get-ChildItem -Path $portableDir | Select-Object Name, Length | Format-Table -AutoSize
