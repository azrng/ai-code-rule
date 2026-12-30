### 后端测试
- 单测用 xUnit，隔离依赖优先手写 Fake，确需动态替身再引 Moq。Controller 验状态码、响应结构和参数校验，Service 隔离依赖验业务分支。
- Repository 用 In-Memory 或 Testcontainers。涉及 PostgreSQL 时间、JSON 映射或 SQL 方言，优先 Testcontainers 连真实库。
- 集成测试用 WebApplicationFactory 跑完整请求管道。Hub、后台回调等无单测设施的入口用集成 / E2E 直调真实协议，不新增 mock、测试设施或包。
- 新增测试或源工程须同提交登记进 `*.slnx` / `*.sln`。按解决方案逐项核对 `dotnet test` 工程结果，缺行查漏登。
- 启动迁移与后台服务有时序依赖时，任务延后到 `IHostedLifecycleService.StartedAsync`。用首次空库真实启动 smoke 和日志确认迁移先行，构建或 EF InMemory 不能替代。
