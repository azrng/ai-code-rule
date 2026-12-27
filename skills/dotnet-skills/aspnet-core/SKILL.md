---
name: aspnet-core
description: "开发、审查和排查 ASP.NET Core 的 Web 宿主、请求管道、端点、配置、认证授权和部署。已有应用升级时核对同版本文档。普通类库、无 Web 宿主的 Worker 和原生客户端不触发。"
---

# ASP.NET Core 请求链

1. 先找到实际启动入口、目标框架和所选应用模型。按现有 Controller、Minimal API、Blazor 或其他宿主定位端点，核对项目规则和版本，避免借局部修复更换架构。
2. 选一个真实请求，记录路由、入口条件、环境和期望响应。从注册点追到第一个改变状态码、响应体或终止后续执行的环节。区分中间件次序、分支、代理转发、端点元数据和配置覆盖。
3. 按问题查[管道、认证、配置、注入和日志示例](references/patterns.md)。发现异常时结合实际调用链核对[常见反模式](references/anti-patterns.md)。示例只说明机制，现有封装与项目约定优先。
4. 变更前界定受影响端点。修改后验证目标请求以及一条相邻路径，例如匿名与已登录、合法与无效输入、匹配与未匹配路由。记录真实状态码、响应契约和必要日志，避免暴露凭证。只审查时给出证据和验证建议。

## 官方文档入口

以下链接指向 .NET 10。按项目实际框架切换版本，再核对具体 API 和发行说明。

- [ASP.NET Core Overview](https://learn.microsoft.com/en-us/aspnet/core/?view=aspnetcore-10.0)
- [ASP.NET Core Middleware](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/middleware/?view=aspnetcore-10.0)
- [ASP.NET Core Best Practices](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/best-practices?view=aspnetcore-10.0)
- [Configuration in ASP.NET Core](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/configuration/?view=aspnetcore-10.0)
- [Authentication and Authorization](https://learn.microsoft.com/en-us/aspnet/core/security/?view=aspnetcore-10.0)
