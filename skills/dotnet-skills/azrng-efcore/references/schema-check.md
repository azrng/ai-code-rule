# 迁移脚本与 EF 模型核对

## 迁移脚本与 EF 模型核对

手写 SQL 迁移脚本前，建议在临时 Console 或设计期工具中让 EF 输出当前模型的权威 DDL，再据此核对表名、蛇形列名、主键、默认值和 PostgreSQL 时间列类型：

```csharp
var ddl = dbContext.Database.GenerateCreateScript();
await File.WriteAllTextAsync("ef-model.sql", ddl);
```

**临时工程必须复刻应用的注册管道，否则 DDL 会失真**（1.7.x 实测，两大失真源）：

- **时间列**：包配置基类（如 `EntityTypeConfigurationIdentityOperatorStatus`）里的 `IsUnTimeZoneDateTime(isPgsql: EfCoreGlobalConfig.DbType == PostgresSql)` 是**条件 no-op**——`DbType` 是全局静态，只在 provider 包 `AddEntityFramework<T>` 注册时写入。临时工程若手工 `new DbContextOptionsBuilder().UseNpgsql(...)`，`DbType` 默认 0（MySql）→ 基类不配时间类型 → 审计字段全部输出 `timestamptz`，与运行期实际模型不一致。
- **命名**：`IsSnakeCaseNaming` 默认 `true` 的蛇形命名是 `AddEntityFramework` 在 options 管道里挂的 `UseSnakeCaseNamingConvention`，手工建 options 时不会生效 → DDL 输出引号 PascalCase（`"Id"`），与运行期查询生成的 `id` 不一致。

两种复刻方式任选：

```csharp
// 方式 A（推荐）：复用注册扩展，从容器解析——与运行期完全同源
var services = new ServiceCollection();
services.AddEntityFramework<AppDbContext>(config =>
{
    config.ConnectionString = "Host=...;Database=...";   // 仅为注册，不真连库
    config.Schema = "public";
});
var dbContext = services.BuildServiceProvider().GetRequiredService<AppDbContext>();
var ddl = dbContext.Database.GenerateCreateScript();

// 方式 B：手工 options 时必须显式补齐两个包内置行为
EfCoreGlobalConfig.SetConfig(DatabaseType.PostgresSql, useOldUpdateColumn: false, schema: "public");
optionsBuilder.UseNpgsql(connectionString)
    .UseSnakeCaseNamingConvention();   // EFCore.NamingConventions，默认配置下开启
```

> 方式 B 中 `SetConfig` 与 `UseSnakeCaseNamingConvention` 均为公开 API，但默认值（命名开启、旧字段名关闭）需与真实注入配置逐项对齐；配置不一致时优先方式 A。

该脚本用于比对，不替代 `Azrng.SqlMigration` 的版本脚本。修改实体配置后重新生成并检查 `timestamp without time zone`、`snake_case` 等关键差异。

> **命名与 DDL 一致性自检**：默认 `IsSnakeCaseNaming = true` 时，运行期查询按蛇形列名（`u.id`）生成 SQL，手写迁移 DDL 必须同样蛇形（`id bigint`），两边禁止混用（蛇形模型 + PascalCase DDL → 运行期 42703 undefined column）。核对清单：① 用上述同源方式生成模型 DDL；② 逐列比对迁移脚本与模型 DDL 的列名/类型；③ 迁移脚本不改模型推断出的类型与命名，只补默认值、注释、索引等 DDL 细节。
