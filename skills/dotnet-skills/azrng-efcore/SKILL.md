---
name: azrng-efcore
description: "Guide for using the Azrng Common.EFCore family of NuGet packages to operate databases in .NET apps. Use when installing or injecting the EFCore provider (PostgreSQL, MySQL, SQLite, SQLServer, InMemory), defining entities on the Identity base classes, calling IBaseRepository / IUnitOfWork, creating custom repositories on BaseRepository<T>, choosing raw-SQL alternatives (Common.Dapper IDapperRepository, Azrng.DynamicSqlBuilder + Azrng.JSqlParser for runtime-configurable SQL), configuring SQL migrations with distributed migration locks, diagnosing PostgreSQL timestamp errors, or running the DbContext under Blazor Server (circuit-scoped lifetime, 'A second operation was started' errors, per-operation scopes). Keywords: Common.EFCore, IBaseRepository, IUnitOfWork, DbContext, 仓储, 自定义仓储, BaseRepository, IScopedDependency, Dapper, IDapperRepository, DynamicSqlBuilder, JSqlParser, 动态SQL, 原生SQL, 迁移, 迁移锁, LockProvider, Blazor Server, 电路, second operation, ToUnspecifiedDateTime, IsUnTimeZoneDateTime, 墙钟约定, EF 表达式树, could not be translated."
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

## 核心工作流（5 步）

### 1. 安装包

数据访问项目（含 DbContext 的项目）引用：基础包 `Common.EFCore` + 对应 provider 包。实体所在项目引用 `Common.EFCore`（取基类/时间扩展）即可。

```xml
<!-- EntityFrameworkal 项目 -->
<PackageReference Include="Common.EFCore" Version="1.8.0" />
<PackageReference Include="Common.EFCore.PostgresSql" Version="1.8.0" />
<!-- IDomain 项目（仅实体） -->
<PackageReference Include="Common.EFCore" Version="1.8.0" />
```

> 以上版本是当前核实基线：`Common.EFCore` 1.8.0、PostgreSQL provider `Common.EFCore.PostgresSql` 1.8.0（2026-11 实测项目锁定版本，构建 / 迁移 / 仓储链路验证通过）。**包的注入签名 / 参数单位 / 自动注册范围以锁定版本解包 XML 或反射探测为准，本文档口径可能滞后于包版本**（如 `AddEntityFramework<T>` 已内含 UnitOfWork / Repository / 发号注册，不要重复手写）。其他 provider 按项目锁定版本核实 API 与行为，核实流程见文末「包 API 核实流程」。

### 2. 注入（Program.cs）

provider 包的 `AddEntityFramework<TDbContext>` 扩展在 `Microsoft.Extensions.DependencyInjection` 命名空间下，自动注册 DbContext + `IBaseRepository<T>` + 非泛型 `IUnitOfWork`。**仅当**要用泛型 `IUnitOfWork<TDbContext>`（多上下文场景）时才追加 `.AddUnitOfWork<TDbContext>()`（来自 `Azrng.EFCore` 基础包）。

```csharp
using Azrng.EFCore;                       // AddUnitOfWork（仅泛型版本需要）
// 按数据库引入 provider 命名空间（AddEntityFramework<T> 来自它）
// PostgreSQL 无需显式 using（扩展在 Microsoft.Extensions.DependencyInjection）

builder.Services.AddEntityFramework<AppDbContext>(config =>
{
    config.ConnectionString = builder.Configuration.GetConnectionString("Default")!;
    config.Schema = "public";             // PostgreSQL schema；其它库可留空
    config.UseOldUpdateColumn = false;    // 是否用旧字段名 creator/modifyer/modify_time
});
// 多数场景到此即可，注入 IUnitOfWork 直接用。多 DbContext 时才追加：
// .AddUnitOfWork<AppDbContext>();
```

