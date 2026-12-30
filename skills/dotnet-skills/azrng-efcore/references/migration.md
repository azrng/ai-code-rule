# SQL 脚本迁移与迁移锁

## SQL 脚本迁移（Azrng.SqlMigration）

项目选用 `Azrng.SqlMigration` 时，数据库 schema 变更用 SQL 脚本版本化管理（不走 EF Core 的 Code-First Migrations）。装 `Azrng.SqlMigration` 包，应用启动时自动按版本顺序执行未应用的脚本，已执行的记在版本日志表、不重复跑。

**安装**（Service 项目，版本取最新稳定版）：
```bash
dotnet add package Azrng.SqlMigration
```

**注册**（Program.cs，以下省锁示例仅限用户明确单实例且不扩副本，其余情况须合并下方锁配置）：`AddSqlMigrationService(名字, 配置)` 链 `.AddAutoMigration()`（启动自动执行）：
```csharp
using Azrng.SqlMigration;
using Npgsql;

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")!;
var migrationSqlPath = Path.Combine(
    builder.Environment.ContentRootPath,
    "MigrationSql");

builder.Services.AddSqlMigrationService("default", config =>
{
    config.Schema = "public";                  // 数据库 schema
    config.VersionPrefix = string.Empty;       // SQL 文件版本前缀（默认 "version"）
    config.SqlRootPath = migrationSqlPath;     // SQL 脚本目录（Service/MigrationSql）
    config.ConnectionBuilder = _ => new NpgsqlConnection(connectionString);
}).AddAutoMigration();                         // ← 启动时自动跑未应用的脚本
```

`ConnectionBuilder` 的真实类型是 `Func<IServiceProvider, IDbConnection>`；使用 PostgreSQL 时，Service 项目应直接引用 `Npgsql`，并通过 `sp => new NpgsqlConnection(connectionString)` 创建连接。

**迁移锁（多副本部署默认装配，用户明确单实例且不扩副本可省）**：`SqlMigrationStartupFilter` 仅在 `config.LockProvider != null` 时加锁，不配锁则多副本滚动发布并发启动会同时执行同一批脚本（版本日志表是后写记录，DDL 不幂等）。锁源按项目现状选：已用 Redis 则 `AddRedisLockProvider(连接串)`（`Azrng.DistributeLock.Redis`），无 Redis 则 `AddDbLockProvider(同库连接串)`（`Azrng.DistributeLock.PostgreSql`，锁表 `distribute_lock` 由包 `CREATE SCHEMA/TABLE IF NOT EXISTS` 自动建于同库，零新增外部组件）。关键坑：

- **`ILockProvider.LockAsync` 拿不到锁返回 null 不抛错**，挂进 `config.LockProvider` 时必须 `?? throw`，否则第二副本静默无锁并发迁移。
- `getLockTimeOut` 默认仅 5 秒；多副本并发启动应显式传长（如 5 分钟）让后启动副本排队等首个副本迁完，锁有效期（expire）覆盖长脚本。
- 锁 key 按迁移名（如 `migration_default`）。

```csharp
// 无 Redis 场景：同库 PG 锁兜底
builder.Services.AddDbLockProvider(connectionString);

builder.Services.AddSqlMigrationService("default", config =>
{
    /* ...同上... */
    config.LockProvider = async sp =>
        await sp.GetRequiredService<ILockProvider>().LockAsync(
            "migration_default",
            TimeSpan.FromMinutes(5),      // 等待上限：让后启动副本排队
            TimeSpan.FromMinutes(5))      // 锁有效期：覆盖长脚本
        ?? throw new InvalidOperationException("未获取到迁移锁，无法执行数据库迁移");
}).AddAutoMigration();
```

> 迁移只能由 `.AddAutoMigration()` 注册的启动过滤器触发：包内执行服务（如 `ISqlMigrationService`）是 internal，不要手动从容器解析服务来触发迁移或单独执行脚本。

