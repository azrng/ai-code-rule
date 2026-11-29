# PostgreSQL 时间类型陷阱（核心）

本系列包最常见的崩溃根因。**所有 UPDATE（含"读回再整行写"）都会 500**。

> 默认口径：非用户显式指定，时间列一律 `timestamp without time zone`，三层一致（含手写迁移列）；`timestamptz` 仅用户显式指定时允许。

## 症状

写库时抛异常：
```
System.ArgumentException: Cannot write DateTime with Kind=Unspecified to PostgreSQL type
'timestamp with time zone', only UTC is supported.
   at Npgsql... (写入 DateTime 时)
   at Azrng.EFCore.BaseRepository`1.UpdateAsync(...)
```
表现：**新增正常，编辑/更新必崩**，凡是 `UpdateAsync(entity, submit)` 的接口全坏。

## 根因

Npgsql **默认把 `DateTime` 映射为 `timestamptz`（带时区）**。带时区列只接受 `Kind=Utc` 或 `Local` 的值，**拒绝 `Kind=Unspecified`**。而：
- `INSERT`：实体用 `DateTime.UtcNow`（Kind=Utc）→ 能写 → 新增成功。
- `UPDATE`：实体从库读回，Npgsql 把 `timestamptz` 读成 `Kind=Unspecified`，再整行写回 → 触发拒绝 → 崩溃。

包的设计意图是**无时区时间**（`timestamp without time zone` + `DateTime.Now.ToUnspecifiedDateTime()`），三层必须一致，缺一即崩。

## 三层一致性要求

| 层 | 要求 | 怎么做 |
|---|---|---|
| 模型层 | 列类型声明为无时区 | `builder.Property(x => x.X).IsUnTimeZoneDateTime();` |
| 赋值层 | 值 Kind=Unspecified | `DateTime.Now.ToUnspecifiedDateTime()`（`Azrng.Core.Extension`） |
| DDL 层 | 实际列类型无时区 | 迁移脚本/建表用 `timestamp without time zone` |

> **关键**：EF Core 按模型推断列类型，不是按实际 DDL。只改 DDL 不改模型，参数仍按 `timestamptz` 发送 → 依旧崩。模型层必须配 `IsUnTimeZoneDateTime()`。

## 扩展方法 API 速查（2026-11-29 锁定版本反射核实）

| 扩展 | 位置 | 行为 |
|---|---|---|
| `ToUnspecifiedDateTime()` | `Azrng.Core.Extension.DateTimeExtension` | `SpecifyKind(DateTimeKind.Unspecified)`，刻度不变、**不做时区换算**——不破坏 UTC 墙钟存储约定，存量赋值点可安全批量改写 |
| `IsUnTimeZoneDateTime<T>()` | `Azrng.EFCore.Extensions.PropertyBuilderExtensions` | 唯一签名 `IsUnTimeZoneDateTime<T>(this PropertyBuilder<T> propertyBuilder, bool isPgsql = true)`（泛型 `PropertyBuilder<T>`，含 `DateTime?`）；`true` → `SetColumnType("timestamp without time zone")`，`false` → no-op |

- **无参调用默认 `isPgsql = true`：无条件生效、不查 `EfCoreGlobalConfig.DbType`**——与基类内置的显式传 `IsUnTimeZoneDateTime(EfCoreGlobalConfig.DbType == PostgresSql)`（路径条件，见场景 1 警告）是两种行为，手写无参调用在任何构建路径（含设计期）都生效。
- 与场景 2 `SetColumnType` 批量循环的取舍：模型级 `IMutableProperty`（`OnModelCreating` 内批量覆盖全部 DateTime / DateTime?，不依赖配置类）vs `PropertyBuilder<T>`（单属性，写在 `EntityTypeConfiguration` 内）；单属性两者等价，批量只能 `SetColumnType`。

## 诊断步骤

1. 看异常信息是否含 `timestamp with time zone` + `Kind=Unspecified` → 命中。
2. 确认哪一层漏配：
   - 实体继承 `IdentityOperatorEntity`/`StatusEntity` 并用了对应配置基类 → 审计字段的自动配置**有路径条件**（见场景 1），先确认模型是经 `AddEntityFramework` 注册构建的。
   - 实体自声明时间字段（如 `ShowTime`）→ 检查是否 `.IsUnTimeZoneDateTime()`。
   - 实体用空 `IEntity` + 手写 `CreatedAt` → 模型层**未**配，需在 `OnModelCreating` 批量配或每属性配。
3. 查实际列类型：`SELECT column_name, data_type FROM information_schema.columns WHERE table_name='x';` 看是否 `timestamp without time zone`。

## 修复（按场景）

### 场景 1：用了包基类 + 配置类
基类已处理审计字段，只需保证业务时间字段无时区化：
```csharp
public override void Configure(EntityTypeBuilder<Scene> builder)
{
    base.Configure(builder);
    builder.Property(x => x.ShowTime).IsUnTimeZoneDateTime();   // 业务时间手动配
}
```
赋值：`ShowTime = request.ShowTime.ToUnspecifiedDateTime();`

> **⚠️ 自动配置有路径条件（Common.EFCore 1.7.x 实测）**：基类的审计字段配置是 `IsUnTimeZoneDateTime(EfCoreGlobalConfig.DbType == PostgresSql)`——`DbType` 是全局静态，**只在 provider 包 `AddEntityFramework<T>` 注册时写入**（默认 0 = MySql）。以下两条路径上基类是 no-op，审计字段仍是 `timestamptz`：
> - 临时 Console / 设计期工具手工 `UseNpgsql` 构建 DbContext 输出 DDL（`GenerateCreateScript` 全部输出 timestamptz）；
> - 未走包注册直接构建模型的任何场景。
>
> 应用内正常运行不受影响；设计期核对 DDL 时必须复刻注册管道（复用 `AddEntityFramework` 后从容器解析，或手工补 `EfCoreGlobalConfig.SetConfig(DatabaseType.PostgresSql, ...)` + `UseSnakeCaseNamingConvention`，见 SKILL.md「迁移脚本与 EF 模型核对」）。**若希望设计期与运行期无条件一致，直接采用场景 2 的 DbContext 全局批量声明**——它不依赖 `DbType`，任何构建路径都生效。

### 场景 2：实体继承空 IEntity + 手写字段（如 CreatedAt）；或需要无条件统一时间列
模型层无人配，需在 DbContext 批量声明。在自定义 DbContext 重写 `OnModelCreating`（新项目推荐直接采用本场景做全局保底，不依赖包内部 `DbType` 状态）：
```csharp
protected override void OnModelCreating(ModelBuilder modelBuilder)
{
    base.OnModelCreating(modelBuilder);
    const string t = "timestamp without time zone";
    foreach (var et in modelBuilder.Model.GetEntityTypes())
        foreach (var p in et.GetProperties().Where(p => p.ClrType == typeof(DateTime) || p.ClrType == typeof(DateTime?)))   // 可空列必须同时匹配，漏掉 DateTime? 会留在 timestamptz
            p.SetColumnType(t);   // 模型级 IMutableProperty 批量只能 SetColumnType；单属性等价 IsUnTimeZoneDateTime()（见「扩展方法 API 速查」）
}
```
赋值改无时区：`CreatedAt = DateTime.UtcNow.ToUnspecifiedDateTime();`
DDL 改列：迁移脚本 `created_at timestamp without time zone ...`

### 场景 3：已有库是 timestamptz
EF 模型配了无时区后，与现有库列类型不一致仍会冲突。需重建库让列变无时区：
- 用 SQL 迁移脚本包（`Azrng.SqlMigration`）：改脚本为 `timestamp without time zone`，删 `app_version_log`（版本记录表，默认名）+ 表让其重跑，或换新库名。
- 或手动 `ALTER TABLE x ALTER COLUMN c TYPE timestamp without time zone;`

## 真实案例（电影管理系统）

电影管理系统的类别/电影/影厅/员工**所有编辑都 500**。根因：实体继承空 `IEntity`、时间用 `DateTime.UtcNow`、列实际是 `timestamptz`。修复 = 场景 2 + 场景 3：
1. DbContext `OnModelCreating` 把所有 DateTime 列 `SetColumnType("timestamp without time zone")`。
2. 实体时间赋值改 `DateTime.UtcNow.ToUnspecifiedDateTime()`。
3. SceneController 业务时间 `ShowTime = request.ShowTime.ToUnspecifiedDateTime()`。
4. 迁移脚本 `timestamp` → `timestamp without time zone`，删表 + 版本记录表重跑迁移。
验证：4 个编辑接口（category/movie/room/employee）PUT 全部 `isSuccess`。

## 反模式 / 别踩

- ❌ 用 `AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true)`：legacy 兼容开关，官方不建议长期用，治标。
- ❌ 只改 DDL 不改模型：EF 按模型发参数，依旧 timestamptz。
- ❌ 实体时间混用 `DateTime.UtcNow`（Utc）与 `DateTime.Now`（Local）：列类型单一，混用易错。统一无时区。
- ❌ 给无时区列传 `Kind=Utc` 值：无时区列虽不校验 Kind，但语义乱；坚持 `ToUnspecifiedDateTime()`。
