---
name: onion-architecture
description: "用于多项目 .NET 洋葱架构，确定 Azrng 各层职责、依赖方向、项目落点、AppService 与控制器协作、结果包装、JWT、分页、后台任务和适配器。单个类库的目录整理使用 dotnet-library。"
---

# 洋葱架构（Onion / Clean Architecture）分层指南

指导在 Azrng 系列解决方案里正确分层：哪一层放什么、层间依赖方向、项目结对（接口/实现）、典型 CRUD 功能落点，以及贯穿所有 AppService 的三条横切约定——**全局返回包装**、**分页查询**与**认证授权（JWT）**。

> 本文件是**决策入口与规则总览**；各层完整代码示例、跨层数据流、`.csproj` 依赖详见 `references/layer-responsibilities.md`。

## 分层全景

依赖**由外向内**，内层不得引用外层。`Core` 是最内核（零业务依赖），`Service` 是最外层（组装+入口）。

```
                ┌─────────────────────────────────────────┐
   外层(依赖内层) │  Service（Web 入口：Controllers/Program） │
                ├─────────────────────────────────────────┤
                │  Application（应用服务实现：业务编排）      │  ← IApplication 的实现
                ├─────────────────────────────────────────┤
                │  Domain（领域服务实现：可复用公共操作）               │  ← IDomain 的实现（按需）
                ├─────────────────────────────────────────┤
                │  EntityFramework / Storage（DbContext/存储/仓储）│
                ├─────────────────────────────────────────┤
   内核(被依赖)  │  IApplication  │  IDomain  │  Core        │
                │ (服务接口+DTO入口)│(实体+配置)│(纯DTO/常量) │
                └─────────────────────────────────────────┘
```

### 标准项目清单（按依赖从内到外）

| 项目 | 角色 | 可依赖 | 典型内容 |
|---|---|---|---|
| **Core** | 最内核，纯契约/契约数据 | 仅 NuGet 基础包 | DTO、Request/Response、枚举、常量 |
| **IDomain** | 领域契约层 | Core | 实体（Entity） |
| **IApplication** | 应用契约层 | Core, IDomain | AppService 接口（`I*AppService`） |
| **Domain** | 领域实现层 | IDomain, Adapter, EntityFramework | 领域服务实现（`{X}DomainService`）：封装可复用公共领域操作，可注入 IBaseRepository 写库；纯 CRUD 可空 |
| **Application** | 应用实现层 | IApplication, Domain | AppService 实现（`*AppService`）：用例编排、实体↔DTO 映射、调用 DomainService/仓储/适配器 |
| **EntityFramework** | 基础设施-数据 | Core, IDomain | `DbContext`、EFCore 配置类（`{Entity}Etc.cs`）、迁移 |
| **Service** | 入口/组装层 | Application, EntityFramework, Storage | `Controllers`、`HostedServices`（BackgroundService 后台任务，仅调度，见「后台任务 Worker」）、`Program.cs`（宿主生命周期）、`Startup.cs`（DI 装配 + 中间件管道）、配置 |
| **Adapter** | 外部适配器 | IDomain | 外部系统调用封装：`I{X}Adapter`（接口在 `IDomain/Adapter/`）+ 适配实现（`Adapter/Services/`）+ 可选 HTTP 客户端包装（`Adapter/HttpClients/`），屏蔽 HTTP/SDK 细节（可选） |
| **Storage** | 存储适配 | Core, EntityFramework | 文件/对象存储实现 + **自定义仓储实现**（团队惯例落点：接口在 `IDomain/{域}Manager/I{实体}Repository.cs`，实现放 `Storage/{域}Manager/`，Storage 工程引用 EntityFramework 工程；见 azrng-efcore skill「自定义仓储」）；文件/对象存储的能力接口定义在 `Core` |

> **接口/实现结对**：`I*` 项目只有抽象，对应无前缀项目是实现。`IApplication`/`Application`、`IDomain`/`Domain` 总是成对出现。控制器永远只依赖 `I*AppService`，不依赖实现。

解决方案和测试工程的目录树、slnx 分组与项目引用见[各层职责与目录结构](references/layer-responsibilities.md)。已有解决方案按实际边界增量修改。

## 核心规则（AI 必读）

