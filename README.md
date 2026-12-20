<p align="center">
  <img src="app_icon_preview.png" width="128" height="128" alt="SnapGrid Icon" />
</p>

<h1 align="center">SnapGrid 灵动分屏</h1>

<p align="center">
  轻量级原生 Windows 分屏工具 —— <strong>随手画框自由网格 + 极简点击操作 + 零外部依赖</strong>
</p>

<p align="center">
  <img src="https://img.shields.io/badge/Platform-Windows%2010%20%2F%2011-0078D4?style=flat-square&logo=windows" alt="Windows 10/11" />
  <img src="https://img.shields.io/badge/Runtime-.NET%20Framework%204.x-512BD4?style=flat-square" alt=".NET Framework 4.x" />
  <img src="https://img.shields.io/badge/Dependencies-Zero-10B981?style=flat-square" alt="Zero Dependencies" />
  <img src="https://img.shields.io/badge/Size-~200%20KB-38BDF8?style=flat-square" alt="Executable Size" />
  <img src="https://img.shields.io/badge/License-MIT-blue?style=flat-square" alt="MIT License" />
</p>

<p align="center">
  <img src="preview-overlay.svg" alt="SnapGrid 随手画框分屏界面预览" width="880" />
</p>

---

## 🧭 一眼看懂工作流

```mermaid
flowchart LR
    A["Alt + Space (或 Alt + Q)"] --> D["半透明暗色玻璃网格 + 顶部点击栏"]
    B["Alt + 鼠标中键/右键拖拽"] --> D
    C["左键单击右下角托盘图标"] --> D
    D --> E["随手画矩形 / 点预设 / 调分界线 / 还原快照"]
    E --> F["DWM 隐形边框补偿 · 无缝贴边 · 20 步可撤回"]
```

---

## ✨ 核心功能一览

传统分屏工具要么快捷键太多记不住，要么必须提前画好固定分区。**SnapGrid** 把最顺手的能力合在了一个不到 210 KB 的原生托盘小工具里：

- **「随手画框」自由网格分屏**：按一下 **`Alt + Space`**（或直接 **按住 `Alt` + 鼠标中键/右键拖一下**），屏幕浮出半透明暗色玻璃网格（默认 **`6×4`**，可切 **`8×4` / `12×6`**）。鼠标随便画一个矩形，松手瞬间窗口严丝合缝贴合！想怎么分就怎么分（50:50、70:30、居中阅读、右下角挂小窗），不用记任何布局名字。
- **极简热键 + 全点击操作**：只保留 **2 个可选全局热键**，其余所有功能（预设排版、互换位置、分界线联动调宽/窄、置顶窗口、撤回、布局快照、设置）全部做成顶部悬浮条和托盘菜单上的**直观点击按钮**。
- **连续排布模式**：点击顶栏「连续排布：开」（或拖拽时按住 **`Shift`**），画完一个窗口自动切换下一个窗口，几秒钟排满整屏。
- **Windows 原生级打磨**：
  - 自动补偿 Windows 10/11 隐形阴影边框（`DWMWA_EXTENDED_FRAME_BOUNDS`），真正贴边不留细缝
  - 过滤 UWP 幽灵窗口 / 隐藏工具窗（`DWMWA_CLOAKED`）
  - Per-Monitor V2 高分屏 & 多显示器适配
  - 全屏视频 / 游戏 / PPT 放映自动静默防打扰
  - 单实例运行、零外部依赖、支持开机自启

<p align="center">
  <img src="preview-layouts.svg" alt="SnapGrid 内置 5 种布局与分界线联动、快照功能预览" width="880" />
</p>

---

## 🚀 快速开始（普通用户）

