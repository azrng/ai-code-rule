---
rule_id: infra-agents
version: 1.29.0
last_updated: 2026-09-01
dependencies: [agents-root]
---

# 基础设施规则

## 适用范围

- 作用域：环境变量、构建、签名、打包、更新与交付验证规则
- 触发场景：涉及 `tauri.conf.json`、环境变量、打包、签名、自动更新、发布链路时阅读

---

## 主动建议规则
- 发现环境变量、构建脚本、签名配置、打包链路、自动更新或发布链路存在不一致、不可复现或文档缺失时，应主动提醒
- 发现可以复用现有构建脚本、签名配置、Tauri 配置、环境变量命名或发布脚本时，应优先建议复用，不新增平行发布链路
- 不确定端口占用、外部服务地址、密钥来源、签名密钥或运行命令时，应按根 `AGENTS.md` 的查证优先级处理，禁止凭经验写死配置
<!-- include: shared/infra/confirm-risk.md -->

---

## 默认构建与发布约束

- 优先复用现有 `tauri.conf.json`、前端构建脚本与 Rust profile 配置
- 桌面应用默认不需要 Docker 作为主交付链路
- 发布链路必须可追踪、可复现
- 不要把密钥、签名材料、更新私钥写入仓库
- 若宿主环境与目标平台不一致，必须明确说明交叉编译或目标平台限制

---

<!-- include: shared/infra/desktop-env.md -->
- 分开管理前端构建期、Tauri / Rust 运行期、发布 / 签名阶段变量。

<!-- include: shared/infra/desktop-signing.md -->

---

## 构建与交付规则

### 总体要求
- 前端构建与 Tauri 构建都必须可独立执行
- 优先使用仓库已有脚本组织构建流程，避免把复杂命令散在文档正文
- 发布前至少验证一次最终运行产物

### 交付验证至少包括
- 前端构建是否成功
- Rust / Tauri 编译是否成功
- 应用是否可启动
- 核心本地能力是否可用
- 若启用了数据库、更新或签名，对应链路是否已同步验证或明确说明未验证原因

### 提交前最小回归
- 修改环境变量、配置项或连接串时：确认 `.env.example`、文档和运行方式同步更新
- 修改 `tauri.conf.json`、构建脚本、打包脚本、签名或更新配置时：至少执行一次构建与启动验证
<!-- include: shared/infra/desktop-path-regression.md -->

<!-- include: shared/no-test-fallback.md -->

<!-- include: shared/application/anti-patterns.md -->

---
