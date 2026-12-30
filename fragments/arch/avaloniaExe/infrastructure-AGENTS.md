---
rule_id: infrastructure-agents
version: 1.60.0
last_updated: 2026-09-07
dependencies: [agents-root]
---

# 基础设施规则

<!-- include: shared/infrastructure/scope.md -->

---

## 技术栈

### 数据与配置
- 数据访问：Dapper + SQLite
- 数据库：SQLite（本地默认）/ PostgreSQL（按项目需要扩展）
- 依赖注入：`Microsoft.Extensions.DependencyInjection`

### 发布方式
- 桌面应用打包：单文件发布

<!-- include: shared/infrastructure/desktop-program.md -->

## 基础设施规则

### Repository 层规则
- 仓储类必须实现接口，接口定义在 `Repositories/Interfaces/` 目录。
- 仓储实现负责具体数据访问，不把 SQL、连接串或事务细节泄漏到 ViewModel / Service。
<!-- include: shared/infrastructure/desktop-data-release.md -->
