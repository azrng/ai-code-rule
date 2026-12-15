---
name: dotnet-library
description: "Guide for simple folder-based layering inside a single-project .NET class library (NuGet package): contract vs implementation separation (public API surface in Abstractions, internal implementations, InternalsVisibleTo for tests), one-way folder dependencies maintained by convention without project references, Azrng ecosystem conventions (typed exceptions, {核心词}Options with IValidateOptions startup validation, Add{能力} DI extension with TryAdd, Task/Task<T> with CancellationToken), and the evolution ladder (flat layout → folder layering → interface/implementation package split → multi-project onion). Use when creating or restructuring a class library package, deciding which folder a class belongs in, keeping the public API clean of implementation types, judging when a single package should split into multiple projects, or wiring DI registration extensions. Keywords: 类库分层, 单类库, 单项目分层, 包内分层, 公开面, 契约层, Abstractions, internal, InternalsVisibleTo, Options, IValidateOptions, DI 扩展方法, Add{能力}, TryAdd, 拆包, 接口包, 实现包, 演进阶梯, package layering, public API surface, folder structure, single project."
---

# .NET 单类库简单分层指南

指导单个类库工程（单 csproj、无宿主、通常作为 NuGet 包发布）内部用文件夹做简单分层：契约 / 实现分离、依赖单向靠约定维持、公开面收口，以及何时不需要分层、何时升级拆多项目。与配套面分工：**多包仓库的包间组织、公开 API 契约、逐包测试归项目规则文件（backend-AGENTS.md）**；**中大型解决方案的多项目洋葱分层归 onion-architecture skill**；**本文件只管「一个包内部怎么摆」**。

## 适用与不适用

**适用**：
- 新建类库 / 包工程时起目录骨架
- 包内文件变多、核心逻辑与外部封装开始混杂时的整理
- 判断一个类该落在包内哪个文件夹

**不适用**（先转对的地方，别用本文件硬套）：
- 多包仓库的包间组织、slnx 登记、版本纪律 → 项目规则文件 backend-AGENTS.md「包仓库组织」
- 中大型服务端解决方案的多项目分层 → onion-architecture skill
- 示例宿主的目录与写法 → 项目规则文件「示例宿主规则」（宿主只做消费演示，不套分层模板）
- 宿主应用的单项目分层（有 Controllers / Program.cs） → dotnet-core-single 模板口径

## 分层全景

单类库只有一条真正重要的边界：**契约（消费方看到的）与实现（自己写的）**。分层围绕它展开，依赖**由外向内**，契约层是被依赖的内核：

```text
                外层（依赖内层）
┌─────────────────────────────────────────────┐
│ Extensions/（DI 注册入口，public）              │
│   把 internal 实现绑到公开接口上                 │
├─────────────────────────────────────────────┤
│ {能力}/（核心实现，internal）                   │
│ Infrastructure/（外部封装，internal，按需）      │
├─────────────────────────────────────────────┤
│ 内核（被依赖）                                  │
│ Abstractions/（公开契约：接口、DTO、Options、异常）│
└─────────────────────────────────────────────┘
```

- `Abstractions/` 加 `Extensions/` 是对外唯一公开面：消费方只依赖这里的类型与注册入口
- 实现类一律 `internal`；契约层出现任何实现目录的类型即违规
- 单 csproj 没有项目引用做编译期隔离，依赖方向完全靠约定维持（见核心规则 2）

### 推荐目录结构

若仓库 / 包内尚未形成稳定结构，可优先参考以下组织方式；若已有实现，以现状为准，不强制迁移。

```text
src/YourPackage/
├── Abstractions/               # 公开契约：公开接口、DTO、{核心词}Options、公开异常类型（public）
│   ├── I{能力}.cs
│   ├── Dto/
│   └── {核心词}Options.cs
├── {能力}/                      # 核心实现（internal）：能力的主要逻辑，按能力 / 业务域命名
├── Infrastructure/             # 外部封装（internal，按需）：HTTP / 文件 / 存储 / 第三方 SDK 细节
├── Extensions/                 # Add{能力}ServiceCollectionExtensions（public）
└── YourPackage.csproj
```

### 文件夹职责与命名

| 文件夹 | 放什么 | 可见性 | 可引用 |
|---|---|---|---|
| `Abstractions/` | 公开接口 `I{能力}`、DTO、`{核心词}Options`、公开异常类型 | public | 仅基础 NuGet 包，**零实现引用** |
| `{能力}/` | 核心实现：能力的主要逻辑、领域规则 | internal | `Abstractions/`、`Infrastructure/` |
| `Infrastructure/` | 外部系统封装：HTTP 客户端包装、文件 / 对象存储、第三方 SDK 细节（按需出现） | internal | `Abstractions/`（对外能力接口的定义仍在契约层） |
| `Extensions/` | DI 注册扩展方法与启动期装配 | public | 包内全部（组合入口） |

类落点速查：消费方要 new / 注入的 → `Abstractions/` 或 `Extensions/`；干活逻辑 → `{能力}/`；碰网络磁盘第三方 → `Infrastructure/`。

### 与多项目模板的映射（拆分时可平滑迁移）

文件夹与 dotnet-core-single / 多项目洋葱各层一一对应，包膨胀决定拆多项目时按表迁移，不推翻重来：

| 单包文件夹 | dotnet-core-single | 多项目洋葱（dotnetLayered） |
|---|---|---|
| `Abstractions/` | `Application/{业务域}/`（接口 + Dto） | IApplication（+ Core 的跨业务域通用类型） |
| `{能力}/` | `Domain/{业务域}/`、`Application/{业务域}/` | Domain / Application |
| `Infrastructure/` | `Infrastructure/`（Data / Adapters / Storage） | EntityFramework / Storage / Adapter |
| `Extensions/` | `Extensions/` + 组合根装配 | Service（Startup 注册职责） |

