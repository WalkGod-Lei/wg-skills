---
name: wg-codex-switcher-ui
description: Replace the Windows Codex Account Switcher WPF frontend with a lightweight native WebView2 Warm Paper Instrument UI (Codex-only, Antigravity isolated, crisp bold numeric tray icon). Supports one-command source compilation using Windows built-in csc.exe (zero VS/.NET SDK required), automatic cleanup of Antigravity entries in accounts.json without touching Windows Credential Manager, startup registration, and rollback. Use when installing or updating the redesigned Codex Account Switcher UI on a Windows machine.
version: 1.0.0
---

# Codex Switcher 暖纸精工前端部署（Windows）

将 Windows 本机已安装的 [Codex Account Switcher](https://github.com/liuzhao1225/codex-account-switcher) 原版 WPF 前端替换为原生 64 位 C# + Edge WebView2 暖纸精工实体仪前端，直接桥接原版 `SwitcherHost.exe` 后端核心。

## 适用边界与前置条件

- **仅支持 Windows 10 / 11（64 位）**，需要 Microsoft Edge WebView2 Runtime（Win11 默认自带）。
- **必须先安装并运行过一次原版 Codex Account Switcher**，让其在 `%LOCALAPPDATA%\Codex Account Switcher\` 下释放 `SwitcherHost.exe` 核心与已有 Codex 账号数据。
- **零重型开发依赖**：直接调用 Windows 自带的 `.NET Framework 4.x (csc.exe)` 编译，无需安装 Visual Studio 或 .NET SDK；缺失 WebView2 DLL 时由 `build.ps1` 自动从官方 NuGet 拉取。
- **纯 Codex 隔离且不碰系统凭据**：宿主在拉起 `SwitcherHost.exe` 时自动注入进程级 `ANTIGRAVITY_HOME` 隔离目录；`install.ps1` 默认备份并清理 `accounts.json` 与 `usage-cache.json` 中已登记的 Antigravity 项，但**绝不删除或修改** Windows 凭据管理器中的任何凭据。

## 目录内容

```text
wg-codex-switcher-ui/
├── SKILL.md           # 本技能说明与 Agent 执行步骤
├── README.md          # 详细中文使用与回退说明
├── src/Program.cs     # 原生 C# + WebView2 宿主、纯数字托盘图标与 SwitcherHost 桥接
├── ui/index.html      # 暖纸精工实体仪前端（单文件零外链）
├── build.ps1          # 自动拉取 WebView2 NuGet 并用 csc.exe 编译
├── install.ps1        # 一键安装脚本（支持本地运行与远程 irm | iex 两种模式）
├── uninstall.ps1      # 一键卸载并可选还原原版自启
└── 一键安装.cmd        # 双击快捷入口
```

## 执行工作流

### 方式一：一键安装（推荐）

在 Windows PowerShell 中直接执行（无需 git）：

```powershell
irm https://raw.githubusercontent.com/WalkGod-Lei/wg-skills/main/wg-codex-switcher-ui/install.ps1 | iex
```

若本技能目录已存在于本地，直接执行：

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\install.ps1
```

可选参数：
- `-KeepAntigravity`：保留 `accounts.json` 中原有 Antigravity 记录不做清理；
- `-NoAutoStart`：不写入当前用户开机自启项；
- `-Rebuild`：即使本地已有 `dist\`，仍强制重新源码编译。

### 方式二：Agent 自动部署与验收步骤

当用户在另一台 Windows 电脑让 Agent 协助配置本前端时，按以下顺序执行并核验：

1. **检查前置环境**：确认 `%LOCALAPPDATA%\Codex Account Switcher\patched-runtime\SwitcherHost.exe`（或 `%LOCALAPPDATA%\Codex Account Switcher Runtime\*\SwitcherHost.exe`）存在；若不存在，先提示用户安装并运行一次原版 `Codex Account Switcher`。
2. **执行安装脚本**：运行 `powershell -NoProfile -ExecutionPolicy Bypass -File <skill-dir>\install.ps1`。
3. **注意交互桌面上下文**：若 Agent 终端运行在受限/隔离桌面（非 `WinSta0\Default`），不要用 `Start-Process explorer.exe` 直接拉起，改用 WMI `Invoke-CimMethod -ClassName Win32_Process -MethodName Create` 启动 `%LOCALAPPDATA%\Programs\Codex Switcher UI\CodexSwitcherUI.exe`，确保窗口与托盘图标落在用户真实桌面上。
4. **验收清单**：
   - `Get-Process -Name CodexSwitcherUI, SwitcherHost` 均在运行；
   - `%LOCALAPPDATA%\Codex Account Switcher\accounts.json` 仅保留 Codex 账号；
   - `HKCU\Software\Microsoft\Windows\CurrentVersion\Run\CodexAccountSwitcher` 指向 `CodexSwitcherUI.exe --background`；
   - `HKCU\Control Panel\NotifyIconSettings` 中对应 `CodexSwitcherUI.exe` 项的 `IsPromoted` 为 `1`（若 Win11 首次仍折叠在右下角 `^` 内，提示用户拖出即可永久外显）。

## 卸载与还原回原版

```powershell
# 仅卸载本前端（保留所有账号数据）
powershell -NoProfile -ExecutionPolicy Bypass -File .\uninstall.ps1

# 卸载并将开机自启还原为原版 Codex Account Switcher
powershell -NoProfile -ExecutionPolicy Bypass -File .\uninstall.ps1 -RestoreOriginalAutoStart
```
