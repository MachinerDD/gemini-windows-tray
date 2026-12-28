param(
    [string]$InstallDir = "",
    [switch]$AutoStart,
    [switch]$NoLaunch
)

$ErrorActionPreference = 'Stop'

# Default install directory: prefer D:\GeminiTray if D:\ exists, otherwise LocalAppData\GeminiWindowsTray
if ([string]::IsNullOrWhiteSpace($InstallDir)) {
    if (Test-Path "D:\") {
        $InstallDir = "D:\GeminiTray"
    } else {
        $InstallDir = Join-Path $env:LOCALAPPDATA "GeminiWindowsTray"
    }
}

$srcExe = Join-Path $PSScriptRoot "GeminiWindowsTray.exe"
if (-not (Test-Path -LiteralPath $srcExe)) {
    $buildScript = Join-Path $PSScriptRoot "build.ps1"
    if (Test-Path -LiteralPath $buildScript) {
        Write-Host "未找到预编译 EXE，正在调用 build.ps1 从源码编译..." -ForegroundColor Cyan
        & powershell.exe -NoProfile -ExecutionPolicy Bypass -File $buildScript
        if ($LASTEXITCODE -ne 0) { throw "编译失败。" }
    } else {
        throw "未找到 GeminiWindowsTray.exe，请先编译或下载完整安装包。"
    }
}

# Stop existing instance if running
$running = Get-Process -Name "GeminiWindowsTray" -ErrorAction SilentlyContinue
if ($running) {
    Write-Host "正在停止旧版 GeminiWindowsTray 进程..." -ForegroundColor Yellow
    $running | Stop-Process -Force
    Start-Sleep -Milliseconds 400
}

$installFull = [System.IO.Path]::GetFullPath($InstallDir)
$srcFull = [System.IO.Path]::GetFullPath($PSScriptRoot)

if (-not (Test-Path -LiteralPath $installFull)) {
    New-Item -ItemType Directory -Path $installFull -Force | Out-Null
}

$targetExe = Join-Path $installFull "GeminiWindowsTray.exe"
if ($installFull.TrimEnd('\') -ine $srcFull.TrimEnd('\')) {
    Copy-Item -LiteralPath $srcExe -Destination $targetExe -Force
    foreach ($extra in @("README.md", "uninstall.ps1")) {
        $p = Join-Path $PSScriptRoot $extra
        if (Test-Path -LiteralPath $p) {
            Copy-Item -LiteralPath $p -Destination (Join-Path $installFull $extra) -Force
        }
    }
}

if ($AutoStart) {
    $runKey = "HKCU:\Software\Microsoft\Windows\CurrentVersion\Run"
    Set-ItemProperty -Path $runKey -Name "GeminiWindowsTray" -Value ('"' + $targetExe + '"')
    Write-Host "已开启当前用户开机自启 -> $targetExe" -ForegroundColor Green
}

Write-Host "安装完成: $targetExe" -ForegroundColor Green

if (-not $NoLaunch) {
    Start-Process -FilePath $targetExe
    Write-Host "已启动 GeminiWindowsTray（再次双击该程序可随时打开设置窗口）。" -ForegroundColor Cyan
}
