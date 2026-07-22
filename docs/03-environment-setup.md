# 开发环境配置

> 配置时间：2026-07-22

---

## 环境信息

| 组件 | 版本 | 路径 |
|------|------|------|
| Godot Engine (Mono/C#) | **4.7.1** stable | `D:\Tools\Godot\Godot_v4.7.1-stable_mono_win64\` |
| .NET SDK | **8.0.422** | 系统已安装 |
| Git Bash | (MSYS2) | 系统已安装 |
| 代理 | HTTP `127.0.0.1:10809` / HTTPS `127.0.0.1:10808` | 本地 |

## 快速启动

```bash
# 1. 进入项目目录
cd D:\Edward\project\GodotTexasHoldemGame

# 2. 确保在正确的分支上
git checkout feature/wyl

# 3. 打开 Godot 编辑器
D:/Tools/Godot/Godot_v4.7.1-stable_mono_win64/Godot_v4.7.1-stable_mono_win64.exe --path . --editor

# 4. 或在 Git Bash 中用快捷脚本
D:/Tools/Godot/godot.bat
```

## 代理配置（命令行用）

```bash
export https_proxy="http://127.0.0.1:10808"
export http_proxy="http://127.0.0.1:10809"
```

## Godot Mono 版说明

- 标准版 `Godot_v4.7.1-stable_win64.exe.zip` (~84MB) — 纯 GDScript
- Mono 版 `Godot_v4.7.1-stable_mono_win64.zip` (~115MB) — 支持 C# 脚本
- 我们使用 Mono 版，因为引擎是 C# 的
- Godot 启动后会自动生成 `.sln` 和 `.csproj` 文件

## 依赖

```bash
# 引擎 NuGet 包（后续引入）
dotnet add package TexasHoldemGameEngine
```
