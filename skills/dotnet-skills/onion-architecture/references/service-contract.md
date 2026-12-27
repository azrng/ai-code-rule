# 返回契约、异常边界与接口装配

## 全局返回包装（三件套，缺一不可）

统一对外结果契约：所有 action 返回值最终都是 `{ isSuccess, isFailure, code, message, data, errors }` 形态的 `ResultModel`，但**业务代码不手动包装**——**成功路径靠过滤器，失败路径靠异常中间件**，两者必须都装配，否则失败抛异常会变成裸 500。

| 件 | 注册 | 负责路径 |
|---|---|---|
| 返回值包装过滤器 `CustomResultPackFilter` | `services.AddMvcResultPackFilter("/swagger")` | 成功路径：非 `IResultModel` 返回值自动包成 `ResultModel<T>`；已是 `IResultModel` 不重复包装；`[NoWrapper]` 特性或忽略前缀跳过 |
| 模型校验过滤器 `ModelVerifyFilter` | `services.AddMvcModelVerifyFilter()` | 模型校验失败 → `ResultModel(false,"参数格式不正确","400", errors)` |
| 全局异常中间件 `CustomExceptionMiddleware` | `app.UseGlobalException()` | 业务异常 / 未处理异常 → 按类型映射成失败结果 |

Service 项目用与 `Program.cs` 平级的 `Startup.cs` 装配三件套（`Program.cs` 只负责创建宿主；`Startup` 显式构造函数，禁主构造函数，见「新项目骨架清单」）。**最常见的坑**：只注册了 `AddMvcResultPackFilter` 却忘了 `app.UseGlobalException()`——业务失败会返回裸 HTTP 500。

**业务异常速查**（`Azrng.Core.Exceptions`，默认按真实 HTTP 状态码返回；`CommonMvcConfig.UseHttpStateCode = false` 可统一 200）：参数/业务校验失败 `ParameterException`（400）、业务规则 `LogicBusinessException`（400）、资源不存在 `NotFoundException`（404）、未认证 `UnauthorizedException`（401）、无权限 `ForbiddenException`（403）。**ErrorCode 有版本差异**（Azrng.Core ≥ 2.0.0 才与状态码对齐；存量锁 `Common.EFCore` 1.7.x 时传递的旧版 `LogicBusinessException` code 为 `"500"`、`ForbiddenException` 无参构造为 `"401"`）——完整映射表、版本口径与前端判错约定（只判 `isSuccess`，不判 `code`）见 `result-packing-and-exceptions.md → 业务异常 → 结果映射`。

> **包 API 以实际引用版本为准**：新增包默认取 NuGet 最新稳定版，注入签名 / 参数单位 / 自动注册范围直接查包文档站分包页 <https://azrng.github.io/nuget-packages/>（`llms.txt` 索引 → `packages/<程序集名>.md`，含全部重载、默认行为速查表与版本更新记录）；存量项目锁定的版本与分包页不同时，回退该版本 nupkg 解包 / 源码 tag / 反射。本文档口径可能滞后于包版本（已核实的易错事实清单见 `result-packing-and-exceptions.md`）。

### AppService / 控制器写法（全局包装模式）

接口返回裸 `Task<T>`（不出现 `IResultModel`）；实现成功直接 `return`、失败 `throw` 业务异常；控制器一行转发（块体 + `return`，不用表达式体，不写 `Ok()` / `ResultModel`）：

```csharp
public async Task<OrderDto> GetAsync(long id)
{
    var order = await _repository.EntitiesNoTacking.FirstOrDefaultAsync(x => x.Id == id);
    if (order is null)
        throw new NotFoundException("订单不存在");        // 资源不存在 → 404
    return new OrderDto { /* 直接用 order 映射，is null 检查原生收窄可空流分析 */ };
}

[HttpGet("{id}")]
public Task<OrderDto> Get(long id)
{
    return _orderAppService.GetAsync(id);                // 控制器一行转发
}
```

完整结对示例（接口/实现/控制器三方）见 `result-packing-and-exceptions.md → AppService / 控制器写法`。历史写法 `Task<IResultModel<T>>` 手动 `Success/Error` 迁移期可共存（过滤器不重复包装），新代码不再使用。

### 其他入口层装配（细则见 references）

- **CORS**：优先用包内置扩展——开发 `services.AddAnyCors()`、生产 `services.AddCorsByOrigins(白名单)`，管道 `app.UseCorsPolicy()` 放在认证之前；禁忌与版本提示见 `result-packing-and-exceptions.md → CORS 跨域装配`。
- **Swagger**：`services.AddDefaultSwaggerGen(title: ...)`（Azrng.Swashbuckle，禁止直接引 Swashbuckle.AspNetCore）；`showJwtToken` 默认 `false`，仅认证方案就绪后传 `true`；行为细节见 `layer-responsibilities.md → Swagger 与静态文件装配`。
- **健康探针**：`HealthController`（`alive`/`ready`）必须 `[NoWrapper]` 返回裸 JSON，`alive` 不依赖外部服务；模板见 `layer-responsibilities.md → 默认健康检查控制器`。
- **文件下载/原始响应**：`return File(...)` 过滤器自动跳过；其它原始 `IActionResult` 显式加 `[NoWrapper]`（`Azrng.AspNetCore.Core.Filter`）。
