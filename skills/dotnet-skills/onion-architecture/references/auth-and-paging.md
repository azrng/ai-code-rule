# 登录授权与分页接口核对

## 认证与授权（JWT）

登录 / 鉴权是与全局包装、分页同级的横切约定。**设计认证方案时先读 `authentication-jwt.md`**（包选型理由、Startup 装配实测模板、FallbackPolicy 细节），不要按通用经验选裸 `Microsoft.AspNetCore.Authentication.JwtBearer` 再自写 `JwtTokenProvider`——那会绕开包内置的密钥校验、统一响应与 token 生命周期管理，产生一次设计返工。

硬约束速记：

- 认证包用 `Azrng.AspNetCore.Authentication.JwtBearer`，**禁止**裸引微软包 + 自写 token 生成器。
- 发 token 走 `IBearerAuthService`（登录用例所在 AppService 注入）；**无自动注册**，需在 Startup 手动 `services.AddScoped<IBearerAuthService, JwtBearerAuthService>()`。
- JWT 密钥 **≥32 位且 ≥8 种字符**（旧包「≥16」口径已过期，以锁定版本包内校验器实测为准）。
- 「操作者从已认证身份解析」直接用 `Azrng.Core` 的 `ICurrentUser<TSubject>`（见 `layer-responsibilities.md → 当前用户上下文`），禁止自造同名抽象。
- 「默认拒绝」用全局 `FallbackPolicy`（`RequireAuthenticatedUser`）兜底，**不靠**逐端点挂 `[Authorize]`；匿名例外（登录、健康探针）显式 `[AllowAnonymous]`。认证就绪前 Swagger `showJwtToken` 保持 `false`。

## 分页查询最佳实践

列表查询**不要手写 `CountAsync()` + `Skip().Take().ToListAsync()`**，也不要自定义 `{ List, Total }` 响应类。用框架的一套：请求继承 `GetPageRequest` + 链式条件 + `ToPageListAsync` + 返回 `GetQueryPageResult<T>`。适用面是**任何层的 IQueryable 列表查询**——AppService 直写与 DomainService 内的查询同理；DomainService 之间传分页参数的 Bo 同样继承 `GetPageRequest`（IDomain 经 Core 已依赖 Azrng.Core），不要手写 `PageIndex`/`PageSize` 字段。

### 四件套

| 角色 | 类型/API | 命名空间（using） |
|---|---|---|
| 分页请求基类（带 `PageIndex`/`PageSize`） | `GetPageRequest` | `Azrng.Core.Requests` |
| 条件筛选（值非空才 Where，替代手写 `if`） | `IQueryable<T>.WhereIfNotNullOrWhiteSpace(value, predicate)` | `Azrng.Core.Extension` |
| 一次完成 Count + 分页 | `IQueryable<T>.ToPageListAsync(GetPageRequest, RefAsync<int>)` | `Azrng.EFCore.Extensions` |
| 总数引用容器 | `RefAsync<int>` | `Azrng.Core.CommonDto` |
| 分页结果（`Rows` + `PageInfo`） | `GetQueryPageResult<T>` | `Azrng.Core.Results` |

**两个必错点**：`ToPageListAsync` 返回 `Task<List<T>>` 而非分页结果，必须再用 `new GetQueryPageResult<T>(list, new GetQueryPageResult(request, total))` 组装（`RefAsync<int>` 有到 `long` 的隐式转换）；完整标准写法（请求类 + AppService 链式查询、全部 using）见 `paging-and-json.md → 分页标准写法`。

> 分页/条件扩展 API 的完整签名（`PagedBy`、`WhereIfNotNull<T,F>`、`WhereAny` 等）见 azrng-efcore skill「分页/条件查询扩展」。
