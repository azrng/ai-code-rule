### 依赖注入规范
<!-- include: shared/infrastructure/di-azrng-desktop.md -->
- 应用入口为 `Program.cs`。

<!-- include: shared/infrastructure/advisory.md -->

## 推荐目录结构

优先复用现有结构，不强制迁移。以 `src/AppName/` 为例：

| 路径 | 职责 |
| --- | --- |
| `Program.cs` | 启动与依赖注入 |
| `Repositories/Interfaces/`、`Repositories/Implementations/` | 仓储接口与实现 |
| `Data/Context/`、`Data/Migrations/` | 数据库上下文或连接工厂、迁移脚本 |
| `Helpers/` | 基础设施工具类 |
