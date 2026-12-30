---
rule_id: infra-agents
version: 1.39.0
last_updated: 2026-09-02
dependencies: [agents-root]
---

# 基础设施规则

## 适用范围

- 作用域：环境变量、构建、签名、打包、更新与交付验证规则
- 触发场景：涉及 `electron-builder` 配置、`.csproj`、环境变量、打包、签名、自动更新、发布链路时阅读

---

## 主动建议规则
- 发现环境变量、构建脚本、签名配置、打包链路、自动更新或发布链路存在不一致、不可复现或文档缺失时，应主动提醒
<!-- include: shared/infra/confirm-risk.md -->
- 发现可以复用现有启动脚本、Dockerfile、Compose 或发布脚本时，应优先建议复用，不新增平行部署链路
- 不确定端口占用、外部服务地址或密钥来源时，应按根 `AGENTS.md` 的查证优先级处理，禁止凭经验写死配置

---

## 默认构建与发布约束

- 优先复用现有 `electron-builder` 配置、前端 Vite 构建脚本与 .NET `.csproj` 配置
- 桌面应用默认不需要 Docker 作为主交付链路
- 发布链路必须可追踪、可复现
- 不要把密钥、签名材料、更新私钥写入仓库
- 若宿主环境与目标平台不一致，必须明确说明目标 RID（如 `win-x64`、`linux-x64`、`osx-x64`）与平台限制

---

<!-- include: shared/infra/desktop-env.md -->
- 分开管理前端构建期、Electron 主进程运行期、.NET sidecar 运行期、发布 / 签名阶段变量。

<!-- include: shared/infra/desktop-signing.md -->

---

## 构建与交付规则

### 总体要求
- 前端构建、.NET 发布与 Electron 打包都必须可独立执行
- 前端构建：`vite build`
- .NET sidecar 发布：`dotnet publish -c Release -r <rid> --self-contained`（默认**不**加 `/p:PublishAot=true`，使用自包含部署即可）
- Electron 打包：`electron-builder`（按目标平台生成安装包）
- 优先使用仓库已有脚本组织构建流程，避免把复杂命令散在文档正文
- 发布前至少验证一次最终运行产物

### 交付验证至少包括
- 前端构建是否成功
- .NET sidecar `publish` 是否成功
- `electron-builder` 打包是否成功
- 应用是否可启动
- Electron 主进程是否能成功拉起 .NET 子进程（IPC 通道是否通畅）
- 核心本地能力是否可用
- 若启用了数据库、更新或签名，对应链路是否已同步验证或明确说明未验证原因

### 提交前最小回归
- 修改环境变量、配置项或连接串时：确认 `.env.example`、文档和运行方式同步更新
- 修改 `electron-builder` 配置、构建脚本、打包脚本、签名或更新配置时：至少执行一次构建与启动验证
- 修改 .NET `.csproj`、发布参数、子进程启动或 IPC 链路时：至少执行一次 .NET 编译与 IPC 链路验证
<!-- include: shared/infra/desktop-path-regression.md -->

<!-- include: shared/no-test-fallback.md -->

<!-- include: shared/application/anti-patterns.md -->

---
