# 领域操作与后台任务

## 领域服务 DomainService（可复用公共操作）

当一段领域操作**会被多个 AppService 复用**，或封装**稳定的多实体领域规则/数据访问**时，不要在每个 AppService 里重复写——抽成 DomainService。典型：会话消息收发、系统配置读写、指标计算、同义词管理等“公共能力”。

**结对模式**（与 AppService 一致：接口在 `I*`、实现在无前缀项目；业务域目录统一 `{Module}Manager/`）：

| | 位置 | 命名 |
|---|---|---|
| 接口 | `IDomain/{Module}Manager/` | `I{X}DomainService` |
| 实现 | `Domain/{Module}Manager/` | `{X}DomainService : IScopedDependency, I{X}DomainService` |

**关键点**：
- DomainService **可注入 `IBaseRepository<T>` / `IUnitOfWork` 自己读写数据**（`Domain` 项目依赖 `EntityFramework`），也可注入 Adapter/缓存等——**数据访问并非 AppService 独占**。
- AppService 注入 `I{X}DomainService` 调用它，自己只做用例编排 + 实体↔DTO 映射。
- **DomainService 内的列表查询同样走分页四件套**（请求/Bo 继承 `GetPageRequest` + `WhereIfNotNullOrWhiteSpace` + `ToPageListAsync` + `GetQueryPageResult<T>`），不要手写 `LongCountAsync()` + `Skip/Take`——四件套不是 AppService 专属。
- DomainService 返回领域对象（Entity/Bo），**不碰 HTTP 与 DTO 映射**（那是 AppService 的活）；同样标 `IScopedDependency` 自动注册。
- **拆分信号**：单个 DomainService 注入仓储数量持续膨胀（如 5+ 个）或开始横跨多个子域职责（校验 + 额度 + 台账 + 通知混居一类），按职责拆成多个 DomainService；`partial` 拆文件只是给巨型类续命，不算拆职责——文件变小了，类还是那个类。

> 完整代码示例（接口/实现/AppService 调用三方结对）见 `layer-responsibilities.md → Domain 层`。

## 后台任务 Worker（BackgroundService 定时扫描 / 生命周期推进）

定时扫描、生命周期推进、到期清理这类需求按固定模式落地（完整 Worker + CAS 代码见 `layer-responsibilities.md → 后台任务（Worker）`）：

- **归属**：`BackgroundService` 实现放 `Service` 项目（`Service/HostedServices/`，命名 `{业务域}Worker.cs`），在 `Startup.RegisterServices` 里 `services.AddHostedService<XxxWorker>()` 注册；Worker 只负责调度（周期 / 延迟 / 批次），业务编排调 `IApplication` 接口（DI 在 scope 内解析 `I*AppService`），**禁止**在 Worker 里写 EF 查询与业务规则。
- **scope 粒度**：Worker 是单例、AppService / 仓储是 scoped——每个处理单元 `CreateScope()` 后解析、完成即释放；**禁止**把 scoped 服务注进 Worker 构造函数、禁止跨处理单元复用（一次失败的脏上下文会传染后续轮次）。
- **多实例幂等**：多实例部署时记录级领取 / 状态推进的最终裁决必须在数据库侧——CAS 条件更新（`UPDATE ... WHERE status = 旧值`，以影响行数判定争抢成败）、防重复领取用部分唯一索引；**禁止**靠 `lock`、`SemaphoreSlim` 或内存字典去挡另一个进程。
- **作业级互斥**：整个任务不允许跨实例并行的（报表生成、对外推送、批处理作业），用分布式锁做作业级互斥——这是该场景的正解，CAS 替代不了；但锁只降低碰撞概率不消除碰撞（双持锁失效模式与租约写法见 references 后台任务节），有外部副作用的作业锁内仍须留数据库侧幂等断言（CAS / 批次唯一键）兜底。
- **启动时序**：首轮等待让启动迁移完成（初始延迟或 `IHostedService.StartedAsync`），验证按 backend-testing「空库真实启动冒烟」。