1. 前往本仓库右侧 **[Releases](https://github.com/pwwenle666-create/SnapGrid/releases)** 页面，下载最新的 **`SnapGrid.exe`**。
2. 放在任意固定文件夹（如 `D:\Tools\SnapGrid\`），双击运行即可在系统右下角托盘看到 SnapGrid 图标。
3. *(可选)* 右键托盘图标 → 勾选 **「开机自动启动」**，或手动创建桌面快捷方式。

> **关于 Windows SmartScreen 提示**：由于本项目是个人开源免费软件，发布的 `.exe` 未购买商业代码签名证书。首次运行时 Windows Defender SmartScreen 可能会弹出「Windows 已保护你的电脑」提示——点击 **「更多信息」→「仍要运行」** 即可。如果不放心，完全可以通过下方命令从源码一键本地编译。

---

## 📖 使用说明

### 1. 仅有的 2 个热键 + 鼠标直拖

| 操作方式 | 功能 | 说明 |
| :--- | :--- | :--- |
| **`Alt + Space`** | 呼出灵动分屏画框网格 | 默认开启；如与其他软件冲突，可在设置里改为 **`Alt + Q`** |
| **`Alt` + 鼠标中键/右键拖拽** | 原地直接随手画框 | 按下即锚定网格起点，松手立刻贴边（原地轻点不拖动则停留在面板方便点按钮） |
| **左键单击托盘图标** | 打开灵动分屏画框网格 | 纯鼠标用户无需记忆任何热键 |
| **`Alt + A`** *(可选)* | 一键自动拼图并循环布局 | 连按依次切换：`左右 50:50` → `主副 67:33` → `左大右双` → `四宫格` → `三等分` |
| **`Esc` / 右键空白处** | 关闭画框面板 | 随时取消操作 |

### 2. 顶部悬浮按钮栏（全点击）

- **快速预设**：`左右 50:50` / `主副 67:33` / `左大右双` / `四宫格` / `三等分`
- **窗口互换**：旋转/对调当前屏幕上的 2～4 个非最大化窗口位置
- **分界线联动（`◀ 调窄` / `调宽 ▶`）**：自动识别左右贴边相邻窗口，同步左移或右移分界线 5%
- **置顶窗口**：将当前选中窗口设为始终置顶 / 取消置顶
- **撤回**：还原上一次分屏前的窗口大小、位置和最大化状态（最多 20 步）
- **快照 ▾**：将当前多窗口布局保存为命名快照，之后随时一键还原
- **目标窗口条**：显示最近使用的 6 个窗口，点击可切换画框/置顶目标
- **连续排布**：开启后每次松手不关闭面板，自动选中下一个窗口

### 3. 配置文件位置

所有设置与布局快照均保存在本地 JSON 文件中：

```text
%AppData%\SnapGrid\config.json
```

---

## 🛠️ 从源码编译与测试（开发者）

本项目**无需安装 Visual Studio 或 NuGet 包**，直接调用 Windows 系统自带的 `.NET Framework 4.x csc.exe` 编译即可。

### 环境要求
- Windows 10 / 11（内置 `C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe`）
- PowerShell 5.1+

### 编译命令

```powershell
git clone https://github.com/pwwenle666-create/SnapGrid.git
cd SnapGrid
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1
```

编译完成后会在当前目录生成独立可执行的 `SnapGrid.exe`（已自动嵌入 `app.ico`）。

### 运行自动化自测

```powershell
$p = Start-Process -FilePath .\SnapGrid.exe -ArgumentList '--self-test' -NoNewWindow -Wait -PassThru -RedirectStandardOutput selftest_out.txt
Get-Content selftest_out.txt
Write-Output "ExitCode=$($p.ExitCode)"
```

自测覆盖：配置 JSON 读写、默认热键与网格配置、正反向拖拽网格计算、5 种预设布局无重叠校验、窗口枚举与系统类过滤。

### 重新生成图标（可选）

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\make_icon.ps1 -InputImage "path\to\your\icon.png"
```

该脚本会自动居中裁切、添加圆角矩形透明通道与玻璃高光描边，输出包含 `256/128/64/48/32/16` 六档分辨率的 `app.ico` 与预览图 `app_icon_preview.png`。

---

## 🗂️ 项目结构

| 文件 | 职责 |
| :--- | :--- |
| `Program.cs` | 程序入口、Per-Monitor V2 DPI 初始化、单实例互斥锁与 `--self-test` 自测套件 |
| `TrayAppContext.cs` | 系统托盘图标/菜单、全局热键注册、`WH_MOUSE_LL` 低级鼠标钩子、前台窗口追踪 |
| `OverlayForm.cs` | 全屏半透明暗色玻璃画框覆盖层、顶部点击操作栏、连续排布与即时拖拽交互 |
| `SettingsForm.cs` | 设置窗口（网格密度、窗口留白、热键、鼠标拖拽开关、开机自启、快照管理） |
| `WindowManager.cs` | 网格与预设几何计算、自动拼图循环、窗口互换、分界线联动、撤回栈与快照读写 |
| `Win32.cs` | Win32 / DWM P/Invoke 封装、隐形边框补偿、幽灵窗口过滤、全屏检测与提权辅助 |
| `Config.cs` | `%AppData%\SnapGrid\config.json` 持久化与开机自启注册表管理 |
| `build.ps1` | 零依赖 `csc.exe` 一键编译脚本 |
| `make_icon.ps1` | 多尺寸透明圆角 `.ico` 生成脚本 |

---

## ❓ 常见问题（FAQ）

1. **为什么有些窗口（如任务管理器、管理员终端）无法拖动分屏？**
   受 Windows UIPI（用户界面特权隔离）安全机制限制，普通权限进程不能移动高权限窗口。右键托盘图标 → 点击 **「以管理员身份重启（支持高权限窗口）」** 即可解决。
2. **`Alt + Space` 和其他软件（或 Windows 系统菜单）冲突怎么办？**
   打开托盘菜单 → **「设置...」** → 将「呼出画框热键」切换为 **`Alt + Q`**，或直接取消勾选热键，仅使用 **`Alt` + 鼠标中键/右键拖拽** 和托盘左键点击。
3. **如何彻底卸载？**
   先在设置或托盘菜单关闭「开机自动启动」并退出程序，然后删除 `SnapGrid.exe` 和 `%AppData%\SnapGrid\` 目录即可，无任何多余残留。

---

## 🤝 参与贡献

欢迎提交 Issue 与 Pull Request！开发约定与提交流程请查看 [CONTRIBUTING.md](CONTRIBUTING.md)。
版本变更记录见 [CHANGELOG.md](CHANGELOG.md)。

## 📄 开源协议

本项目基于 [MIT License](LICENSE) 开源。
