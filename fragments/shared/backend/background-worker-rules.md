#### 后台任务（Worker）基线

- 进程内 Worker（含定时扫描、生命周期循环）放宿主 / Service 层，仅调度触发、节奏与重试。业务必须走应用层服务接口（洋葱架构用 `IApplication`），禁止直接查 EF / 数据库或写业务规则。
- 单例 Worker 每个处理单元（每轮或每条）必须用 `IServiceScopeFactory.CreateScope()` 建独立 scope，用完立即释放，禁止长期持有或跨单元复用。
- 可能多实例时，领取、状态推进与副作用写入必须由数据库裁决（CAS、唯一键、`FOR UPDATE SKIP LOCKED`），按影响行数或唯一键冲突显式判定成败。禁止靠进程内锁或内存状态互斥。
- 整次作业不能并行时建议加 Redis / 数据库分布式锁。有外部副作用仍须在锁内用 CAS 或批次唯一键保证幂等。
- 依赖迁移表的首次扫描必须等迁移完成（初始等待或 `IHostedLifecycleService.StartedAsync`），按后端测试做空库真实启动验证，不假定执行顺序。