1. **依赖单向向内**：外层引用内层，内层绝不引用外层。`Core` 不引用任何项目；`Service` 引用 `Application`（不直接引用 `IBaseRepository`）。
2. **控制器瘦**：控制器只做 HTTP 适配——接参数 → 调 `I*AppService` → 一行转发返回值。**不写 EF 查询、不注入 `IBaseRepository`、不写业务校验、不写 `Ok()`/`return ResultModel`**。
3. **应用编排 vs 领域操作分层**：`AppService`（应用层）承担**用例编排**——接 DTO → 调领域服务/仓储/适配器 → 返回 DTO + 实体↔DTO 映射；**可复用的公共领域操作下沉到 DomainService**（领域层），如「发会话消息」「读系统配置」这类被多个 AppService 复用的操作。**AppService 和 DomainService 都可注入 `IBaseRepository<T>` / `IUnitOfWork` 做数据访问**（并非 AppService 独占）。判断：单一用例、不复用 → 直接写在 AppService；多 AppService 复用 / 稳定领域概念 → 抽 DomainService。详见「领域服务 DomainService」。
4. **DTO 放 IApplication/{业务域}Manager/Dto/**：应用层 DTO/Request/Response 放 `IApplication/{业务域}Manager/Dto/`（如 `IApplication/RoleManager/Dto/CreateRoleRequest.cs`），一类一文件。不要在控制器内 inline 定义请求类。**「通用」= 跨业务域/跨模块复用**（公共枚举、常量、跨域包装）才放 `Core/Models`——单业务域的 DTO 即使接口、实现、控制器三方都在用也放 IApplication（控制器注入 `I*AppService` 时本来就引用 IApplication，不产生新依赖）。注意：不是「跨层共享（三方都用）」就入 Core——跨层使用是应用层 DTO 的常态，按那个判据所有 DTO 都会命中 Core，`IApplication/{业务域}Manager/Dto/` 规则将永远没有适用对象。领域服务/适配器接口签名用的业务对象 Bo 放 `IDomain/{业务域}Manager/Bo/`；外部适配器接口签名用的 Bo 放 `IDomain/Adapter/Bo/{外部系统}/`。业务域目录统一 `{业务域}Manager/` 后缀、同域跨工程共用命名空间 `根.{业务域}Manager`（不带工程段），`IDomain/Entities/`、`IDomain/Adapter/` 等基础设施目录不套 `Manager` 后缀。
5. **实体在 IDomain、配置在 EntityFramework**：实体（继承 `IdentityOperatorStatusEntity`）放 `IDomain/Entities/`；EFCore 配置类（`{Entity}Etc.cs`，继承 `EntityTypeConfigurationIdentityOperatorStatus<TEntity, TKey>`）放 **EntityFramework 层**，`Configure` 里设表名/列名/查询过滤；**映射单源**——表名/列名只在 `{Entity}Etc.cs` 维护一处，禁止同时在实体上挂 `[Table]`/`[Column]` 特性形成两份簿记（两份必然漂移）；DbContext 用 `ApplyConfigurationsFromAssembly(当前程序集)` 扫描它们（详见 azrng-efcore skill）。
6. **接口先行**：每个 AppService 先在 `IApplication` 定义 `IXxxAppService`，再在 `Application` 实现。控制器注入的是接口。
7. **返回值走全局包装（首选）**：AppService **成功直接 `return Task<T>`（业务对象）**，由 `CustomResultPackFilter` 自动包成 `ResultModel<T>(success)`；**业务校验/规则失败 `throw new ParameterException(msg)`**（或 `LogicBusinessException`），由全局异常中间件 `app.UseGlobalException()` 统一映射成失败结果。控制器一行转发 `return _appService.XxxAsync(...)`。**三件套缺一不可**（见「全局返回包装」）。历史写法 `Task<IResultModel<T>>` 手动 `Success/Error` 为迁移期可容忍，新代码不再使用。

## 按任务选读

- [返回契约、异常边界与接口装配](references/service-contract.md)
- [登录授权与分页接口核对](references/auth-and-paging.md)
- [领域操作与后台任务](references/domain-and-workers.md)
- [上传、对象存储与外部适配器](references/storage-and-adapters.md)

## JSON 序列化（IJsonSerializer）

需要 JSON 序列化时，统一注入 `IJsonSerializer`（`Azrng.Core.IJsonSerializer`），**不要在各处直接用 `JsonSerializer`/`JsonConvert`**——底层切换 STJ↔Newtonsoft 只改一处（Service 项目换实现包 + `ConfigureDefaultJson()` 注册）。API：`ToJson<T>` / `ToObject<T>` / `Clone<T>` / `ToList<T>`。

**硬约束（规则层 `backend-AGENTS.md`「雪花 id 线上类型」）**：HTTP 响应里 id 类 `long` 字段（主键、外键、`long?`）一律 long→string，防 JS `2^53` 精度丢失——属性标注包内置转换器或 MVC 层全局注册。注意 `ConfigureDefaultJson` 不碰 MVC 的 `AddJsonOptions`，业务层 `IJsonSerializer` 的配置管不到控制器响应。两个实测坑（Azrng.Core.Json / Azrng.Core.NewtonsoftJson 1.3.1）：①转换器必须与 MVC 实际序列化器同族——默认 STJ 管线里标 Newtonsoft 的 `JsonConverterLong` 不生效也不报错，id 照旧出数字；②Newtonsoft 全局 `Converters.Add(new LongToStringConverter())` 不覆盖 `long?`（`CanConvert` 只匹配 `typeof(long)`），要全覆盖用 `CustomContractResolver` 或逐属性标注。两种写法对照与装配代码见 `references/paging-and-json.md → JSON 序列化`。

## 新增一个完整 CRUD 功能的标准流程

以"商品(Product)管理"为例，自内向外依次落地（详版含每步完整代码见 `references/layer-responsibilities.md → 完整功能落点速查`）：

1. **IApplication/ProductManager/Dto/** — 应用层契约类一类一个文件、文件名与类名一致：`ProductDto.cs`、`ProductListRequest.cs`（继承 `GetPageRequest`）、`CreateProductRequest.cs`、`UpdateProductRequest.cs`。这些类只服务 Product 业务域，即使接口/实现/控制器三方共用也不放 Core（`Core/Models` 仅收跨业务域通用 DTO/枚举/常量，判据见核心规则 4）。
2. **IDomain/Entities/Product.cs** — 实体继承 `IdentityOperatorStatusEntity`，构造函数 `SetCreator("system")`。
3. **EntityFramework/ProductEtc.cs** — 配置类继承 `EntityTypeConfigurationIdentityOperatorStatus<Product, long>`，`base.Configure(builder)` 后设表名/列名/查询过滤。
4. **IApplication/ProductManager/IProductAppService.cs** — 接口，返回 `Task<T>` / `Task<GetQueryPageResult<T>>`（全局包装，不出现 IResultModel）。
5. **Application/ProductManager/ProductAppService.cs** — 实现类加 `IScopedDependency`（自动注册），注入 `IBaseRepository<Product>`，写查询/校验/CRUD；成功 `return dto`，业务失败 `throw new ParameterException(msg)`，资源不存在 `if (entity is null) throw new NotFoundException(msg)`；列表用 `WhereIfNotNullOrWhiteSpace` + `ToPageListAsync` + `GetQueryPageResult<T>`。`is null` 检查会被编译器原生流分析收窄，后续代码直接使用实体；不要写 `entity = entity!` 自赋值（CS1717）和 `var required = entity!` 中间变量（侵入方法体、可读性差），也不要依赖 `NotFoundException.ThrowIfNull`（包未标注 `[NotNull]`，不产生流分析收窄；若坚持使用，只能在成员访问处补 `entity!.Xxx` 断言）。
6. **Service/Controllers/ProductController.cs** — 注入 `IProductAppService`，每个 action 一行转发（块体 + `return`，不用表达式体）。无需手写 `AddScoped`（扫描注册自动完成）。

> 配置类由 DbContext 的 `ApplyConfigurationsFromAssembly(当前程序集)` 自动扫描应用；新增实体只需在 DbContext 加 `DbSet` + 写一个 `{Entity}Etc.cs` 配置类。如用 SQL 脚本迁移，在 `Service/wwwroot/MigrationSql/` 增版本脚本（详见 azrng-efcore skill）。

## 命名约定

| 类型 | 命名 | 位置 |
|---|---|---|
| 应用服务接口 | `I{Entity}AppService` | IApplication |
| 应用服务实现 | `{Entity}AppService` | Application |
| 控制器 | `{Entity}Controller` | Service/Controllers |
| 实体 | 单数 `{Entity}` | IDomain/Entities |
| 配置类 | `{Entity}Etc` | EntityFramework |
| DbContext | `{Solution}DbContext` | EntityFramework |
| 私有依赖字段 | `_{接口类型去前导 I、首字母小写}全名`：领域服务 `_trialDomainService`、应用服务 `_{域}AppService`、自定义仓储 `_{实体单数}Repository`、仓储基类 `_{实体单数}BaseRepository`、通用基础件 `_logger`/`_unitOfWork`/`_currentUser` | 各类内部 |

> **私有依赖字段禁止泛称**：`_domain` / `_service` / `_sso` / `_helper` 只说架构角色不说依赖对象，跨文件同名异指（`_domain` 可指任意 DomainService），新代码无从推断风格。字段名从类型来、取全名：`ITrialDomainService _trialDomainService`（不截尾简写 `_trialDomain`）、`ITrialAppService _trialAppService`、`IMenuRepository _menuRepository`（不复数简写 `_menus`）。存量文件已有风格时先对齐所在文件，不混用；单测手写 Fake 的私有字段不受限。

> **实体名与模块命名空间同名时必须消歧**：AppService 实现放 `HotelManagement.Application.User` 这类模块命名空间后，同文件内裸引用实体 `User` 会被解析为命名空间（CS0118）。消歧任选其一：① `using UserEntity = HotelManagement.IDomain.Entities.User;` 别名后用 `UserEntity`；② 模块名复数化（`Application.Users`），实体保持单数。推荐②，一劳永逸。

## 何时该拆/不该拆（决策速查）

只列**决策增量**——基础规则见上方「核心规则」，分页/全局包装写法见对应章节。

- **该不该新建项目？** 标准模板共 9 个项目：7 个核心分层（Core/IDomain/IApplication/Domain/Application/EntityFramework/Service）+ 2 个可选基础设施（Adapter 外部 API 封装、Storage 文件/对象存储 + 自定义仓储实现）。只有引入全新基础设施（如 Redis、消息队列、第三方 SDK）才新增独立项目（如 `Cache`/`Notification`），并保持单向依赖。多数纯 CRUD 项目初期 Domain/Adapter/Storage 可空，出现对应需求（复用操作 / 外部调用 / 文件存储）再建。
> **全新解决方案按标准清单建项，同仓库其他项目不构成豁免**：在同一仓库看到其他项目用了简化分层（如四层 Domain/Application/Infrastructure/Web）时，那只是该项目自身的现状，不是本架构的替代结构。既有项目分三态处理：① 纯增量改动——以该项目现有实现为准；② **拆分 / 重构既有项目（如单项目拆类库）——按该项目自身规则文件（如 backend-AGENTS.md）声明的分层口径执行，拆分不改变既定架构，不套用九项目清单**；③ 全新解决方案——一律按上表标准项目清单建项。
- **读取用 `Entities` 还是 `EntitiesNoTacking`？** 只读查询默认 `EntitiesNoTacking`（不带追踪、更快）；读出来还要改并回写才用 `Entities`。
- **读查询要不要包事务？** 默认**不包**。① 单语句读（含 join / 相关子查询 / GROUP BY）不需要事务——READ COMMITTED 下每条语句自带一致快照（PostgreSQL / MySQL 恒成立；SQL Server 需开启 RCSI，默认锁定读下长扫描仍可能撕裂），包事务只是白钉连接；② 需要跨语句一致的读，优先折进单语句表达（把第二批读做成 join / 子查询），其次靠写侧 CAS + 唯一约束 + 「读 → 外部调用 → 重读复检」栅栏——快照追不上"展示之后"的世界，不是权威防线；③ 事务级快照（RepeatableRead / Serializable）仅用于「多条语句结果必须互相一致、不一致会引发错误行为」的场景，隔离级别必须能说出对应不变量，说不出不包；④ NEVER 把外部调用（SSO / HTTP / 第三方）圈进读事务；事务内发布**进程内**领域事件（如 MediatR 通知）不违规，但 handler 同步执行会拉长持锁窗口，能挪到事务提交后再发就挪；NEVER 把重读栅栏的首读与复检放进同一个 RR 快照（复检会命中同一旧快照，栅栏失效——两次复检必须在两个独立事务）；⑤ 写路径默认 ReadCommitted + 唯一键/检查约束冲突翻译成业务文案，SERIALIZABLE 仅显式 SSI 需求点。
- **事务该用 `IUnitOfWork` 还是直接注入 DbContext？** 多步原子写优先用 `IUnitOfWork.CommitTransactionAsync(async () => {...})`（自动开/提交/回滚）。目标仓库已有统一事务助手（含并发冲突 → 业务异常翻译）时一律走助手，不手写 Begin/Commit、不逐处自捕 `23505`/`40001`，**也不自建私有事务包装副本**（把助手代码复制进 AppService/DomainService 改名重用、或同解决方案并存多套 `InTransactionAsync` 式包装——第二套出现，冲突翻译/超时/隔离级别口径必然漂移）。只有需要原生 SQL / `FOR UPDATE` 行锁（如并发扣库存/抢购）才让 AppService 注入 DbContext 用 `BeginTransactionAsync()` + `FromSqlInterpolated`——这是 DbContext 跨层注入的少数合理场景。
- **LINQ 之外的原生 SQL 怎么走？** 普通 JOIN、分页、固定语义查询走 `IBaseRepository` + 自定义仓储（azrng-efcore skill）；固定 SQL 的报表 / 多结果集 / 分页原生查询用 `Common.Dapper` 替代手写 Dapper / `FromSql`；查询条件、表名或 SQL 模板**运行时可配置**（元数据驱动查询）、或需要 SQL 解析/改写/权限条件注入时用 `Azrng.DynamicSqlBuilder` + `Azrng.JSqlParser`，不手写字符串拼接；手写 `FromSql` 拼接仅限行锁等单一事务原语场景（维持上一条口径）。选型细则与触发门槛见 azrng-efcore skill「自定义仓储」；均为可选项，纯 CRUD 项目不引入。
- **控制器能不能调多个 AppService？** 可以，但要警惕——若一个请求要协调多个服务完成一个事务，说明该把编排逻辑下沉到一个 AppService（用 `IUnitOfWork` 包事务），控制器只调这一个。
- **基础设施可选包速查**（均为可选项，不进「新项目骨架清单」；命中触发条件才引入，版本一律取 NuGet 最新稳定版，注册一律在 Service 组合根；签名按上方「包 API 以实际引用版本为准」核实）：

  | 需求 | 选型 | 注册与落层 | 触发门槛 |
  |---|---|---|---|
  | 分布式缓存 / 跨实例共享缓存 | `Common.Cache.Redis`（`AddRedisCacheStore(Action<RedisCacheOptions>)` 注册 `IRedisProvider`/`ICacheProvider` 单例，KeyPrefix 隔离、含发布订阅） | 业务层依赖 `ICacheProvider` 接口（`Azrng.Cache.Core`）；引入 Redis 才新建 `Cache` 项目（与「该不该新建项目」一致） | 纯单实例用框架自带 `IMemoryCache` 即可，**不引包** |
  | 对象存储落地 | `Azrng.S3Store`（`AddS3Store(连接串 \| Action<S3StoreConfig>)`，`IStore`：上传/下载落盘/预签名 URL/桶策略，兼容 AWS/MinIO/OSS/COS） | 能力接口仍按「文件上传与外部存储」节定义在 Core，`S3Store` 实现注册在组合根、细节收敛 Storage | 对象存储需求出现时默认用本包，不再手写 SDK 调用 |
  | 固定 SQL 报表 / 多结果集 / 分页原生查询 | `Common.Dapper`（`AddDapper()` 注册 `IDapperRepository`：QueryAsync/QueryPagedAsync/多结果集/ExecuteInTransactionAsync） | 实现收敛 Storage 层自定义仓储 | 实体 CRUD 仍走 `IBaseRepository`，**不因「Dapper 快」迁移既有 EF 路径** |
  | 运行时可配置动态 SQL / SQL 解析改写 | `Azrng.DynamicSqlBuilder` + `Azrng.JSqlParser`（细则见 azrng-efcore skill「自定义仓储」） | 实现落 Storage 层自定义仓储，连接池等基础设施细节收敛 Storage/组合根 | 组件体量大且独立成工程，**纯 CRUD 项目不引入** |
  | SettingConfig 配置中心保护 | `Azrng.SettingConfig.BasicAuthorization`（`AddSettingConfig(options => options.Authorization = new[] { new BasicAuthAuthorizationFilter(...) })`，多用户、密码 SHA1 哈希、可强制 SSL） | 依附 `Azrng.SettingConfig` 注册点 | 项目引入 SettingConfig 时**必须**挂认证，Dashboard 裸奔视为缺陷；未引入不涉及 |

- [依赖注入和中间件注册细节](references/startup.md)

## 常见反模式（最易踩）

| 反模式 | 正确做法 |
|---|---|
| 控制器注入 `IBaseRepository<T>` 写查询 / 写业务校验 | 查询和校验移到 AppService，控制器只一行转发 |
| 任何层（含 DomainService）列表查询手写 `CountAsync()` + `Skip().Take()` + 自定义 `{List,Total}` 类 | 用分页四件套（`ToPageListAsync` + `GetQueryPageResult<T>`） |
| 实体直接作为 API 返回值 | AppService 映射成 Core 的 DTO 再返回；实体只在 AppService↔DbContext 间流动 |
| 新功能不建接口直接写实现类 | 先 `I*AppService` 接口，控制器依赖接口 |
| 实体挂 `[Table]`/`[Column]` 特性、Etc 配置类又逐列再配一遍（两份映射簿记） | 映射只在 `{Entity}Etc.cs` 维护一处，实体类不挂映射特性 |
| 静态配置服务定位器（内层项目读 `static IConfiguration` 全局可变状态绕开 DI） | 配置经选项模式 / 组合根注入，内层只依赖自己声明的接口 |
| 管道写 `app.UseCors()` 但未注册 CORS 服务 | 先 `AddCorsByOrigins`（白名单）/ `AddAnyCors`（仅开发）注册，再 `app.UseCorsPolicy()` |

> 遇到存量项目未遵循上述约定（如用 Newtonsoft、自研 ResultFilter、`QueryableWhereIf`），按现有代码风格走、不强行改写可工作代码；新增功能才按本指南。

## 新项目骨架清单（新建解决方案时逐项核对）

骨架阶段就位、不依赖业务实体是否已存在的能力，核对时不要以「还没有业务代码」为由延后：

1. **Core.csproj 显式引用 `Azrng.Core`**：Core 项目直接声明架构允许且实际使用的基础包，不依赖 `IDomain → Common.EFCore → Azrng.Core` 的传递引用（传递可达是 Application 层的口径，见 layer-responsibilities.md）；包版本以当前解决方案还原结果为准。
2. **SQL 迁移骨架（含迁移锁）**：Service 引用 `Azrng.SqlMigration`、建 `wwwroot/MigrationSql/` 目录、`RegisterServices` 内完成 `AddSqlMigrationService(...).AddAutoMigration()` 装配（模板见 `references/layer-responsibilities.md → Program.cs 与 Startup.cs 分工`）——迁移框架属数据层骨架能力，无业务 SQL 也要接好。多副本部署默认挂迁移锁（已用 Redis 则 `AddRedisLockProvider`，无则 `AddDbLockProvider(同库连接串)`；`LockAsync` 返回 null 须 `?? throw`，等待超时显式传长如 5 分钟；用户明确单实例且不扩副本可省——细则见 azrng-efcore skill「SQL 脚本迁移」）。
3. **Startup 显式构造函数**：`Startup` 不用主构造函数，按模板写显式构造函数（与生成规则的主构造函数禁令一致，Startup 不豁免）。
4. **`showJwtToken` 默认关闭**：未配置认证时不开启（见上方 Swagger 小节）。
5. **涉及登录 / 认证时按「认证与授权（JWT）」节装配**：包选型 `Azrng.AspNetCore.Authentication.JwtBearer`、`IBearerAuthService` 发 token、`FallbackPolicy` 全局兜底授权（无认证需求的项目跳过，授权兜底策略也可先行装配——匿名端点显式 `[AllowAnonymous]` 即可）。

## 深入参考

- **各层职责详细对照 + 跨层数据流 + 完整代码示例（Startup 与 Swagger 装配模板 / 健康探针 / 文件下载 / 当前用户上下文）**：见 references/layer-responsibilities.md
- **全局返回包装细则（三件套行为细节、异常映射全表与版本口径、CORS 禁忌、AppService/控制器完整结对示例）**：装配入口层或处理返回契约时读 references/result-packing-and-exceptions.md
- **认证与授权（JWT）装配细则（包选型理由、Startup 模板、FallbackPolicy）**：设计登录 / 鉴权方案时读 references/authentication-jwt.md
- **分页标准写法 + JSON 序列化 long→string 装配**：写列表查询 / 序列化定制时读 references/paging-and-json.md
- **数据访问（仓储/工作单元/实体基类/配置类/DbContext + 分页条件扩展 API）细节**：用 azrng-efcore skill