> PostgreSQL provider 的配置参数类型是 `Azrng.EFCore.EfCoreConnectOption`，定义在基础包 `Common.EFCore`，不是 `Azrng.EFCore.PostgresSql`。`AddEntityFramework<TDbContext>` 扩展方法位于 `Microsoft.Extensions.DependencyInjection`。`WorkId` 默认由 `Snowflake` 按本机标识（非回环 IPv4，无则机器名）稳定哈希 + 进程 Id 自动派生——只降低多机/多进程撞号概率、不保证唯一，`IsSnakeCaseNaming` 默认是 `true`；除非已经明确设计节点号或命名策略，否则不要显式覆盖这两个默认值（分布式部署有节点号分配方案时才设 `config.WorkId`）。该注册过程会按最终的 `WorkId` 调 `Snowflake.ConfigureWorkerId`（Common.EFCore 1.7.1+ 已用 `Azrng.Core.Helpers.Snowflake` 替换 `IdHelper` 包），使用实体基类或直接调用 `Snowflake.NewId()` 时，通常不需要再单独调用 `AddIdHelper`（该 API 保留兼容，内部等价 `Snowflake.ConfigureWorkerId`）。
>
> **该注册还携带两个隐藏副作用（1.7.x 源码核实），脱离它单独构建 DbContext 模型会失真**：①写入全局静态 `EfCoreGlobalConfig.SetConfig(DatabaseType.PostgresSql, ...)`——包配置基类里的 `IsUnTimeZoneDateTime(DbType == PostgresSql)` 靠它才真正生效，跳过注册时基类不配时间类型（详见 references/postgres-time-pitfall.md 场景 1 的路径条件）；②`IsSnakeCaseNaming = true` 时在 options 管道挂 `UseSnakeCaseNamingConvention`——蛇形列名仅存在于经注册构建的模型，临时工程核对 DDL 必须复刻同一管道（见「迁移脚本与 EF 模型核对」）。

> 自定义 DbContext 时重写 `OnModelCreating`，调 `ApplyConfigurationsFromAssembly(Assembly.GetExecutingAssembly())` 扫描本程序集（EntityFramework 层）的 `*Etc` 配置类；加 `HasDefaultSchema(...)` 设默认 schema。详见 references/entities-and-context.md。

### 3. 定义实体

优先用包提供的基类，自动带主键（long，`Azrng.Core.Helpers.Snowflake` 雪花 ID）和审计字段。基类无参构造函数已自动 `Id = Snowflake.NewId()`，业务实体只需在构造函数里 `SetCreator` 填审计信息：

```csharp
using Azrng.EFCore.Entities;
using Azrng.Core.Extension;    // ToUnspecifiedDateTime
// 手工生成 Id 才需要 using Azrng.Core.Helpers;  // Snowflake.NewId()

public class User : IdentityOperatorStatusEntity   // Id+审计+软删除/禁用
{
    public string Account { get; set; } = string.Empty;

    public User()
    {
        SetCreator("system");   // Id 由基类自动 Snowflake.NewId()，不必显式写
    }

    public User(string account) : this()   // 链式调无参构造
    {
        Account = account;
    }
}
```

> 配套在 EntityFramework 层写 `{Entity}Etc.cs` 配置类（继承包的配置基类 `EntityTypeConfigurationIdentityOperatorStatus<TEntity, TKey>`）+ DbContext 用 `ApplyConfigurationsFromAssembly` 扫描，完整套路见 references/entities-and-context.md。

**时间字段统一用无时区值**：`DateTime.Now.ToUnspecifiedDateTime()`，配合 `IsUnTimeZoneDateTime()` 列声明。完整基类对照与选择见 references/entities-and-context.md。

### 4. CRUD（注入 IBaseRepository<T>）

```csharp
public class UserService
{
    private readonly IBaseRepository<User> _userBaseRepository;   // 字段名：_{实体单数}BaseRepository
    public UserService(IBaseRepository<User> userBaseRepository)
    {
        _userBaseRepository = userBaseRepository;   // 显式构造函数 + private readonly
    }

    public Task<User?> GetAsync(long id) { return _userBaseRepository.GetAsync(x => x.Id == id); }
    public Task AddAsync(User user) { return _userBaseRepository.AddAsync(user, submit: true); }   // submit=true 立即保存
    public Task<List<User>> ActiveAsync() { return _userBaseRepository.GetListAsync(x => !x.Deleted); }
    public Task<bool> ExistsAsync(string account) { return _userBaseRepository.AnyAsync(x => x.Account == account); }
}
```

