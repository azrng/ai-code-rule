### 统一响应格式
- 所有 API 响应统一为 `ResultModel<T>` 结构，由框架三件套自动完成，业务代码不手动包装：
  - `services.AddMvcResultPackFilter("/swagger")`：成功路径自动把 action 返回值包成 `ResultModel<T>`
  - `services.AddMvcModelVerifyFilter()`：模型校验失败统一转为失败 `ResultModel`
  - `app.UseGlobalException()`：业务异常与未处理异常统一映射为失败 `ResultModel`，必须放在中间件管道最外层
- Service / AppService 成功直接返回业务对象（`Task<T>`），失败抛出 Azrng 业务异常；新代码禁止手写 `ResultModel<T>.Success / Error` 手动包装（该写法仅存量代码迁移期可容忍）
- HTTP 状态码默认按异常类型返回真实状态码（400 / 401 / 404 / 500）；`ResultModel` 的 `code` 字段承载业务码
- 包的异常统一映射破坏项目既有对外契约（状态码语义被改写、message 被吞、前端依赖 401 跳登录 / 409 携原因文案等约定失效）时，允许项目级中间件承接异常终态做同形替代：失败壳形状仍统一 `ResultModel`，保留项目既有状态码与 message 映射，并在代码注释记录偏离理由；豁免仅限异常终态中间件，业务层禁止手工包装的约束不放宽，能以 Azrng 业务异常表达的仍优先走包默认路径
