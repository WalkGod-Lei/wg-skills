# Codex Switcher UI — Warm Paper Instrument（纯 Codex 暖纸精工桌面前端）

为 [Codex Account Switcher](https://github.com/liuzhao1225/codex-account-switcher)（Windows）打造的轻量原生替代前端。直接复用其原生 `SwitcherHost.exe` 后端核心，用原生 64 位 C# + Edge WebView2 替换原版 WPF 界面。

## 特性亮点

- **暖纸精工实体仪（Warm Paper & Ink Instrument）**：固定 `396×548` 机身比例，切页零跳动；同心圆角（`22 / 12 / 8 px`）、奶白微点阵主屏、分段硬件额度刻度条、外热区与内键帽分离的物理按压反馈、`tabular-nums` 等宽防抖。
- **纯 Codex 专属 · 彻底隔离 Antigravity**：启动 `SwitcherHost.exe` 时自动注入进程级 `ANTIGRAVITY_HOME` 隔离目录，界面无 Antigravity 分区与按钮，且**完全不修改**本机 Windows 凭据管理器中的 Antigravity 凭据。
- **极简清晰纯数字系统托盘**：按当前系统托盘真实像素点对点绘制纯透明底大号粗体数字，浅/深任务栏自动适配反色（剩余 `<= 20%` 自动转醒目橙色）。
- **零重型依赖，原生编译仅 ~31 KB**：无需安装 Visual Studio 或 .NET SDK，仅依赖 Windows 自带的 `.NET Framework 4.x (csc.exe)` 与系统自带的 `Microsoft Edge WebView2 Runtime`。
- **完整后端功能 1:1 接通**：一键切号（内联确认 + 自动关闭/重启 Codex Desktop）、5 小时与 7 天双窗口额度实时刷新、拖拽调整账号顺序、内联备注编辑、添加/登记/移除 Codex 账号、托盘窗口切换、低额度提醒、自动重置开关与日志目录快捷打开。

---

## 前置条件（另一台 Windows 电脑）

1. **Windows 10 / 11（64 位）**，已安装 Microsoft Edge WebView2 Runtime（Windows 11 默认自带）。
2. 已安装并**至少运行过一次**原版 [Codex Account Switcher](https://github.com/liuzhao1225/codex-account-switcher)（用于在 `%LOCALAPPDATA%\Codex Account Switcher\` 下释放 `SwitcherHost.exe` 核心与已有 Codex 账号数据）。

---

## 另一台电脑一键配置

### 方式一：使用离线便携压缩包（推荐，免编译、断网可用）

1. 将 `CodexSwitcherUI-WarmInstrument-Portable.zip` 复制到另一台电脑并解压。
2. **双击运行 `一键安装.cmd`**，或在解压目录打开 PowerShell 运行：

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\install.ps1
```

### 方式二：通过 GitHub 一行 PowerShell 直接安装（推荐，无需 git）

在另一台 Windows 电脑打开 PowerShell，直接运行：

```powershell
irm https://raw.githubusercontent.com/WalkGod-Lei/wg-skills/main/wg-codex-switcher-ui/install.ps1 | iex
```

> 脚本会自动从 `WalkGod-Lei/wg-skills` 下载 `src/Program.cs`、`ui/index.html` 与 `build.ps1`，再自动从微软官方 NuGet 拉取 WebView2 DLL 并调用系统自带 `csc.exe` 秒速编译、自动清理 Antigravity 并完成安装。

### 方式三：在另一台电脑的 Agent 对话中一键配置

直接将下面这段话发送给 Codex / Antigravity / QoderWork：

```text
请从 https://github.com/WalkGod-Lei/wg-skills 安装 wg-codex-switcher-ui Skill。
将仓库中的 wg-codex-switcher-ui/ 目录复制到本地 skills/wg-codex-switcher-ui/，确认 SKILL.md、src/Program.cs、ui/index.html、build.ps1 和 install.ps1 都存在，然后按 SKILL.md 步骤为本机编译部署 Codex Switcher 暖纸精工前端。
```

### `install.ps1` 会自动完成什么？

1. 停止旧版 `Codex-Account-Switcher-windows-x64` 进程；
2. 自动备份并清理 `accounts.json` / `usage-cache.json` 中已登记的 Antigravity 条目（不动 Windows 凭据管理器，如需跳过可加 `-KeepAntigravity`）；
3. 安装至 `%LOCALAPPDATA%\Programs\Codex Switcher UI\`；
4. 自动配置当前用户开机自启（`HKCU\Software\Microsoft\Windows\CurrentVersion\Run\CodexAccountSwitcher`）与开始菜单快捷方式 `Codex Switcher`（如需关闭自启可加 `-NoAutoStart`）；
5. 立即启动新前端并尝试在 Windows 11 上将托盘数字图标设为外显。

---

## 卸载或还原回原版

在目录内运行：

```powershell
# 仅卸载本前端（不删账号数据）
powershell -NoProfile -ExecutionPolicy Bypass -File .\uninstall.ps1

# 卸载并将开机自启还原为原版 Codex Account Switcher
powershell -NoProfile -ExecutionPolicy Bypass -File .\uninstall.ps1 -RestoreOriginalAutoStart
```

---

## 目录结构

```text
codex-switcher-ui/
├── src/Program.cs       # 原生 C# + WebView2 + 系统托盘与 SwitcherHost 桥接宿主
├── ui/index.html        # 暖纸精工实体仪前端（零外部 CDN、单文件自包含）
├── build.ps1            # 零 SDK 自动构建脚本（自动拉取 NuGet WebView2 + csc 编译）
├── install.ps1          # 一键部署、Antigravity 清理隔离与自启配置脚本
├── uninstall.ps1        # 一键卸载 / 还原原版脚本
├── 一键安装.cmd          # Windows 双击快捷入口
├── LICENSE              # MIT License
└── README.md
```

## 隐私与开源说明

- 本仓库**不包含**任何个人账号信息、`accounts.json`、OAuth Token、登录缓存或上游闭源/二进制核心文件。
- 所有账号认证与凭据读写均由你本机原有的 `SwitcherHost.exe` 在本地完成，本前端不向任何第三方服务器发送数据。