> `AddAsync/UpdateAsync/DeleteAsync(entity, submit)` 的 `submit=false` 只表示该仓储调用不立即执行 `SaveChanges`。需要统一保存时，必须显式调用 `_unitOfWork.SaveChangesAsync()`；事务作用域的 `CommitAsync()` 只提交数据库事务，不会替代保存。完整 API（查询/分页/批量更新/原生 SQL）见 references/repository-and-unitofwork.md。

### 5. 事务（注入 IUnitOfWork）

多写操作原子化用工作单元，**推荐显式作用域**（Dispose 自动回滚未提交事务）：

```csharp
await using var scope = await _unitOfWork.BeginTransactionScopeAsync();
try {
    await _orderRep.AddAsync(order);
    await _itemRep.AddAsync(items);   // 批量新增即 AddAsync 集合重载（无 AddRangeAsync）
    await _unitOfWork.SaveChangesAsync();
    await scope.CommitAsync();
} catch { await scope.RollbackAsync(); throw; }
```

`CommitAsync()` 只提交数据库事务，不会触发 `SaveChanges`；事务中的变更必须先显式调用 `_unitOfWork.SaveChangesAsync()`，再提交事务。

三种事务方式对比见 references/repository-and-unitofwork.md。**InMemory provider 不支持任何一种事务入口**（测试环境替身/换库方案见同文件「InMemory provider 不支持事务」）。

## 分页与条件查询扩展（常用）

列表查询不要手写 `CountAsync()` + `Skip().Take()`，用框架的分页/条件扩展。扩展分属两个命名空间，按需 `using`。

**条件筛选**（`Azrng.Core.Extension`，`using Azrng.Core.Extension;`）——替代手写 `if (...) query = query.Where(...)`：

| 扩展 | 用途 |
|---|---|
| `.WhereIfNotNullOrWhiteSpace(string? value, predicate)` | 值非空/非空白才 Where（列表筛选最常用） |
| `.WhereIfNotNull<T,F>(F? value, predicate)` | 值非 null 才 Where（值类型/对象筛选） |
| `.WhereIfTrue(bool condition, predicate)` / `.QueryableWhereIf(...)` | 任意布尔条件才 Where |
| `.WhereAny(params predicates)` | 多条件 OR 查询 |

**分页**（`Azrng.EFCore.Extensions`，`using Azrng.EFCore.Extensions;`）——一次完成 Count + Skip/Take：

```csharp
using Azrng.Core.CommonDto;       // 分页总数引用
using Azrng.Core.Extension;       // 条件查询扩展
using Azrng.Core.Requests;        // 分页请求基类
using Azrng.Core.Results;         // 分页结果模型
using Azrng.EFCore.Extensions;    // 分页查询扩展

// 推荐：传 GetPageRequest + RefAsync<int> 接收总数，内部一次 Count + 分页
var total = new RefAsync<int>();
var list = await query.ToPageListAsync(request, total);   // request: GetPageRequest

// 也可只取一页、不要总数：
var page  = await query.ToPageListAsync(request);          // 不算 total
var page2 = await query.ToPageListAsync(pageIndex, pageSize);
```

> `ToPageListAsync` 来自 `Common.EFCore`（`Azrng.EFCore.Extensions`），返回 `Task<List<T>>`；`PagedBy(GetPageRequest)` 只分页不算总数（来自 `Azrng.Core.Extension`），用于已单独算过总数的场景。

**分页结果模型**（`Azrng.Core.Results`，`using Azrng.Core.Results;`）——`GetQueryPageResult<T>`，含 `Rows`(List<T>) + `PageInfo`(PageIndex/PageSize/Total/TotalPage)：

