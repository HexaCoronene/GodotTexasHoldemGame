# Git + GitHub 团队协作开发工作流

> 来源：笑虎 - 《图文详解如何利用Git+Github进行团队协作开发》(知乎 zhuanlan.zhihu.com/p/23478654)

---

## 一、四种主要 Git 工作流

### 1. 集中式工作流（Centralized Workflow）

- **适用**：5人以下小团队，或刚从 SVN 转型
- **方式**：所有人直接在 `master` 分支上开发，克隆→修改→推送
- **缺点**：超过10人时代码冲突严重；master 不稳定；无法发挥 Git 分布式优势
- **结论**：❌ 不推荐

### 2. 功能分支工作流（Feature Branch Workflow）

- **核心**：每个功能从 `master` 拉独立分支开发，隔离工作空间
- **优点**：可用 Pull Request 做 Code Review；master 提交频率降低
- **缺点**：只有一个 master 作为集成，不够稳定
- **结论**：适合小型项目，但不适合大型开发

### 3. Gitflow 工作流 ⭐ 推荐

适用于有明确发布周期的大型项目。**五种核心分支**：

| 分支 | 作用 | 从哪分出 | 合并到哪 |
|------|------|----------|----------|
| **master** | 主干，生产环境代码，每次提交都可发布 | — | — |
| **develop** | 开发分支，集成测试，包含最新开发代码 | — | — |
| **feature** | 功能分支，开发新功能 | develop | develop（完成后删除） |
| **release** | 预发布分支，测试/bug修复/文档 | develop | master + develop（完成后删除） |
| **hotfix** | 紧急修复分支，修复生产 Bug | master | master + develop（完成后删除） |

**合并规则**：
- Feature → Develop：使用 `git merge --no-ff`（保留分支历史）
- 其他合并：**不使用** `--no-ff`

### 4. Forking 工作流

- **核心**：每个开发者从公共仓库 Fork 出自己的远程仓库，通过 Pull Request 贡献
- **适用**：开源项目、外包、众包，管理不信任的贡献者

---

## 二、关键 Git 操作

| 命令 | 作用 |
|------|------|
| `git stash` | 暂存未完成的修改 |
| `git cherry-pick <hash>` | 挑选某次 commit 合并到当前分支 |
| `git rebase` | 整理本地尚未 push 的 commit 历史 |
| `git merge --no-ff` | 仅 Feature→Develop 时使用，保留分支痕迹 |
| `git rebase -i` (squash) | 将多个 commit 合并为一个 |

---

## 三、三种策略对比

| 维度 | Gitflow | GitHub Flow | Trunk（主干开发） |
|------|---------|-------------|-------------------|
| 复杂度 | 高 | 中 | 低 |
| 分支数量 | 多（5种） | 少 | 极少 |
| 发布控制 | 严格 | 持续交付 | 持续可发布 |
| 适用团队 | 大型、定期发布 | 中小型、快速迭代 | 小型成熟团队 |
| 合并冲突风险 | 低 | 中 | 高 |

---

## 四、我们的项目采用策略

两个大学生合作 + 一个第三方引擎 + 明确的前后端分工：

**采用：简化版 Gitflow**
- `main` — 稳定，可发布
- `develop` — 集成分支
- `feature/<name>` — 个人功能分支
- 暂不设 `release` 和 `hotfix`（等有必要再加）
- Feature→Develop 使用 `--no-ff`

**参考 GitHub Flow 的最佳实践**：
- 小步提交，频繁 Push
- Pull Request + Code Review
- 保持分支生命周期短
