# 依赖注入和中间件注册细节

## 依赖注入与中间件装配（Startup）

AppService 用**约定式自动扫描注册**：实现类实现 `Azrng.Core.DependencyInjection.IScopedDependency`（或 `ITransientDependency`/`ISingletonDependency`），再调一次 `RegisterBusinessServices` 扫描程序集，按生命周期接口自动注册。将所有服务注册放入 `Startup.RegisterServices(IServiceCollection)`，将所有中间件放入 `Startup.SetupMiddlewares(WebApplication)`；完整模板见 `layer-responsibilities.md → Program.cs 与 Startup.cs 分工`。

```csharp
builder.Services.AddEntityFramework<AppDbContext>(o =>
{
    o.ConnectionString = builder.Configuration.GetConnectionString("DefaultConnection")!;
    o.Schema = "public";
});

// 扫描匹配程序集，把实现 IScope/Transient/SingletonDependency 的类自动注册
builder.Services.RegisterBusinessServices("App.*.dll");
```

AppService 实现类标接口即可被扫到（无需手写 `AddScoped`）：
```csharp
using Azrng.Core.DependencyInjection;

public class ProductAppService : IScopedDependency, IProductAppService  // ← IScopedDependency 触发自动注册
{ /* ... */ }
```

> 早期代码里逐个 `AddScoped<IXxx, Xxx>()` 的写法仍在（迁移过渡期），新代码用 `IScopedDependency` + 扫描注册，避免漏注册。控制器由 `AddControllers()` 自动发现，无需注册。
> **Service.csproj 需引用的包**：`Azrng.AspNetCore.Core`（三件套 + `RegisterBusinessServices`）、对应的 `Common.EFCore.*` provider 包（如 `Common.EFCore.PostgresSql`）、`Azrng.SqlMigration`（SQL 迁移——接库即装，属骨架必装项，不因「暂无业务实体」延后，见下方「新项目骨架清单」）/ `Azrng.Swashbuckle`（Swagger）/ `Azrng.AspNetCore.Authentication.JwtBearer`（JWT，用法与装配见「认证与授权（JWT）」）/ `Azrng.Core.Json`（`ConfigureDefaultJson` + `IJsonSerializer`）/ `DotNetEnv`（仅本地 `.env` 开发配置）。如果代码直接写 `new NpgsqlConnection(...)`，Service 还应显式引用 `Npgsql`；不要依赖 provider 的传递引用。包的注入签名 / 参数单位 / 自动注册范围按实际引用版本查包文档站分包页核实（新增包默认取最新稳定版，见上方「包 API 以实际引用版本为准」）。
