param(
    [switch]$KeepAntigravity,
    [switch]$NoAutoStart,
    [switch]$Rebuild
)

$ErrorActionPreference = 'Stop'

# Support both local execution (.\install.ps1) and remote one-liner (irm .../install.ps1 | iex)
$scriptPath = $MyInvocation.MyCommand.Path
$remoteTempDir = $null
if ([string]::IsNullOrWhiteSpace($scriptPath)) {
    $baseUrl = 'https://raw.githubusercontent.com/WalkGod-Lei/wg-skills/main/wg-codex-switcher-ui'
    $remoteTempDir = Join-Path ([System.IO.Path]::GetTempPath()) ("wg-codex-switcher-ui-" + [Guid]::NewGuid().ToString('N'))
    New-Item -ItemType Directory -Force -Path (Join-Path $remoteTempDir 'src') | Out-Null
    New-Item -ItemType Directory -Force -Path (Join-Path $remoteTempDir 'ui') | Out-Null

    Write-Host "===============================================" -ForegroundColor DarkGray
    Write-Host " Codex Switcher UI (Warm Paper Instrument)" -ForegroundColor Cyan
    Write-Host " 正在从 GitHub 拉取最新源码..." -ForegroundColor Cyan
    Write-Host "===============================================" -ForegroundColor DarkGray

    [Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12
    $remoteFiles = @('src/Program.cs', 'ui/index.html', 'build.ps1', 'uninstall.ps1', 'README.md')
    foreach ($rf in $remoteFiles) {
        $dst = Join-Path $remoteTempDir ($rf -replace '/', '\')
        Invoke-WebRequest -Uri "$baseUrl/$rf" -OutFile $dst -UseBasicParsing
    }
    $root = $remoteTempDir
} else {
    $root = Split-Path -Parent $scriptPath
    Write-Host "===============================================" -ForegroundColor DarkGray
    Write-Host " Codex Switcher UI (Warm Paper Instrument)" -ForegroundColor Cyan
    Write-Host " 一键部署与纯 Codex 隔离配置脚本" -ForegroundColor Cyan
    Write-Host "===============================================" -ForegroundColor DarkGray
}

$distDir = Join-Path $root 'dist'
$installDir = Join-Path $env:LOCALAPPDATA 'Programs\Codex Switcher UI'
$switcherDataDir = Join-Path $env:LOCALAPPDATA 'Codex Account Switcher'
$installedExe = Join-Path $installDir 'CodexSwitcherUI.exe'

try {
    # 1. Check WebView2 Runtime
    $wv2Keys = @(
        'HKLM:\SOFTWARE\WOW6432Node\Microsoft\EdgeUpdate\Clients\{F3017226-FE2A-4295-8BDF-00C3A9A7E4C5}',
        'HKCU:\Software\Microsoft\EdgeUpdate\Clients\{F3017226-FE2A-4295-8BDF-00C3A9A7E4C5}'
    )
    $hasWv2 = $false
    foreach ($k in $wv2Keys) {
        if (Test-Path $k) {
            $pv = (Get-ItemProperty $k -ErrorAction SilentlyContinue).pv
            if ($pv -and $pv -ne '0.0.0.0') { $hasWv2 = $true; break }
        }
    }
    if (-not $hasWv2) {
        Write-Warning "未检测到 Microsoft Edge WebView2 Runtime。Windows 11 默认自带；如为 Windows 10，请先安装微软官方 WebView2 Runtime。"
    }

    # 2. Check SwitcherHost.exe availability
    $hostPatched = Join-Path $switcherDataDir 'patched-runtime\SwitcherHost.exe'
    $hostRuntimeRoot = Join-Path $env:LOCALAPPDATA 'Codex Account Switcher Runtime'
    $hostFound = Test-Path $hostPatched
    if (-not $hostFound -and (Test-Path $hostRuntimeRoot)) {
        $cand = Get-ChildItem -Path $hostRuntimeRoot -Directory -ErrorAction SilentlyContinue |
            ForEach-Object { Join-Path $_.FullName 'SwitcherHost.exe' } |
            Where-Object { Test-Path $_ } | Select-Object -First 1
        if ($cand) { $hostFound = $true }
    }
    if (-not $hostFound) {
        Write-Warning "未在本机检测到 SwitcherHost.exe。"
        Write-Warning "请先安装并运行一次原版 Codex Account Switcher（让它释放 SwitcherHost 核心与登录数据），然后再重新运行本脚本。"
        Write-Warning "原版项目地址：https://github.com/liuzhao1225/codex-account-switcher"
    }

    # 3. Build from source if dist is missing or -Rebuild specified
    $distExe = Join-Path $distDir 'CodexSwitcherUI.exe'
    if ($Rebuild -or !(Test-Path $distExe) -or !(Test-Path (Join-Path $distDir 'ui\index.html'))) {
        Write-Host "[1/5] 未检测到现成构建产物，开始自动源码编译..." -ForegroundColor Cyan
        powershell -NoProfile -ExecutionPolicy Bypass -File (Join-Path $root 'build.ps1')
        if ($LASTEXITCODE -ne 0) { throw "源码编译失败，退出码：$LASTEXITCODE" }
    } else {
        Write-Host "[1/5] 检测到预编译离线包，跳过编译直接部署..." -ForegroundColor Green
    }

    # 4. Stop running switchers cleanly
    Write-Host "[2/5] 正在停止旧版/运行中的 Switcher 进程..." -ForegroundColor Cyan
    Get-Process -Name 'Codex-Account-Switcher-windows-x64','CodexSwitcherUI','SwitcherHost' -ErrorAction SilentlyContinue | Stop-Process -Force
    Start-Sleep -Milliseconds 700

    # 5. Clean Antigravity entries from accounts.json & usage-cache.json (without touching Windows Credential Manager)
    if (-not $KeepAntigravity -and (Test-Path (Join-Path $switcherDataDir 'accounts.json'))) {
        Write-Host "[3/5] 正在清理账号列表中已登记的 Antigravity 项（不动系统凭据）..." -ForegroundColor Cyan
        $accPath = Join-Path $switcherDataDir 'accounts.json'
        $usagePath = Join-Path $switcherDataDir 'usage-cache.json'
        $accRaw = Get-Content $accPath -Raw -Encoding UTF8 | ConvertFrom-Json
        $agRows = @($accRaw.accounts | Where-Object { $_.provider -eq 'antigravity' })

        if ($agRows.Count -gt 0 -or $accRaw.PSObject.Properties.Name -contains 'activeAntigravityAccountID') {
            $bakDir = Join-Path $switcherDataDir ("backup-before-clean-" + (Get-Date -Format 'yyyyMMdd-HHmmss'))
            New-Item -ItemType Directory -Force -Path $bakDir | Out-Null
            Copy-Item $accPath (Join-Path $bakDir 'accounts.json') -Force
            if (Test-Path $usagePath) { Copy-Item $usagePath (Join-Path $bakDir 'usage-cache.json') -Force }

            $agIds = @($agRows | ForEach-Object { $_.id })
            foreach ($id in $agIds) {
                $pDir = Join-Path (Join-Path $switcherDataDir 'accounts') $id
                if (Test-Path $pDir) { Remove-Item $pDir -Recurse -Force }
            }

            $codexOnly = @($accRaw.accounts | Where-Object { $_.provider -ne 'antigravity' })
            $newAcc = [ordered]@{
                accounts = $codexOnly
            }
            if ($accRaw.PSObject.Properties.Name -contains 'activeAccountID' -and $accRaw.activeAccountID) {
                $newAcc.activeAccountID = $accRaw.activeAccountID
            }
            $utf8NoBom = New-Object System.Text.UTF8Encoding($false)
            [System.IO.File]::WriteAllText($accPath, ($newAcc | ConvertTo-Json -Depth 10), $utf8NoBom)

            if (Test-Path $usagePath) {
                try {
                    $uObj = Get-Content $usagePath -Raw -Encoding UTF8 | ConvertFrom-Json
                    if ($uObj.entries) {
                        $filtered = @($uObj.entries | Where-Object { $agIds -notcontains $_.profileID })
                        [System.IO.File]::WriteAllText($usagePath, ([ordered]@{ entries = $filtered } | ConvertTo-Json -Depth 10 -Compress), $utf8NoBom)
                    }
                } catch {}
            }
            Write-Host "      已移除 $($agRows.Count) 条 Antigravity 记录（原文件备份于 $bakDir）" -ForegroundColor DarkGreen
        } else {
            Write-Host "      账号列表已是纯 Codex，无需清理。" -ForegroundColor DarkGray
        }
    } else {
        Write-Host "[3/5] 跳过 Antigravity 清理。" -ForegroundColor DarkGray
    }

    # 6. Deploy files to %LOCALAPPDATA%\Programs\Codex Switcher UI
    Write-Host "[4/5] 正在安装到 $installDir ..." -ForegroundColor Cyan
    New-Item -ItemType Directory -Force -Path $installDir | Out-Null
    Copy-Item "$distDir\*" $installDir -Recurse -Force
    if (Test-Path (Join-Path $root 'uninstall.ps1')) {
        Copy-Item (Join-Path $root 'uninstall.ps1') (Join-Path $installDir 'uninstall.ps1') -Force
    }

    # Ensure isolated empty folder exists
    New-Item -ItemType Directory -Force -Path (Join-Path $switcherDataDir '.no-antigravity') | Out-Null

    # Configure Startup & Start Menu shortcut
    if (-not $NoAutoStart) {
        Set-ItemProperty -Path 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run' -Name 'CodexAccountSwitcher' -Value ('"' + $installedExe + '" --background')
    }

    $startMenuLnk = Join-Path $env:APPDATA 'Microsoft\Windows\Start Menu\Programs\Codex Switcher.lnk'
    $wsh = New-Object -ComObject WScript.Shell
    $sc = $wsh.CreateShortcut($startMenuLnk)
    $sc.TargetPath = $installedExe
    $sc.WorkingDirectory = $installDir
    $sc.Description = 'Codex Account Switcher (Warm Paper Instrument UI)'
    $sc.Save()

    # 7. Launch immediately
    Write-Host "[5/5] 正在启动 Codex Switcher UI..." -ForegroundColor Cyan
    Start-Process -FilePath $installedExe
    Start-Sleep -Seconds 2

    # Promote tray icon on Windows 11 if already registered
    Get-ChildItem 'HKCU:\Control Panel\NotifyIconSettings' -ErrorAction SilentlyContinue | ForEach-Object {
        $p = Get-ItemProperty $_.PSPath -ErrorAction SilentlyContinue
        if ($p -and ($p.ExecutablePath -match 'CodexSwitcherUI' -or $p.InitialTooltip -eq 'Codex Switcher')) {
            Set-ItemProperty -Path $_.PSPath -Name 'IsPromoted' -Type DWord -Value 1 -ErrorAction SilentlyContinue
        }
    }

    Write-Host ""
    Write-Host "安装完成！" -ForegroundColor Green
    Write-Host "  安装目录：$installDir"
    Write-Host "  开始菜单：Codex Switcher"
    Write-Host "  开机自启：$(if ($NoAutoStart) { '未启用' } else { '已启用（静默驻留托盘）' })"
    Write-Host "  卸载脚本：$installDir\uninstall.ps1"
    Write-Host "  提示：如 Win11 首次将数字图标折进右下角 ^ 箭头，直接拖出来即可永久外显。" -ForegroundColor Yellow
} finally {
    if ($remoteTempDir -and (Test-Path $remoteTempDir)) {
        Remove-Item $remoteTempDir -Recurse -Force -ErrorAction SilentlyContinue
    }
}
