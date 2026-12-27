# 注册、实体、CRUD 与工作单元示例

## 核心工作流（5 步）

### 1. 安装包

数据访问项目（含 DbContext 的项目）引用：基础包 `Common.EFCore` + 对应 provider 包。实体所在项目引用 `Common.EFCore`（取基类/时间扩展）即可。

```bash
# 不带版本号 = 取 NuGet 最新稳定版
dotnet add package Common.EFCore
dotnet add package Common.EFCore.PostgresSql
```

> **技能不固定包版本，一律取最新稳定版**（示例版本号会过期误导）。**注入签名 / 参数单位 / 自动注册范围查包文档站分包页**（<https://azrng.github.io/nuget-packages/>）；存量项目锁定的旧版本与分包页不同时，回退该版本解包 / 源码核实。本文档口径可能滞后于包版本（如 `AddEntityFramework<T>` 已内含 UnitOfWork / Repository / 发号注册，不要重复手写）。核实流程见文末「包 API 核实流程」。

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
> **该注册还携带两个隐藏副作用（1.7.x 源码核实），脱离它单独构建 DbContext 模型会失真**：①写入全局静态 `EfCoreGlobalConfig.SetConfig(DatabaseType.PostgresSql, ...)`——包配置基类里的 `IsUnTimeZoneDateTime(DbType == PostgresSql)` 靠它才真正生效，跳过注册时基类不配时间类型（详见 postgres-time-pitfall.md 场景 1 的路径条件）；②`IsSnakeCaseNaming = true` 时在 options 管道挂 `UseSnakeCaseNamingConvention`——蛇形列名仅存在于经注册构建的模型，临时工程核对 DDL 必须复刻同一管道（见「迁移脚本与 EF 模型核对」）。

> 自定义 DbContext 时重写 `OnModelCreating`，调 `ApplyConfigurationsFromAssembly(Assembly.GetExecutingAssembly())` 扫描本程序集（EntityFramework 层）的 `*Etc` 配置类；加 `HasDefaultSchema(...)` 设默认 schema。详见 entities-and-context.md。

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

> 配套在 EntityFramework 层写 `{Entity}Etc.cs` 配置类（继承包的配置基类 `EntityTypeConfigurationIdentityOperatorStatus<TEntity, TKey>`）+ DbContext 用 `ApplyConfigurationsFromAssembly` 扫描，完整套路见 entities-and-context.md。

**时间字段统一用无时区值**：`DateTime.Now.ToUnspecifiedDateTime()`，配合 `IsUnTimeZoneDateTime()` 列声明。完整基类对照与选择见 entities-and-context.md。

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

> `AddAsync/UpdateAsync/DeleteAsync(entity, submit)` 的 `submit=false` 只表示该仓储调用不立即执行 `SaveChanges`。需要统一保存时，必须显式调用 `_unitOfWork.SaveChangesAsync()`；事务作用域的 `CommitAsync()` 只提交数据库事务，不会替代保存。完整 API（查询/分页/批量更新/原生 SQL）见 repository-and-unitofwork.md。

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

三种事务方式对比见 repository-and-unitofwork.md。**InMemory provider 不支持任何一种事务入口**（测试环境替身/换库方案见同文件「InMemory provider 不支持事务」）。
