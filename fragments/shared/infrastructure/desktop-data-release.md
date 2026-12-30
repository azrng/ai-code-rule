- 仓储方法必须优先采用异步形式，并支持取消令牌。
- 涉及事务时，使用 `IDbTransaction` 或等价机制统一管理。
- 仓储类实现 `ITransientDependency` / `IScopedDependency` / `ISingletonDependency` 接口表达生命周期，在 `Program.cs` 中按对应生命周期显式注册。

### 数据访问规则
- 使用 Dapper 进行数据访问。
<!-- include: shared/infrastructure/data-access-desktop-core.md -->

<!-- include: shared/desktop/db-migration.md -->

### 配置与环境规则
- 运行路径、数据库文件路径、连接串、环境依赖必须通过配置管理，禁止散落在代码常量中。
- 本地默认配置应尽量可直接运行，同时避免把密钥、真实凭据写入仓库。
- 新增配置项、命令或环境依赖时，必须同步更新相关文档。

### 本地数据安全规则
- 只读取和修改当前任务明确相关的本地文件、配置、数据库和导出目录；不得扫描或处理无关用户目录。
- 日志、错误信息、开发记录和提交说明不得写入密钥、真实凭据、连接串、个人隐私数据或完整敏感路径。
- 涉及本地数据库、用户配置、缓存、导出文件或发布产物清理时，必须先确认影响范围、备份方式和恢复方案。
- 迁移或初始化逻辑应保留可重复执行和可追踪记录，避免依赖人工准备的本地状态。

---

## 发布规则

<!-- include: shared/desktop/release.md -->

<!-- include: shared/desktop/release-delivery.md -->

---

## 测试与验证规则

<!-- include: shared/desktop/repository-regression.md -->

<!-- include: shared/no-test-fallback.md -->

<!-- include: shared/infrastructure/pre-commit-regression.md -->

---