## 核心规则（AI 必读）

1. **公开面收口**：公开类型只出现在 `Abstractions/` 与 `Extensions/`；实现类一律 `internal`。公开 API 不泄漏内部实现类型、数据库实体或宿主环境假设（如 `HttpContext`）——需要环境信息走显式参数或自有抽象（与项目规则文件「公开面纪律」一致）。
2. **依赖单向**：契约目录零实现引用；`Infrastructure/` 的封装细节不进 `{能力}/` 的公开签名。每次新增或移动类时自查引用方向；出现文件夹间循环引用立即整理——单 csproj 里「能编译」不是方向正确的证据，编译器帮不了你。
3. **按需分层，不为架构仪式感建空文件夹**：文件约 15 个以内且职责单一时按类型平铺即可，`Infrastructure/` 只在外部封装真实出现时才建；文件夹随需求生长，不预建。
4. **一个能力一个注册入口**：`Add{能力}` 扩展方法放 `Extensions/{能力}ServiceCollectionExtensions`，内部注册优先 `TryAdd` 系列防重复；包不隐式注册服务——调用方显式调用扩展方法才算注册，编译通过不代表运行时可注入（与项目规则文件「公开 API 设计规范」一致）。

测试需要访问内部类型时用 `InternalsVisibleTo` 指向对应测试工程，不为测试放宽公开面：

```xml
<!-- YourPackage.csproj：测试工程访问 internal 类型 -->
<ItemGroup>
  <InternalsVisibleTo Include="YourPackage.Test" />
</ItemGroup>
```

多目标含老框架（如 netstandard2.0）时该 MSBuild 项不可用，改程序集特性 `[assembly: InternalsVisibleTo("YourPackage.Test")]`。

## Azrng 生态口径

包的行为约定与 Azrng 基础包对齐，避免消费方在生态内遇到两套写法：

- **异常**：包内业务失败优先抛类型化异常——复用 Azrng.Core 异常体系（如 `LogicBusinessException` / `ParameterException`），或包内定义公开异常类型放 `Abstractions/`；禁止吞异常或返回 `default` 掩盖失败。
- **Options**：配置统一 `{核心词}Options` 命名（放 `Abstractions/`）、属性带中文 XML 注释与缺省值；启动期校验用 `IValidateOptions<T>` 或等价 Validator——配置错误在注册期暴露且错误信息可操作（说清缺什么、期望格式）。
- **异步**：公开 API 一律 `Task` / `Task<T>`（或确有理由的 `ValueTask`），不暴露同步阻塞版本；耗时公开 API 暴露 `CancellationToken` 参数并真实传递给底层调用。
- **XML 注释**：公开类型与公开成员必须有 `<summary>`（IntelliSense 与文档站唯一来源）；接口已注释时实现不重复注释，也不加 `/// <inheritdoc />`；`GenerateDocumentationFile` 保持开启。

DI 注册入口的最小形态：

```csharp
// Extensions/CacheServiceCollectionExtensions.cs —— 一个能力一个注册入口
public static class CacheServiceCollectionExtensions
{
    public static IServiceCollection AddCache(
        this IServiceCollection services,
        Action<CacheOptions> configure)
    {
        services.TryAddSingleton<ICacheProvider, MemoryCacheProvider>(); // internal 实现绑公开接口
        services.Configure(configure);
        return services;
    }
}
```

## 演进阶梯（何时升级）

| 阶段 | 触发信号 | 动作 |
|---|---|---|
| 平铺 | 文件约 15 个以内、单一能力 | 根命名空间按类型平铺，不建架构文件夹 |
| 目录分层 | 文件变多、核心逻辑与外部封装混杂 | 按本文「推荐目录结构」分层 |
| 拆「接口包 + 实现包」 | 消费方需要只依赖契约编译；出现第二种实现或换实现需求 | 拆两个 csproj——**以仓库既有先例为准**，包内分层不构成拆包依据 |
| 多项目洋葱 | 多宿主消费、需要编译期强制依赖方向、团队并行开发频繁冲突 | 见 onion-architecture skill（九项目清单） |

> **拆分不改变既定架构**：既有包以现状为准；单包拆多项目按项目规则文件声明的口径执行，不套用洋葱九项目清单（与 onion-architecture skill「何时该拆/不该拆」红线一致）。每个阶段都先出现真实信号再动，不为演进而演进。

## 常见反模式

| 反模式 | 正确做法 |
|---|---|
| 实现类 `public` 暴露给消费方 | `internal` + `InternalsVisibleTo` 指向对应测试工程 |
| `Abstractions/` 引用 `Infrastructure/`、`{能力}/` 的类型 | 契约零实现依赖；需要的能力接口定义在契约层，实现放实现目录 |
| 为测试把 `internal` 提成 `public` | `InternalsVisibleTo`，不为测试放宽公开面 |
| 包建满全部文件夹但一半为空 | 按需分层：小包平铺，`Infrastructure/` 出现外部封装才建 |
| 一个能力的注册散在多个扩展方法 | 一个能力一个注册入口（`Add{能力}`） |
| 公开签名暴露 `HttpContext` / 文件路径 / 时钟等环境假设 | 显式参数或自有抽象（`Abstractions/` 里定义） |

## 深入参考

- 包仓库组织、公开 API 契约、逐包测试、示例宿主：项目规则文件 backend-AGENTS.md（本技能的强制红线见其「包内分层红线」小节）
- 多项目洋葱分层（九项目、AppService / DomainService、横切约定）：onion-architecture skill
- EF Core 数据访问（仓储、实体基类、配置类、SQL 迁移）：azrng-efcore skill
