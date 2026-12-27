---
name: azrng-efcore
description: "使用 Azrng Common.EFCore 系列包进行数据访问。覆盖 provider 注册、实体配置、仓储与工作单元、条件分页、自定义 SQL、迁移、PostgreSQL 时间列和 Blazor 上下文生命周期。"
---

# Azrng EFCore (Common.EFCore) 数据访问指南

指导如何用 `Common.EFCore` 系列包在 .NET 项目中操作数据库（仓储 / 工作单元 / 迁移）。

## 包与适用范围

`Common.EFCore`（基础包）+ 按数据库选一个 provider 包。所有 provider 共享同一套 `IBaseRepository<T>` / `IUnitOfWork` 抽象，provider 包只负责注入与底层驱动。

| 数据库 | Provider 包 | 命名空间 | 驱动 |
|---|---|---|---|
| PostgreSQL | `Common.EFCore.PostgresSql` | `Azrng.EFCore.PostgresSql` | Npgsql |
| MySQL | `Common.EFCore.MySQL` | `Azrng.EFCore.MySQL` | Pomelo |
| SQLite | `Common.EFCore.SQLite` | `Azrng.EFCore.SQLite` | Microsoft.Data.Sqlite |
| SQLServer | `Common.EFCore.SQLServer` | `Azrng.EFCore.SQLServer` | Microsoft.Data.SqlClient |
| 内存库(测试) | `Common.EFCore.InMemory` | `Azrng.EFCore.InMemory` | EFCore.InMemory（不支持事务，见 repository-and-unitofwork.md） |

> 包名注意：实际 NuGet 包 id 是 `Common.EFCore.PostgresSql`（非 PostgreSQL），按上表原样引用。

## 按任务选读

- 先核实项目实际引用的 provider 和数据库。按需查看[注册差异与多上下文](references/providers.md)、[实体继承和配置类](references/entities-and-context.md)。
- 修改提交时机前查[仓储和工作单元](references/repository-and-unitofwork.md)，区分保存变更与提交事务。仅需诊断查询性能时使用 optimizing-ef-core-queries。
- [注册、实体、CRUD 与工作单元示例](references/setup.md)
- [分页与条件查询扩展](references/paging.md)
- [自定义仓储、Dapper 和动态 SQL](references/custom-repository.md)
- [SQL 脚本迁移与迁移锁](references/migration.md)
- [迁移脚本与 EF 模型核对](references/schema-check.md)

## 决策指引（AI 必读）

- **选 provider**：按目标数据库选包，注入方式几乎一致（仅连接串与可选 builder 委托不同）。对照表见 references/providers.md。
- **DbContext 怎么扫描配置类**：继承普通 `DbContext`，在 `OnModelCreating` 里 `modelBuilder.ApplyConfigurationsFromAssembly(Assembly.GetExecutingAssembly())` 扫描本程序集（EntityFramework 层）的 `{Entity}Etc.cs` 配置类；再 `modelBuilder.HasDefaultSchema(...)` 设默认 schema。
- **新增实体三件套**：实体类 + DbContext 的 `DbSet<{实体名}>` + `{实体名}Etc.cs` 配置类，三处同步缺一不可——只登记 DbSet 不建 Etc 时 EF 模型缺失，运行期才暴露；表名以 Etc 的 `ToTable` 为准，迁移 SQL 表名保持一致。
- **软删除**：用 `IdentityOperatorStatusEntity`（带 `Deleted`/`Disabled`），查询手动加 `!x.Deleted` 过滤，或在实体配置中统一 `HasQueryFilter`（包不自动全局过滤）。注意 `DeleteAsync` 是**物理删除**——软删除走 `SetDeleted + UpdateAsync` 或 `UpdateAsync(predicate, setters)` 条件批量更新；有外键子表的实体物理删除会 500（含 Blazor 电路长寿命 DbContext 的 fixup 陷阱，见 references/repository-and-unitofwork.md §2）。
- **PostgreSQL 时间列（新项目强制前置）**：首次写库前必须先完成时间列三层一致——模型 `IsUnTimeZoneDateTime()`、赋值 `DateTime.Now.ToUnspecifiedDateTime()`、DDL `timestamp without time zone`——再写任何读写代码；这是本系列包最常见的崩溃根因，细则见 references/postgres-time-pitfall.md。

## 关键陷阱（高频）

**PostgreSQL `Cannot write DateTime with Kind=Unspecified to timestamp with time zone`** —— 导致所有 UPDATE（含读回再写）崩溃。根因：Npgsql 默认把 `DateTime` 当 `timestamptz`，而实体时间值是 Unspecified。**三层必须一致**：
1. 模型层：`builder.Property(x => x.CreateTime).IsUnTimeZoneDateTime();`
2. 赋值层：`DateTime.Now.ToUnspecifiedDateTime()`
3. DDL 层：迁移脚本列用 `timestamp without time zone`
4. EF 查询表达式树内禁用 `ToUnspecifiedDateTime()`：Npgsql 不可翻译（could not be translated），先在查询外取局部变量再引用；SQLite 单测验证不到，仅真 PG 复现

诊断与完整修复步骤见 references/postgres-time-pitfall.md。

## 包 API 核实流程

当 NuGet 文档、技能示例和编译结果不一致时，按以下顺序核实，结论必须绑定具体包版本：

1. 先查包文档站 <https://azrng.github.io/nuget-packages/>：`llms.txt` 索引定位包 → 分包页 `packages/<程序集名>.md` 读用法、全部重载签名、默认行为速查表与版本更新记录（新增包取最新稳定版即可照抄）。
2. 站点不可达、页面未覆盖，或项目锁定版本与分包页不同时，查看实际引用版本的包 XML 文档、README 和传递依赖，确认类型、命名空间和公开签名。
3. 再建立最小可编译示例，优先用编译器确认泛型、委托和返回类型，不要只凭 IntelliSense 或旧代码猜测。
4. 对运行时行为（路径、环境条件、静默跳过、结果过滤）补一个最小集成验证，并记录日志和实际响应。
5. 只有源码和公开文档仍无法解释行为时，才使用反射或 IL 分析；不要把某一次反编译结果当成跨版本稳定契约。
