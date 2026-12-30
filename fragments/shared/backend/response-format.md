### 统一响应格式
- API 统一返回 `ResultModel<T>`。注册 `services.AddMvcResultPackFilter("/swagger")` 包装成功值、`services.AddMvcModelVerifyFilter()` 处理校验失败，管道最外层 `app.UseGlobalException()` 映射业务与未处理异常。
- Service / AppService 成功返回业务对象（`Task<T>`），失败抛 Azrng 业务异常。禁止手写 `ResultModel<T>.Success / Error`，仅容忍迁移期存量写法。
- HTTP 按异常返回真实状态码（400 / 401 / 404 / 500），`code` 放业务码。仅当包映射破坏既有契约且业务异常无法表达时，可用项目级异常终态中间件替换，须保持 `ResultModel`、原状态码和 message 映射并注释原因。业务层仍不得包装。
