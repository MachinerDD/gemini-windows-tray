# Gemini Windows Tray

轻量级 Windows 系统托盘伴侣，适用于官方 **Google Gemini Windows 桌面客户端**（Electron 版）。使用 Windows 自带 .NET Framework 4.8 编译，单文件仅约 27 KB，无任何第三方运行库依赖。

## 功能特性

- **单图标静默模式（默认开启）**：检测到官方 `GeminiAppLauncher.exe` 在运行时自动隐藏自身重复图标，系统托盘只保留 1 个官方高清图标。
- **最小化自动收入托盘**：最小化 Gemini 窗口时自动隐藏任务栏窗口。
- **关闭按钮（×）与 `Alt+F4` 收入托盘**：拦截关闭操作改为收入托盘，避免误退（可分别开关）。
- **全局快捷键 `Ctrl + Alt + G`**：随时一键唤起或隐藏 Gemini 窗口。
- **独立设置面板**：单图标模式下，随时再次双击 `GeminiWindowsTray.exe` 即可打开中文设置窗口，管理全部开关、开机自启或退出助手。
- **安全防丢窗口**：正常退出或注销时自动恢复所有隐藏窗口；异常终止后运行 `GeminiWindowsTray.exe --restore` 可立即找回隐藏窗口。

## 在新设备上快速部署

### 方式一：直接下载安装包（推荐）

1. 下载本仓库 [Releases](../../releases) 或 `dist/` 中的 `GeminiWindowsTray-v2.0.0-win-x64.zip` 并解压到任意目录（例如 `D:\GeminiTray`）。
2. 直接双击 `GeminiWindowsTray.exe` 即可运行；或右键使用 PowerShell 运行一键安装脚本（默认安装到 `D:\GeminiTray` 或指定目录并可选开启开机自启）：

```powershell
# 一键安装并设置开机自启（可自定义 -InstallDir）
powershell -ExecutionPolicy Bypass -File .\install.ps1 -InstallDir "D:\GeminiTray" -AutoStart
```

### 方式二：从源码一键编译

无需安装 Visual Studio 或 .NET SDK，Windows 10 / 11 自带 `.NET Framework 4.8` 编译器：

```powershell
git clone https://github.com/MachinerDD/gemini-windows-tray.git
cd gemini-windows-tray
powershell -ExecutionPolicy Bypass -File .\build.ps1
```

编译完成后会在当前目录生成 `GeminiWindowsTray.exe`，双击即可运行。

## 常用命令行参数

| 参数 | 说明 |
| :--- | :--- |
| `--settings` | 启动时直接打开设置窗口 |
| `--restore` | 恢复所有被隐藏的 Gemini 窗口并退出 |

## 卸载

运行同目录下的卸载脚本（会自动停止助手、恢复隐藏窗口、移除开机自启项）：

```powershell
powershell -ExecutionPolicy Bypass -File .\uninstall.ps1
```

## 目录说明

- `GeminiWindowsTray.cs`：完整 C# 源码（WinForms + Win32 Hook）
- `build.ps1`：使用 Windows 自带 `csc.exe` 一键编译脚本
- `install.ps1` / `uninstall.ps1`：一键部署与卸载脚本
- `dist/GeminiWindowsTray-v2.0.0-win-x64.zip`：可直接拷贝部署的便携安装包