```csharp
// request 继承 GetPageRequest（自带 PageIndex/PageSize，using Azrng.Core.Requests）
public async Task<GetQueryPageResult<ProductDto>> GetListAsync(ProductListRequest request)
{
    var total = new RefAsync<int>();
    var list = await _repo.EntitiesNoTacking.Where(p => !p.Deleted)
        .WhereIfNotNullOrWhiteSpace(request.Name, p => p.Name.Contains(request.Name!))
        .OrderByDescending(p => p.CreateTime)
        .Select(p => new ProductDto { /* ... */ })
        .ToPageListAsync(request, total);

    return new GetQueryPageResult<ProductDto>(list, new GetQueryPageResult(request, total));
}
```

> `RefAsync<T>`（`using Azrng.Core.CommonDto;`）有到 `T` 的隐式转换，`new GetQueryPageResult(request, total)` 里 `RefAsync<int>` 可直接当 `long totalCount` 用。分页在 AppService 的整体编排（含全局返回包装）见 onion-architecture skill「分页查询最佳实践」。

## 自定义仓储（仅复杂查询需要）

默认**不为每个实体建仓储**：直接注入 `IBaseRepository<T>`（`AddEntityFramework<T>` 已自动注册，见 providers.md「各注册了什么」）。仅当查询逻辑复杂、需要封装复用（如跨三表 JOIN + 去重 + 多状态过滤）时才定义自定义仓储，落点按团队惯例（与 onion-architecture skill 分层表 Storage 行一致）：

- **接口**：`I{实体名}Repository : IBaseRepository<T>`，放 `IDomain/{业务域}Manager/`（命名空间 `根.{业务域}Manager`）。
- **实现**：`{实体名}Repository : BaseRepository<T>, IScopedDependency, I{实体名}Repository`，放 `Storage/{业务域}Manager/`（Storage 工程引用 EntityFramework 工程）。
- **`BaseRepository<T>` 不带生命周期标记**——实现类必须**显式标注 `IScopedDependency`** 才会被宿主 `RegisterBusinessServices("Root.*.dll")` 约定扫描注册；漏标则启动 DI 校验直接失败（`Unable to resolve I{实体名}Repository`）。从其他工程移植仓储惯例时这是第一个崩点（参照工程基类自带 `IScopedDependency`，本系列包不带）。
- **接口收窄取舍**：接口继承 `IBaseRepository<T>` 会让实现同时暴露全部基类仓储成员（调用方可拿到 `Entities` 裸 `IQueryable` 绕过封装）；是否收窄为只暴露自定义方法按场景取舍——收窄则接口不继承 `IBaseRepository<T>`，实现类仍可继承 `BaseRepository<T>` 复用基建。
- 实现内多表查询统一 LINQ **方法语法**（`.Join()` 链），禁止查询表达式语法（`from x in ... join ...`），单语句读不包事务。

```csharp
// IDomain/MenuManager/IMenuRepository.cs —— 接口（IDomain 层）
namespace Root.MenuManager;

public interface IMenuRepository : IBaseRepository<Menu>
{
    Task<List<Menu>> GetAuthorizedMenusAsync(long userId);
}

// Storage/MenuManager/MenuRepository.cs —— 实现（Storage 层，工程引用 EntityFramework）
using Azrng.Core.DependencyInjection;
using Azrng.EFCore;

namespace Root.MenuManager;   // 业务域命名空间跨工程共用，不带工程段

public class MenuRepository : BaseRepository<Menu>, IScopedDependency, IMenuRepository
{                                                    // ↑ IScopedDependency 必须显式标注
    public MenuRepository(RootDbContext dbContext) : base(dbContext)
    {
    }

    public Task<List<Menu>> GetAuthorizedMenusAsync(long userId)
    {
        // 三表 JOIN 走 .Join() 方法链，单语句读不包事务
        /* ... */
    }
}
```

**LINQ 之外的原生 SQL 选型**（自定义仓储内部按此排序，均落 Storage 层实现；全部为可选项，触发门槛不满足不引入）：

