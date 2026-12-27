# 自定义仓储、Dapper 和动态 SQL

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
2. **固定 SQL 的报表 / 多结果集 / 分页原生查询** → `Common.Dapper`：`AddDapper()`（Service 组合根注册）后注入 `IDapperRepository`——`QueryAsync<T>` / `QueryPagedAsync<T>` / `QueryMultipleAsync` / `ExecuteInTransactionAsync`。用它替代手写 Dapper 或 `FromSql`；实体 CRUD 仍走 `IBaseRepository`，不因「Dapper 快」迁移既有 EF 路径。
3. **查询条件、表名或 SQL 模板运行时可配置（元数据驱动查询），或需要 SQL 解析 / 改写 / 权限条件注入** → `Azrng.DynamicSqlBuilder` + `Azrng.JSqlParser`：前者按条件片段列表（含 IN/NOT IN、排序、分页、COUNT）参数化拼装 `Sql + DynamicParameters`，后者把 SQL 解析为强类型 AST 做改写（如自动注入权限 WHERE）。引用形态：`Azrng.DynamicSqlBuilder` 独立成工程、随解决方案 ProjectReference 引入，`Azrng.JSqlParser` 为 NuGet 包。**触发门槛**：组件是独立工程且体量大，纯 CRUD 项目不引入；连接池等基础设施细节（如 `NpgsqlConnection` 对象池）同样收敛在 Storage/组合根，不向业务层暴露。
4. **行锁（`FOR UPDATE`）等单一事务原语** → 维持现行口径：AppService 注入 DbContext，`BeginTransactionAsync()` + `FromSqlInterpolated`。

NEVER 手拼查询条件字符串（`$" ... WHERE {field} = '{value}'"` 式注入面）；条件拼装交 Dapper 参数或 DynamicSqlBuilder 的 `DynamicParameters`。
