# 上传、对象存储与外部适配器

## 文件上传与外部存储

应用层和领域契约层不接受 `IFormFile`、`HttpContext` 等 ASP.NET 类型。文件上传时，在 `IApplication/{业务域}Manager/Dto/` 定义只包含业务数据的 Command（例如 `FileName`、`Size`、`Stream`；仅本业务域使用，不放 `Core/Models`），由 Controller 把 `IFormFile` 适配后再调用 AppService。

存储能力接口定义在 `Core`（例如 `Core/Storage/IMaterialStorage.cs`；接口放 Core 后 Application / Domain 通过 Core 中的接口使用存储能力），本地磁盘或对象存储实现放在 `Storage` 项目。Service 组合根负责注册实现；禁止 Controller 绕过业务层直接调用存储实现。对象存储落地默认用生态既有包 `Azrng.S3Store`（选型与触发门槛见「何时该拆/不该拆」之「基础设施可选包速查」），不要手写 S3 SDK 调用。

```csharp
// 文件：IApplication/MaterialManager/Dto/MaterialUploadCommand.cs —— 仅 Material 业务域使用，非跨域通用，不放 Core/Models
public class MaterialUploadCommand
{
    public string FileName { get; set; } = string.Empty;
    public long Size { get; set; }
    public Stream Content { get; set; } = Stream.Null;
}

// 文件：Service/Controllers/MaterialController.cs
[HttpPost("upload")]
public Task<MaterialDto> Upload(IFormFile file)
{
    return _materialAppService.UploadAsync(new MaterialUploadCommand
    {
        FileName = file.FileName,
        Size = file.Length,
        Content = file.OpenReadStream()
    });
}
```

> **判断门槛**：操作只被**一个 AppService 用、不会复用**时，直接写在那个 AppService 里即可，不必提前抽 DomainService（避免过度设计）。复用真正出现、或领域规则变复杂时再下沉——`ISystemConfigDomainService` 就是后来被 5+ 个 AppService 共用才抽出来的。

## 外部适配器 Adapter（封装第三方/外部系统调用）

调用**外部系统**（第三方 API、其他微服务、SDK、外部协议）时，用 Adapter 层封装——把 HTTP/协议细节屏蔽在 Adapter 内，对内暴露领域语义方法，让 AppService/DomainService 依赖**接口**而非具体 HttpClient。

### 两层结构（复杂外部调用推荐）

| 层 | 接口位置 | 实现位置 | 数据对象 | 职责 |
|---|---|---|---|---|
| 领域适配器 `I{X}Adapter` | `IDomain/Adapter/` | `Adapter/Services/` | **Bo**（`IDomain/Adapter/Bo/{外部系统}/`） | 对外领域语义方法、Bo↔Ho 转换 |
| HTTP 客户端包装 `I{X}HttpClient` / `{X}HttpClient`（可选） | `Adapter/HttpClients/` | `Adapter/HttpClients/` | **Ho**（`Adapter/Ho/{外部系统}/`） | 注入 `IHttpHelper`，负责真实 HTTP 调用；简单场景可省略 |

### 关键点

- **接口放 IDomain/Adapter/（不放 Core）**：这样 AppService/DomainService 只依赖 IDomain 就能用 Adapter，而 HttpClient/SDK 等**实现细节留在 Adapter 项目**，依赖方向正确（外层 Adapter 实现内层 IDomain 接口；IDomain 不依赖 Adapter）。`Adapter.csproj` 的项目引用只依赖 `IDomain`，外部 HTTP 所需 NuGet 包按需引用在 Adapter。
- **Bo vs Ho**：`Bo`（业务对象，接口签名用）在 `IDomain/Adapter/Bo/{外部系统}/`；`Ho`（HTTP 传输对象）在 `Adapter/Ho/{外部系统}/`。Adapter 实现里做 Bo↔Ho 转换——外部协议/字段变了只改 Adapter，不波及业务层。**红线：Ho 不得离开 Adapter 项目**——`I{X}Adapter` 接口签名与 Adapter 对外返回值一律用 Bo，Ho 出现在 Adapter 之外（IDomain / Domain / Application 引用 `Adapter/Ho/` 类型）即依赖方向违规，协议变更就会波及业务层。
- **HTTP 默认走 `IHttpHelper`**（`Common.HttpClients`）：不为单次调用包装 HttpClient，命名客户端、超时、重试等客户端策略在 Service 组合根配置（`AddHttpClientService` / `IHttpHelperFactory`）；只有需要包未暴露的底层控制时才在 Adapter 内使用原生 `HttpClient` / `IHttpClientFactory`，HTTP 细节不向业务层暴露。

> 完整代码示例与 `IHttpHelper` 用法细则（`IHttpResult` 处理、`SendAsync`、版本核对）见 `layer-responsibilities.md → Adapter 层`。

> **判断门槛**：调用**本系统数据库** → AppService/DomainService 直接注入 `IBaseRepository`；调用**外部系统** → 走 Adapter（接口 `I{X}Adapter` 在 IDomain，实现+HttpClient 在 Adapter），业务层只依赖接口。简单外部调用可只用 `Adapter/Services/{X}Adapter.cs` 一层，复杂或需要独立测试边界时再拆 `Adapter/HttpClients/`。
