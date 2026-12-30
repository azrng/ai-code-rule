### 请求规则
- 禁止组件直注 `HttpClient`。在 `src/app/core/api/` 或业务域数据服务按域分文件，函数用 `getXxx` / `createXxx` / `updateXxx` / `deleteXxx`，业务常量不散落页面。
- API 地址仅配在 `src/environments/environment.ts`，环境差异用 `fileReplacements` 注入 `environment.<env>.ts`，客户端配置禁放密钥。
- `provideHttpClient(withInterceptors([...]))` 统一处理 token、错误与超时，调用方仅处理业务错误。响应包装类型和解包函数仅在共享模型目录声明一次。
