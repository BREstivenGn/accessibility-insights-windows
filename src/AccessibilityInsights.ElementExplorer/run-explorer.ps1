# Element Explorer - Script de Ejecucion Rapida
# ==============================================

Write-Host ""
Write-Host "=========================================================" -ForegroundColor Cyan
Write-Host "          Element Explorer - Quick Launcher             " -ForegroundColor Cyan
Write-Host "=========================================================" -ForegroundColor Cyan
Write-Host ""

$projectPath = $PSScriptRoot
$projectFile = Join-Path $projectPath "AccessibilityInsights.ElementExplorer.csproj"

# Verificar que existe el proyecto
if (-not (Test-Path $projectFile)) {
    Write-Host "Error: No se encuentra el archivo del proyecto" -ForegroundColor Red
    Write-Host "Ruta esperada: $projectFile" -ForegroundColor Gray
    exit 1
}

# Verificar que dotnet esta instalado
$dotnetInstalled = $false
try {
    $dotnetVersion = & dotnet --version 2>$null
    if ($LASTEXITCODE -eq 0) {
        $dotnetInstalled = $true
        Write-Host "OK - .NET SDK detectado: $dotnetVersion" -ForegroundColor Green
    }
}
catch {
    $dotnetInstalled = $false
}

if (-not $dotnetInstalled) {
    Write-Host "Error: .NET SDK no esta instalado" -ForegroundColor Red
    Write-Host "Descargalo desde: https://dotnet.microsoft.com/download" -ForegroundColor Gray
    exit 1
}

Write-Host ""
Write-Host "Compilando proyecto..." -ForegroundColor Yellow

# Compilar el proyecto
$buildOutput = dotnet build $projectFile -c Release 2>&1

if ($LASTEXITCODE -ne 0) {
    Write-Host ""
    Write-Host "Error al compilar el proyecto:" -ForegroundColor Red
    Write-Host $buildOutput -ForegroundColor Gray
    exit 1
}

Write-Host "OK - Compilacion exitosa" -ForegroundColor Green
Write-Host ""
Write-Host "Iniciando Element Explorer..." -ForegroundColor Cyan
Write-Host ""
Write-Host "=========================================================" -ForegroundColor DarkGray
Write-Host ""

# Ejecutar el proyecto
dotnet run --project $projectFile --no-build -c Release

Write-Host ""
Write-Host "=========================================================" -ForegroundColor DarkGray
Write-Host ""
Write-Host "OK - Exploracion finalizada" -ForegroundColor Green
Write-Host ""

# Mostrar archivos JSON generados
$jsonFiles = Get-ChildItem -Path $projectPath -Filter "elements_*.json" -ErrorAction SilentlyContinue |
             Sort-Object LastWriteTime -Descending |
             Select-Object -First 5

if ($jsonFiles -and $jsonFiles.Count -gt 0) {
    Write-Host "Archivos JSON recientes:" -ForegroundColor Cyan
    foreach ($file in $jsonFiles) {
        $size = [math]::Round($file.Length / 1KB, 2)
        $timestamp = $file.LastWriteTime.ToString("yyyy-MM-dd HH:mm:ss")
        $fileName = $file.Name
        Write-Host "  - $fileName - $size KB - $timestamp" -ForegroundColor Gray
    }
    Write-Host ""
}