1. **LINQ 可表达**（含 JOIN / 分页 / 固定语义查询）→ `BaseRepository<T>` 上的 LINQ 方法语法，默认路径。
2. **固定 SQL 的报表 / 多结果集 / 分页原生查询** → `Common.Dapper`（基线 0.2.0）：`AddDapper()`（Service 组合根注册）后注入 `IDapperRepository`——`QueryAsync<T>` / `QueryPagedAsync<T>` / `QueryMultipleAsync` / `ExecuteInTransactionAsync`。用它替代手写 Dapper 或 `FromSql`；实体 CRUD 仍走 `IBaseRepository`，不因「Dapper 快」迁移既有 EF 路径。
3. **查询条件、表名或 SQL 模板运行时可配置（元数据驱动查询），或需要 SQL 解析 / 改写 / 权限条件注入** → `Azrng.DynamicSqlBuilder` + `Azrng.JSqlParser`：前者按条件片段列表（含 IN/NOT IN、排序、分页、COUNT）参数化拼装 `Sql + DynamicParameters`，后者把 SQL 解析为强类型 AST 做改写（如自动注入权限 WHERE）。引用形态：`Azrng.DynamicSqlBuilder` 独立成工程、随解决方案 ProjectReference 引入，`Azrng.JSqlParser` 为 NuGet 包。**触发门槛**：组件是独立工程且体量大，纯 CRUD 项目不引入；连接池等基础设施细节（如 `NpgsqlConnection` 对象池）同样收敛在 Storage/组合根，不向业务层暴露。
4. **行锁（`FOR UPDATE`）等单一事务原语** → 维持现行口径：AppService 注入 DbContext，`BeginTransactionAsync()` + `FromSqlInterpolated`。

NEVER 手拼查询条件字符串（`$" ... WHERE {field} = '{value}'"` 式注入面）；条件拼装交 Dapper 参数或 DynamicSqlBuilder 的 `DynamicParameters`。

## SQL 脚本迁移（Azrng.SqlMigration）

数据库 schema 变更用 SQL 脚本版本化管理（不走 EF Core 的 Code-First Migrations）。装 `Azrng.SqlMigration` 包，应用启动时自动按版本顺序执行未应用的脚本，已执行的记在版本日志表、不重复跑。

**安装**（Service 项目，当前基线 0.6.1）：
```bash
dotnet add package Azrng.SqlMigration
```

**注册**（Program.cs）：`AddSqlMigrationService(名字, 配置)` 链 `.AddAutoMigration()`（启动自动执行）：
```csharp
using Azrng.SqlMigration;
using Npgsql;

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")!;
var migrationSqlPath = Path.Combine(
    builder.Environment.ContentRootPath,
    "wwwroot",
    "MigrationSql");

builder.Services.AddSqlMigrationService("default", config =>
{
    config.Schema = "public";                  // 数据库 schema
    config.VersionPrefix = string.Empty;       // SQL 文件版本前缀（默认 "version"）
    config.SqlRootPath = migrationSqlPath;     // SQL 脚本目录（Service/wwwroot/MigrationSql）
    config.ConnectionBuilder = _ => new NpgsqlConnection(connectionString);
}).AddAutoMigration();                         // ← 启动时自动跑未应用的脚本
```

`ConnectionBuilder` 的真实类型是 `Func<IServiceProvider, IDbConnection>`；使用 PostgreSQL 时，Service 项目应直接引用 `Npgsql`，并通过 `sp => new NpgsqlConnection(connectionString)` 创建连接。

**迁移锁（多副本部署默认装配，单实例且不扩副本可省）**：`SqlMigrationStartupFilter` 仅在 `config.LockProvider != null` 时加锁，不配锁则多副本滚动发布并发启动会同时执行同一批脚本（版本日志表是后写记录，DDL 不幂等）。锁源按项目现状选：已用 Redis 则 `AddRedisLockProvider(连接串)`（`Azrng.DistributeLock.Redis`），无 Redis 则 `AddDbLockProvider(同库连接串)`（`Azrng.DistributeLock.PostgreSql`，锁表 `distribute_lock` 由包 `CREATE SCHEMA/TABLE IF NOT EXISTS` 自动建于同库，零新增外部组件）。关键坑：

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

