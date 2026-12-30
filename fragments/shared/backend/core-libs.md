### 核心库
<!-- include: shared/common/azrng-package-docs.md -->
- `Azrng.Core` 提供实体基类、扩展、工具、结果与异常，`Azrng.Core.Json` 基于 `System.Text.Json`，`Azrng.AspNetCore.Core` 负责统一响应、模型校验与异常中间件。
- SQL 迁移用 `Azrng.SqlMigration`，Redis 用 `Common.Cache.Redis`（`StackExchange.Redis`），Swagger 和内存缓存按需遵循专项规则。
- 有外部 HTTP 调用才引入 `Common.HttpClients`（`IHttpHelper`，新增用 NuGet 最新稳定版，存量沿用锁定的 4.x），宿主组合根须显式注册 `AddHttpClientService`。禁止按调用重复封装。
- 默认仅需包未暴露的底层控制时用原生 `HttpClient` / `IHttpClientFactory`。存量从未引包且全用原生时，同类调用沿用原生，须共享实例并设超时。两者并存时遵循仓库主流做法，同一服务不得混用。
- `IHttpHelper` 默认对 5xx、408、超时重试（`MaxRetryAttempts=3`）。非幂等请求（换发 token、委托授权、扣款等）必须在调用点传 `HttpSendOptions { EnableRetry = false }`（4.2.0+），或单独注册命名客户端设 `MaxRetryAttempts = 0`。
