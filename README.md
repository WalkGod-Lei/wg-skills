# wg-skills

WG 是 WalkGod 的缩写。这里是 WalkGod 个人 AI 系统中公开使用的部分，主要收录可复用的 Skills、工具和工作流。

## 技能目录

| 技能 | 目录 | 功能简介 | 版本 |
|------|------|----------|------|
| **wg-github-tuisong** | `wg-github-tuisong/` | 将本地 Skill 文件同步推送到 GitHub | v1.2.0 |
| **wg-github-renew-locate** | `wg-github-renew-locate/` | 从 GitHub 拉取并更新本地 Skill | v1.0.0 |
| **wg-biji-note-extractor** | `wg-biji-note-extractor/` | 批量提取得到大脑、得到笔记知识库中的完整笔记 | v3.0.0 |
| **wg-insight-engine** | `wg-insight-engine/` | 增强判断、提炼框架并给出更深入的分析建议 | v1.0.0 |
| **wg-cognitive-reconstruction** | `wg-cognitive-reconstruction/` | 通过观点讨论训练理解、论证和个人表达 | v4.0.0 |
| **wg-cognitive-decomposition-coach** | `wg-cognitive-decomposition-coach/` | 先建立完整分析与训练路线两层地图，再用开放问题主动引导用户发现认知盲区 | v1.2.0 |
| **wg-douyin-effect-archive** | `wg-douyin-effect-archive/` | 通过像塑 MCP 只读归档完整工程与美颜参数到 Obsidian，独立分析传播原因并经用户讨论确认定稿 | 初版 |
| **wg-xiangsu-icon** | `wg-xiangsu-icon/` | 制作像塑特效图标，文字能帮助观众理解效果或玩法时就加上，核验上传规格后保存到桌面 | 已更新 |
| **[wg-video-creator](./wg-video-creator)** | `wg-video-creator/` | 从创意、分镜到渲染和验收，交付可播放的 MP4 视频 | 初版 |
| **[wg-codex-switcher-ui](./wg-codex-switcher-ui)** | `wg-codex-switcher-ui/` | 为 Windows 版 Codex Account Switcher 替换暖纸精工实体仪前端，自动隔离 Antigravity 并绘制清晰纯数字托盘图标 | v1.0.0 |
| **obsidian-research-daily-close** | `obsidian-research-daily-close/` | 日终整合科研记录，同步 Obsidian 中的研究状态，并维护下次组会前任务 | 初版 |
| **obsidian-lab-archive** | `obsidian-lab-archive/` | 将实验数据和配图按日归档到 Obsidian，同日追加，并单独保存待执行的硬件改版建议 | 初版 |

## 安装方法

### 得到笔记提取 Skill

可以在 Agent 对话中发送：

```text
请从 https://github.com/WalkGod-Lei/wg-skills 安装 wg-biji-note-extractor Skill。
将仓库中的 wg-biji-note-extractor/ 目录复制到本地 skills/wg-biji-note-extractor/，并确认 SKILL.md 和 scripts/extract_biji.cjs 都存在。
```

macOS / Linux（以 Codex 为例）：

```bash
mkdir -p ~/.codex/skills/wg-biji-note-extractor && \
curl -sL https://github.com/WalkGod-Lei/wg-skills/archive/refs/heads/main.tar.gz | \
tar xz --strip-components=2 -C ~/.codex/skills/wg-biji-note-extractor wg-skills-main/wg-biji-note-extractor
```

Windows PowerShell 一键安装：

```powershell
irm https://raw.githubusercontent.com/WalkGod-Lei/wg-skills/main/wg-biji-note-extractor/install.ps1 | iex
```

### 认知剖析训练 Skill

可以在 Agent 对话中发送：

```text
请从 https://github.com/WalkGod-Lei/wg-skills 安装 wg-cognitive-decomposition-coach Skill。
将仓库中的 wg-cognitive-decomposition-coach/ 目录复制到本地 skills/wg-cognitive-decomposition-coach/，并确认 SKILL.md、agents/openai.yaml 和 references/ 下的全部文件都存在。
```

macOS / Linux（以 Codex 为例）：

```bash
mkdir -p ~/.codex/skills/wg-cognitive-decomposition-coach && \
curl -sL https://github.com/WalkGod-Lei/wg-skills/archive/refs/heads/main.tar.gz | \
tar xz --strip-components=2 -C ~/.codex/skills/wg-cognitive-decomposition-coach wg-skills-main/wg-cognitive-decomposition-coach
```

### 抖音特效完整归档 Skill

可以在 Agent 对话中发送：

