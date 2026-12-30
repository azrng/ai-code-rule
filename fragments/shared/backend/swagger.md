### Swagger 规范
- 用 `Azrng.Swashbuckle`，禁止直接引用 `Swashbuckle.AspNetCore`。新增取最新稳定版，注册和中间件签名查[分包页](https://azrng.github.io/nuget-packages/packages/Azrng.Swashbuckle.md)，锁定版本不符时查该版包或源码。
- `services.AddDefaultSwaggerGen(title: "项目名称", showJwtToken: ...)` 默认 false，仅注册 JWT 认证并配置授权策略后才可传 true。启用 `app.UseDefaultSwagger(onlyDevelopmentEnabled: true)`。
- 必须设 `<GenerateDocumentationFile>true</GenerateDocumentationFile>`，Controller 和公开方法加中文 XML 注释供 Swagger 展示，AppService / DomainService 方法按代码注释规范执行。
- 须通过 Swagger UI 独立验证接口请求与响应结构。
