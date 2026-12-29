param(
    [switch]$RestoreOriginalAutoStart
)

$ErrorActionPreference = 'Stop'
$installDir = Join-Path $env:LOCALAPPDATA 'Programs\Codex Switcher UI'
$origExe = Join-Path $env:LOCALAPPDATA 'Programs\Codex Account Switcher\Codex-Account-Switcher-windows-x64.exe'
$startMenuLnk = Join-Path $env:APPDATA 'Microsoft\Windows\Start Menu\Programs\Codex Switcher.lnk'

Write-Host "正在停止 CodexSwitcherUI 与 SwitcherHost..." -ForegroundColor Cyan
Get-Process -Name 'CodexSwitcherUI','SwitcherHost' -ErrorAction SilentlyContinue | Stop-Process -Force
Start-Sleep -Milliseconds 600

if (Test-Path $installDir) {
    Remove-Item $installDir -Recurse -Force
    Write-Host "已删除安装目录：$installDir" -ForegroundColor Green
}
if (Test-Path $startMenuLnk) {
    Remove-Item $startMenuLnk -Force
    Write-Host "已移除开始菜单快捷方式。" -ForegroundColor Green
}

if ($RestoreOriginalAutoStart -and (Test-Path $origExe)) {
    Set-ItemProperty -Path 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run' -Name 'CodexAccountSwitcher' -Value ('"' + $origExe + '" --background')
    Write-Host "已将开机自启还原为原版 Codex Account Switcher。" -ForegroundColor Yellow
} else {
    $cur = (Get-ItemProperty 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run' -ErrorAction SilentlyContinue).CodexAccountSwitcher
    if ($cur -and $cur -match 'CodexSwitcherUI') {
        Remove-ItemProperty -Path 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run' -Name 'CodexAccountSwitcher' -ErrorAction SilentlyContinue
        Write-Host "已清除开机自启项。" -ForegroundColor Green
    }
}

Write-Host "卸载完成。原版账号数据目录 (%LOCALAPPDATA%\Codex Account Switcher) 未被删除。" -ForegroundColor Green