```text
请从 https://github.com/WalkGod-Lei/wg-skills 安装 wg-douyin-effect-archive Skill。
将仓库中的 wg-douyin-effect-archive/ 目录复制到本地 skills/wg-douyin-effect-archive/，并确认 SKILL.md、agents/openai.yaml、references/ 下的全部文件和 assets/effect-archive-template.md 都存在。
```

macOS / Linux（以 Codex 为例）：

```bash
mkdir -p ~/.codex/skills/wg-douyin-effect-archive && \
curl -sL https://github.com/WalkGod-Lei/wg-skills/archive/refs/heads/main.tar.gz | \
tar xz --strip-components=2 -C ~/.codex/skills/wg-douyin-effect-archive wg-skills-main/wg-douyin-effect-archive
```

调用示例：

```text
使用 $wg-douyin-effect-archive 记录当前像塑工程。
来源：他人制作；名称：XXX；投稿量：截图显示19.1万。
先保存完整技术信息，再分析传播原因，等我补充观点并确认后更新正式结论。
```

- 需要可用的像塑 MCP、可访问的工程及本地 Obsidian 知识库；安装 Skill 不会自动安装或连接像塑 MCP。
- 像塑仅通过 MCP 操作，禁止 Computer Use 和其他界面自动化；本任务不修改特效工程。
- 默认归档位置为走神知识库，其他使用者应明确指定自己的 vault 路径；作品分别放入“我制作的特效”和“他人制作的特效”。
- 主档案先展示基本信息，紧接着展示传播分析，再提供完整技术参数；投稿量保留观察日期和来源。
- 技术归档可以先完成，分析独立标记为待确认；用户认可后才定稿，不把投稿量或用户确认当作因果证明。

### 像塑特效图标制作 Skill

可以在 Agent 对话中发送：

```text
请从 https://github.com/WalkGod-Lei/wg-skills 安装 wg-xiangsu-icon Skill。
将仓库中的 wg-xiangsu-icon/ 目录复制到本地 skills/wg-xiangsu-icon/，并确认 SKILL.md 和 agents/openai.yaml 都存在。
```

macOS / Linux（以 Codex 为例）：

```bash
mkdir -p ~/.codex/skills/wg-xiangsu-icon && \
curl -sL https://github.com/WalkGod-Lei/wg-skills/archive/refs/heads/main.tar.gz | \
tar xz --strip-components=2 -C ~/.codex/skills/wg-xiangsu-icon wg-skills-main/wg-xiangsu-icon
```

调用示例：

```text
使用 $wg-xiangsu-icon，按这张已确认效果图制作正方形特效图标。判断短文字能否帮助观众理解特效或玩法，有帮助就加上，交付前用缩略图复核，再核验上传规格并将成品放在桌面。
```

- 需要可用的内置图像生成能力；安装本技能不会自动提供图像生成服务。
- 要求完整写在技能中，不读取或写入 Obsidian，不因制作图标而修改特效工程。
- 从第一次看到图标的观众出发。短文字能更快说明核心动作、效果或目标时，就加上。交付前再看缩略图，核对文字是否准确、易读，且帮助理解玩法。
- 默认建议512×512高质量JPG；按当前已知上传限制，宽高均不超过1280像素、文件小于2,000,000字节，新要求以用户提供的实际入口要求为准。
- 原图保留在工作区，另存可上传文件到实际桌面；交付前检查最终文件的真实尺寸、格式、体积；纯画面版核对无文字，含字版逐字核对文案及缩略图可读性。
- 本地核验不代表平台已接收，不自动上传、提交审核或发布。

### 自主视频创作 Skill

给出主题、参考视频、图片、产品或创意，`wg-video-creator` 会根据用途选择制作方式，完成剧本、分镜、镜头运动、动画、声音设计与合成。交付前检查实际渲染画面，修复发现的问题，输出可播放的 MP4，按需提供源码和工程文件。实际效果取决于当前环境可用的工具和素材。

**在 Codex 或 QoderWork 对话中安装**

~~~
请从 https://github.com/WalkGod-Lei/wg-skills 安装 wg-video-creator Skill。
将仓库中的 wg-video-creator/ 目录复制到当前工具的个人技能目录下，保留目录名，并验证 SKILL.md 和 agents/openai.yaml 均存在。
~~~

**命令行一键安装（Bash，默认安装到 Codex）**

~~~bash
dest="$HOME/.codex/skills/wg-video-creator"
mkdir -p "$dest" && \
curl -fsSL https://github.com/WalkGod-Lei/wg-skills/archive/refs/heads/main.tar.gz | \
tar xz --strip-components=2 -C "$dest" wg-skills-main/wg-video-creator && \
test -s "$dest/SKILL.md" && test -s "$dest/agents/openai.yaml"
~~~

