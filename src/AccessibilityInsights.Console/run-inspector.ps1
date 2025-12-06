#!/usr/bin/env pwsh
# Script de inicio rápido para el Inspector de Accesibilidad
# Uso: .\run-inspector.ps1 [modo]
# Modos: interactive (default), inspect, monitor, scan

param(
    [Parameter(Position=0)]
    [ValidateSet('interactive', 'inspect', 'monitor', 'scan', 'help')]
    [string]$Mode = 'interactive',
    
    [Parameter()]
    [int]$ProcessId = 0,
    
    [Parameter()]
    [int]$Duration = 60,
    
    [Parameter()]
    [string]$Output = ""
)

$ErrorActionPreference = "Stop"

Write-Host ""
Write-Host "╔═══════════════════════════════════════════════════════╗" -ForegroundColor Cyan
Write-Host "║  Accessibility Insights - Console Inspector          ║" -ForegroundColor Cyan
Write-Host "╚═══════════════════════════════════════════════════════╝" -ForegroundColor Cyan
Write-Host ""

# Verificar que estamos en el directorio correcto
if (-not (Test-Path "AccessibilityInsights.Console.csproj")) {
    Write-Host "❌ Error: No se encuentra el archivo .csproj" -ForegroundColor Red
    Write-Host "   Ejecuta este script desde: src\AccessibilityInsights.Console\" -ForegroundColor Yellow
    exit 1
}

# Compilar si es necesario
Write-Host "🔨 Compilando proyecto..." -ForegroundColor Yellow
$buildOutput = dotnet build -c Release 2>&1
if ($LASTEXITCODE -ne 0) {
    Write-Host "❌ Error en compilación:" -ForegroundColor Red
    Write-Host $buildOutput
    exit 1
}
Write-Host "✅ Compilación exitosa" -ForegroundColor Green
Write-Host ""

# Construir comando
$command = @('run', '--', $Mode)

switch ($Mode) {
    'interactive' {
        Write-Host "🎯 Iniciando Modo Interactivo" -ForegroundColor Cyan
        Write-Host ""
        Write-Host "Controles disponibles:" -ForegroundColor Yellow
        Write-Host "  I       - Toggle inspector (hover sobre elementos)" -ForegroundColor White
        Write-Host "  E       - Toggle monitor de eventos" -ForegroundColor White
        Write-Host "  F       - Inspeccionar elemento con foco" -ForegroundColor White
        Write-Host "  C       - Limpiar consola" -ForegroundColor White
        Write-Host "  X       - Exportar eventos a JSON" -ForegroundColor White
        Write-Host "  H       - Mostrar ayuda" -ForegroundColor White
        Write-Host "  Q / ESC - Salir" -ForegroundColor White
        Write-Host ""
        
        if ($ProcessId -gt 0) {
            $command += @('--process', $ProcessId)
            Write-Host "📍 Monitoreando proceso ID: $ProcessId" -ForegroundColor Cyan
        }
    }
    
    'inspect' {
        Write-Host "🔍 Iniciando Inspector de Elementos" -ForegroundColor Cyan
        Write-Host "   Duración: $Duration segundos" -ForegroundColor White
        Write-Host "   Presiona ESC para detener antes" -ForegroundColor Yellow
        Write-Host ""
        
        $command += @('--duration', $Duration)
    }
    
    'monitor' {
        if ($ProcessId -eq 0) {
            Write-Host "❌ Error: Se requiere Process ID" -ForegroundColor Red
            Write-Host "   Uso: .\run-inspector.ps1 monitor -ProcessId 12345" -ForegroundColor Yellow
            Write-Host ""
            Write-Host "💡 Tip: Encuentra el PID con: tasklist | findstr 'NombreApp'" -ForegroundColor Cyan
            exit 1
        }
        
        Write-Host "📢 Iniciando Monitor de Eventos" -ForegroundColor Cyan
        Write-Host "   Process ID: $ProcessId" -ForegroundColor White
        Write-Host "   Duración: $Duration segundos" -ForegroundColor White
        
        $command += @('--process', $ProcessId, '--duration', $Duration)
        
        if ($Output) {
            $command += @('--output', $Output)
            Write-Host "   Output: $Output" -ForegroundColor White
        }
        Write-Host ""
    }
    
    'scan' {
        if ($ProcessId -eq 0) {
            Write-Host "❌ Error: Se requiere Process ID" -ForegroundColor Red
            Write-Host "   Uso: .\run-inspector.ps1 scan -ProcessId 12345" -ForegroundColor Yellow
            Write-Host ""
            Write-Host "💡 Tip: Encuentra el PID con: tasklist | findstr 'NombreApp'" -ForegroundColor Cyan
            exit 1
        }
        
        Write-Host "🔬 Iniciando Escaneo de Accesibilidad" -ForegroundColor Cyan
        Write-Host "   Process ID: $ProcessId" -ForegroundColor White
        
        $command += @('--process', $ProcessId)
        
        if ($Output) {
            $command += @('--output', $Output)
            Write-Host "   Output: $Output" -ForegroundColor White
        }
        Write-Host ""
    }
    
    'help' {
        Write-Host "📖 Ayuda - Inspector de Accesibilidad" -ForegroundColor Cyan
        Write-Host ""
        Write-Host "Uso:" -ForegroundColor Yellow
        Write-Host "  .\run-inspector.ps1 [modo] [opciones]" -ForegroundColor White
        Write-Host ""
        Write-Host "Modos disponibles:" -ForegroundColor Yellow
        Write-Host "  interactive  - Modo interactivo con controles de teclado (default)" -ForegroundColor White
        Write-Host "  inspect      - Inspector de elementos en vivo" -ForegroundColor White
        Write-Host "  monitor      - Monitor de eventos de accesibilidad" -ForegroundColor White
        Write-Host "  scan         - Escaneo completo de un proceso" -ForegroundColor White
        Write-Host "  help         - Muestra esta ayuda" -ForegroundColor White
        Write-Host ""
        Write-Host "Ejemplos:" -ForegroundColor Yellow
        Write-Host "  .\run-inspector.ps1" -ForegroundColor White
        Write-Host "  .\run-inspector.ps1 interactive" -ForegroundColor White
        Write-Host "  .\run-inspector.ps1 inspect -Duration 30" -ForegroundColor White
        Write-Host "  .\run-inspector.ps1 monitor -ProcessId 12345 -Output events.json" -ForegroundColor White
        Write-Host "  .\run-inspector.ps1 scan -ProcessId 12345" -ForegroundColor White
        Write-Host ""
        Write-Host "Para más información:" -ForegroundColor Yellow
        Write-Host "  dotnet run -- --help" -ForegroundColor White
        Write-Host ""
        exit 0
    }
}

# Ejecutar comando
Write-Host "▶️  Ejecutando..." -ForegroundColor Green
Write-Host ""

& dotnet $command

Write-Host ""
Write-Host "✅ Inspector finalizado" -ForegroundColor Green
Write-Host ""
