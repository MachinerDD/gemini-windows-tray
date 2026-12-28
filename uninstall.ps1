param(
    [switch]$RemoveFiles
)

$ErrorActionPreference = 'Stop'

# Restore any hidden Gemini windows first
$exe = Join-Path $PSScriptRoot "GeminiWindowsTray.exe"
$running = Get-Process -Name "GeminiWindowsTray" -ErrorAction SilentlyContinue
if ($running) {
    $running | Stop-Process -Force
    Start-Sleep -Milliseconds 300
}

if (Test-Path -LiteralPath $exe) {
    & $exe --restore | Out-Null
}

# Remove auto-start entry
$runKey = "HKCU:\Software\Microsoft\Windows\CurrentVersion\Run"
if (Get-ItemProperty -Path $runKey -Name "GeminiWindowsTray" -ErrorAction SilentlyContinue) {
    Remove-ItemProperty -Path $runKey -Name "GeminiWindowsTray" -ErrorAction SilentlyContinue
    Write-Host "已移除开机自启项。" -ForegroundColor Green
}

if ($RemoveFiles) {
    foreach ($f in @("GeminiWindowsTray.exe", "settings.json", "README.md")) {
        $p = Join-Path $PSScriptRoot $f
        if (Test-Path -LiteralPath $p) {
            Remove-Item -LiteralPath $p -Force -ErrorAction SilentlyContinue
        }
    }
    Write-Host "已清理程序与配置文件。" -ForegroundColor Green
} else {
    Write-Host "已停止助手、恢复 Gemini 窗口并移除开机自启。如需同时删除文件，可加参数 -RemoveFiles。" -ForegroundColor Cyan
}
