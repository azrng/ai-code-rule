- ORM：Entity Framework Core
- 测试框架：xUnit；隔离依赖优先手写 Fake，确需动态替身再引 Moq

### 数据库与缓存
- 数据库：**SQLite 默认**（本地零依赖、结构易改）；PostgreSQL 可选（生产或并发场景升级）
- 数据库切换通过 EF Core Provider 与连接串配置完成，业务层不动
- 缓存：**默认不引入**；确有热点或会话缓存需求时再用 Redis（可选）

### 核心库
- `Azrng.Core`：基础类库（实体基类、扩展方法、工具类、结果包装、异常体系）
- `Azrng.Core.Json`：JSON 序列化（基于 System.Text.Json）
- `Azrng.AspNetCore.Core`：API 基础设施（统一响应、模型校验、异常中间件）
- `Azrng.SqlMigration`：SQL 脚本迁移执行
<!-- include: shared/common/azrng-package-docs.md -->
- `Common.Cache.Redis`（可选）：Redis 缓存封装（基于 StackExchange.Redis），仅在引入缓存时使用

### AI 集成
- `Microsoft.Extensions.AI` + Microsoft Agent Framework，规则全部以 `ai-AGENTS.md` 为准

<!-- include: shared/backend/di-rules.md -->
- `IChatClient` 按 `ai-AGENTS.md` 注册，业务层注入抽象

---

<!-- include: shared/backend/advisory.md -->
- 发现模型调用绕过 `IChatClient`、Agent 越界直接操作 Repository、或 Prompt 散落业务代码时，应提醒并指向 `ai-AGENTS.md`