> **执行时序与迁移后补数据**：迁移在 `RunAsync()` 内由启动过滤器执行——晚于 Program 顶层语句、早于 Kestrel 监听。迁移完成后要跑 C# 逻辑（种子数据、缓存预热等）时，用自定义 `IStartupFilter` 挂接：ASP.NET Core 宿主对 `IStartupFilter` 集合按注册顺序依次包裹，先注册者位于最外层、先执行（实际执行顺序与注册顺序一致）。因此迁移后补数据的自定义过滤器须在 `.AddAutoMigration()` **之后**注册才会后于迁移运行；注册在之前会先于迁移执行，此时查询迁移才创建的表（如种子数据查业务表）会直接报 `42P01 relation does not exist` 导致宿主启动失败。

**SQL 脚本约定**：放 `Service/MigrationSql/`，**文件名必须是三段式（四段式）数字版本**：`1.0.0.sql`、`1.1.0.txt`（或 `1.0.0.1.sql`），每段是 `0-999` 的整数，升级按数字递增（如 `1.0.0` → `1.0.1`）。版本号解析器（0.6.0+ fail-fast）只接受以 `.` 分隔的三段或四段数字：`1.sql`、`1.0.sql`（段数不足）、`1000.0.0`（段越界）、`1.0.0_init`（混入非数字，描述会被一起当版本号）都会抛 `InvalidOperationException` 使**迁移启动失败**——0.5.x 及以前是记错误日志返回版本 0、脚本被静默跳过（应用照常启动但表没建），升级后这类隐藏失败会变成显式启动失败，目录里混入的非脚本 `.sql`/`.txt` 文件必须清走。如果设置了非空 `VersionPrefix`，文件名必须以该前缀开头，例如默认配置对应 `version1.0.0.sql`；`VersionPrefix` 设为 `string.Empty` 时扫描目录下**全部** `.sql`/`.txt` 文件，任何一个命名非法都会拖垮启动。

### 从发布目录验证空库启动

1. 在宿主 csproj 的 `ItemGroup` 中声明 `<Content Include="MigrationSql/**" CopyToOutputDirectory="PreserveNewest" CopyToPublishDirectory="PreserveNewest" />`。分别检查 build、publish 目录中的脚本和实际启动时的 `SqlRootPath`。只依赖 SDK 隐式复制或 `None` 可能漏发。
2. 将脚本置于所有静态服务根之外。用已知脚本路径做匿名 GET，确认拿不到 SQL。存量应用检查 `StaticFileOptions` 映射，无静态资源时移除 `UseDefaultFiles` 和 `UseStaticFiles`。
3. 用全新空库按部署流程真实启动。若报 `3F000`，核对 compose init 或建库脚本是否在创建版本日志表前建好所需 schema。此时首个迁移还没执行。
4. 若报 `42P01`，检查首个或基线脚本是否建齐基表，再查执行日志与补数据的过滤器顺序。增量链跑完也可能缺表。重启确认没有重复执行。

> **迁移启动自检**：`VersionPrefix` 默认值是 `"version"`，纯版本文件名必须显式设置为 `string.Empty`；`SqlRootPath` 应使用 `Path.Combine(builder.Environment.ContentRootPath, "MigrationSql")` 等方式得到绝对路径。目录不存在只记信息日志并保持旧版本；前缀不匹配时文件根本不被扫描，同样静默保持旧版本——这两类配置错误不会抛到启动流程，必须启动后核对迁移日志中的最新版本（默认表为 `app_version_log`）和 `SQL迁移脚本执行成功` 日志才能发现（0.6.0+ 文件名版本解析非法才会显式抛 `InvalidOperationException`）。启动过滤器报 `42P01 relation does not exist` 时，先核对过滤器注册顺序（迁移后补数据的自定义过滤器应晚于 `.AddAutoMigration()` 注册）与迁移日志确认已实际执行，再排查其他原因。

> 已应用的脚本**不可修改**（版本日志已记录其版本）——改结构就新增一个更高版本的脚本。多库场景调多次 `AddSqlMigrationService(不同名字, ...)`，各自独立版本管理。

> **历史库中途接入**：为已在线的存量库补迁移脚本时，脚本可安全重放（幂等：`IF NOT EXISTS` / `ON CONFLICT` 等）的场景不需要 `IInitVersionSetter`——版本日志表首次执行自动创建，存量脚本从零顺序跑一遍即可；仅当存量脚本不可安全重放时，才用 `IInitVersionSetter` 预置初始版本、避免存量脚本重放。0.6.0+ 基线版本会幂等写入版本日志表（已存在同版本不重复写），版本表能看到基线行、不再每次启动重复探测。
