### 数据访问规则
- EF Core 通过构造函数注入 DbContext，查询用 LINQ，避免原生 SQL。事务使用 `IDbContextTransaction`。
<!-- include: shared/backend/read-transaction-rules.md -->
- 软删除用基类 `Deleted`，包不自动过滤。查询默认显式过滤 `!x.Deleted` 或在实体配置类统一配置查询过滤器。
- 新增实体同步实体类、DbContext 的 `DbSet<{实体名}>` 和 `{实体名}Etc.cs` 配置类。迁移 SQL 表名须与 `ToTable` 一致。