使用 QoderWork 时，将第一行的安装路径改为 `$HOME/.qoderworkcn/skills/wg-video-creator`。

**在 Codex 中手动调用**

新对话中单独发送 `$wg-video-creator` 即可进入创作模式，也可以同时给出任务。

~~~
$wg-video-creator 制作一支 15 秒的竖屏科幻短片。镜头从雪地升向极光，最后让极光倒映在宇航员的面罩上。请交付 MP4。
~~~

### Obsidian 科研日终同步 Skill

可以在 Agent 对话中发送：

```text
请从 https://github.com/WalkGod-Lei/wg-skills 安装 obsidian-research-daily-close Skill。
将仓库中的 obsidian-research-daily-close/ 目录复制到本地 skills/obsidian-research-daily-close/，并确认 SKILL.md 和 agents/openai.yaml 都存在。
```

macOS / Linux（以 Codex 为例）：

```bash
mkdir -p ~/.codex/skills/obsidian-research-daily-close && \
curl -sL https://github.com/WalkGod-Lei/wg-skills/archive/refs/heads/main.tar.gz | \
tar xz --strip-components=2 -C ~/.codex/skills/obsidian-research-daily-close wg-skills-main/obsidian-research-daily-close
```

调用示例：

```text
使用 $obsidian-research-daily-close 整理今天的科研工作并同步 Obsidian。
以下是今天的实测记录、当前推断、已排除项和下一步：……
```

- 仅在用户明确要求日终收尾时调用；需要可访问、可编辑的本地 Obsidian 知识库。
- 默认知识库路径为 `C:\workspace\Obsidian\Lei`；其他使用者应明确指定自己的 vault 路径。
- 同步实验记录、科研推进日志、课题长期记忆、科研首页和下次组会前任务；路线图仅在阶段目标、风险或时间线变化时更新。
- 区分实测事实、当前推断和已撤销结论，以“下次组会前任务”为计划依据；未提供组会日期时，采用两周后的暂定日期并明确标记。

### Codex Switcher 暖纸精工前端（Windows）

为 Windows 本机已安装的 Codex Account Switcher 替换原生轻量化 WebView2 暖纸精工实体仪前端（纯 Codex 专属、进程级隔离 Antigravity、纯大号透明底数字托盘图标，无需 Visual Studio 或 .NET SDK）。

Windows PowerShell 一键自动编译并部署（无需 git）：

```powershell
irm https://raw.githubusercontent.com/WalkGod-Lei/wg-skills/main/wg-codex-switcher-ui/install.ps1 | iex
```

也可以在另一台电脑的 Agent 对话中直接发送：

```text
请从 https://github.com/WalkGod-Lei/wg-skills 安装 wg-codex-switcher-ui Skill。
将仓库中的 wg-codex-switcher-ui/ 目录复制到本地 skills/wg-codex-switcher-ui/，确认 SKILL.md、src/Program.cs、ui/index.html、build.ps1 和 install.ps1 都存在，并按 SKILL.md 为本机一键编译并部署 Codex Switcher 暖纸精工前端。
```

命令行拉取 Skill 目录（Bash / Git Bash）：

```bash
mkdir -p ~/.codex/skills/wg-codex-switcher-ui && \
curl -sL https://github.com/WalkGod-Lei/wg-skills/archive/refs/heads/main.tar.gz | \
tar xz --strip-components=2 -C ~/.codex/skills/wg-codex-switcher-ui wg-skills-main/wg-codex-switcher-ui
```

- 仅适用于 64 位 Windows 10 / 11，需已安装并至少运行过一次原版 Codex Account Switcher（以释放 `SwitcherHost.exe` 核心）。
- `install.ps1` 会自动备份并清理 `accounts.json` 中已登记的 Antigravity 条目，但不会触碰 Windows 凭据管理器中的任何凭据（加 `-KeepAntigravity` 可跳过清理）。
- 随时可运行 `%LOCALAPPDATA%\Programs\Codex Switcher UI\uninstall.ps1 -RestoreOriginalAutoStart` 一键卸载并还原原版开机自启。

## 仓库说明

- 每个 Skill 目录都包含一个 `SKILL.md`，并可按需要附带 `scripts/`、`references/`、`agents/` 等目录。
- 安装时只需复制目标 Skill 目录，不必复制整个仓库。
- 技术字段、文件名和命令保留英文；能力说明、使用方法和边界说明以中文为主。