**SQL 脚本约定**：放 `Service/wwwroot/MigrationSql/`，**文件名必须是三段式（四段式）数字版本**：`1.0.0.sql`、`1.1.0.txt`（或 `1.0.0.1.sql`），每段是 `0-999` 的整数，升级按数字递增（如 `1.0.0` → `1.0.1`）。版本号解析器（0.6.0+ fail-fast）只接受以 `.` 分隔的三段或四段数字：`1.sql`、`1.0.sql`（段数不足）、`1000.0.0`（段越界）、`1.0.0_init`（混入非数字，描述会被一起当版本号）都会抛 `InvalidOperationException` 使**迁移启动失败**——0.5.x 及以前是记错误日志返回版本 0、脚本被静默跳过（应用照常启动但表没建），升级后这类隐藏失败会变成显式启动失败，目录里混入的非脚本 `.sql`/`.txt` 文件必须清走。如果设置了非空 `VersionPrefix`，文件名必须以该前缀开头，例如默认配置对应 `version1.0.0.sql`；`VersionPrefix` 设为 `string.Empty` 时扫描目录下**全部** `.sql`/`.txt` 文件，任何一个命名非法都会拖垮启动。

> **迁移启动自检**：`VersionPrefix` 默认值是 `"version"`，纯版本文件名必须显式设置为 `string.Empty`；`SqlRootPath` 应使用 `Path.Combine(builder.Environment.ContentRootPath, "wwwroot", "MigrationSql")` 等方式得到绝对路径。目录不存在只记信息日志并保持旧版本；前缀不匹配时文件根本不被扫描，同样静默保持旧版本——这两类配置错误不会抛到启动流程，必须启动后核对迁移日志中的最新版本（默认表为 `app_version_log`）和 `SQL迁移脚本执行成功` 日志才能发现（0.6.0+ 文件名版本解析非法才会显式抛 `InvalidOperationException`）。启动过滤器报 `42P01 relation does not exist` 时，先核对过滤器注册顺序（迁移后补数据的自定义过滤器应晚于 `.AddAutoMigration()` 注册）与迁移日志确认已实际执行，再排查其他原因。

> 已应用的脚本**不可修改**（版本日志已记录其版本）——改结构就新增一个更高版本的脚本。多库场景调多次 `AddSqlMigrationService(不同名字, ...)`，各自独立版本管理。

> **历史库中途接入**：为已在线的存量库补迁移脚本时，脚本可安全重放（幂等：`IF NOT EXISTS` / `ON CONFLICT` 等）的场景不需要 `IInitVersionSetter`——版本日志表首次执行自动创建，存量脚本从零顺序跑一遍即可；仅当存量脚本不可安全重放时，才用 `IInitVersionSetter` 预置初始版本、避免存量脚本重放。0.6.0+ 基线版本会幂等写入版本日志表（已存在同版本不重复写），版本表能看到基线行、不再每次启动重复探测。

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

## 包 API 核实流程

当 NuGet 文档、技能示例和编译结果不一致时，按以下顺序核实，结论必须绑定具体包版本：

1. 能联网时先查包文档站 <https://azrng.github.io/nuget-packages/>：索引 `llms.txt` 定位包 → 分包页 `packages/<程序集名>.md` 读用法、全部重载签名、默认行为速查表与版本更新记录。
2. 站点不可达或页面未覆盖时，查看锁定版本的包 XML 文档、README 和传递依赖，确认类型、命名空间和公开签名。
3. 再建立最小可编译示例，优先用编译器确认泛型、委托和返回类型，不要只凭 IntelliSense 或旧代码猜测。
4. 对运行时行为（路径、环境条件、静默跳过、结果过滤）补一个最小集成验证，并记录日志和实际响应。
5. 只有源码和公开文档仍无法解释行为时，才使用反射或 IL 分析；不要把某一次反编译结果当成跨版本稳定契约。
