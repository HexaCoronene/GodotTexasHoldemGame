# 项目架构设计

> 讨论时间：2026-07-22 | 分支：`feature/wyl`

---

## 整体架构

```
         TexasHoldemGameEngine (NuGet)
        ┌──────────┴──────────┐
        ▼                      ▼
  ┌───────────┐          ┌───────────┐
  │  Server   │  ◄══TCP══►│  Client   │
  │(另一个同学)│          │(我们 Godot)│
  └───────────┘          └───────────┘
         │                      │
         └──────────┬───────────┘
                    ▼
         ┌─────────────────┐
         │  Shared Protocol │  ← 消息契约、DTO 定义
         │  (独立小仓库)     │
         └─────────────────┘
```

## 仓库划分

| 仓库 | 职责 | 负责人 |
|------|------|--------|
| `GodotTexasHoldemGame` | Godot 客户端前端 | 我们 |
| `TexasHoldemGame-Server` | .NET 服务端 | 另一个同学 |
| `TexasHoldemGame-Shared` | 网络协议 / DTO 定义 | 双方共同维护 |

**为什么拆出 Shared？**
- 客户端和服务端需要对同一套消息格式达成共识
- 独立仓库 = 双方引用同一来源，避免接口不同步
- 可作为 Git Submodule 或 NuGet 包形式引用

## 引擎分析（TexasHoldemGameEngine）

C# .NET 类库，NuGet 包 `TexasHoldemGameEngine`，结构：

| 模块 | 内容 |
|------|------|
| `TexasHoldem.Logic` | 核心：牌、牌组、手牌评估、下注逻辑、底池 |
| `TexasHoldem.AI.*` | AI 玩家（Dummy/Smart） |
| `TexasHoldem.UI.Console` | 控制台 UI 示例（`ConsoleUiDecorator` 包装器） |
| `IPlayer` 接口 | 我们实现这个接口来接入游戏逻辑 |

## Git 分支策略

```
main               ← 稳定，可发布
  └── develop      ← 集成分支（日常）
        ├── feature/wyl   ← 我的功能分支
        └── feature/xxx   ← 队友的功能分支
```

**规则**：
- `main` — 永远可运行，只从 `develop` 合并
- `develop` — 日常集成，功能完成后 PR 合入
- `feature/*` — 单人开发，从 `develop` 迁出，完成后合回
- 禁止直接 push 到 `main` / `develop`
- Feature→Develop 使用 `git merge --no-ff`

## Godot 客户端目录结构（计划）

```
GodotTexasHoldemGame/              # Git 仓库根 = Godot 项目根
├── project.godot                  # Godot 项目配置
├── GodotTexasHoldemGame.sln       # .NET Solution
├── scenes/                        # Godot 场景文件 (.tscn)
│   ├── main.tscn
│   ├── lobby/                     #   大厅界面
│   ├── table/                     #   牌桌界面
│   └── ui/                        #   通用 UI 组件
├── scripts/                       # C# 脚本
│   ├── autoload/                  #   全局单例
│   │   ├── GameManager.cs
│   │   ├── NetworkManager.cs
│   │   └── AudioManager.cs
│   ├── lobby/                     #   大厅逻辑
│   ├── table/                     #   牌桌逻辑
│   └── ui/                        #   UI 控件逻辑
├── assets/                        # 资源文件
│   ├── cards/                     #   扑克牌图片
│   ├── fonts/
│   └── sounds/
├── addons/                        # Godot 插件
└── docs/                          # 文档（当前目录）
```
