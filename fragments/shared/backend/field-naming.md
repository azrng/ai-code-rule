### 字段命名约定
- C# 属性 PascalCase，JSON 由 `System.Text.Json` 转 camelCase，数据库字段由 EF Core 命名约定转 snake_case。
- 构造注入私有字段用 `_` 加接口去前导 I 后首字母小写的全名，禁止泛称、截尾或复数简写。领域服务如 `_trialDomainService`，应用服务如 `_userAppService`，自定义仓储 `_{实体单数}Repository`，`IBaseRepository<T>` 用 `_{实体单数}BaseRepository`。
- 基础件保留 `_logger`、`_unitOfWork`、`_currentUser` 等语义名。新增先对齐文件既有风格，同一构造内不混用。单测手写 Fake 的私有字段例外。
