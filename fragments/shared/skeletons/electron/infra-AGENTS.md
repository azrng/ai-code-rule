---
rule_id: infra-agents
version: 1.51.0
last_updated: 2026-09-04
dependencies: [agents-root]
---

# 基础设施规则

## 适用范围

- 作用域：环境变量、构建、签名、打包、更新与交付验证规则
- 触发场景：涉及 `electron-builder`、`electron.vite` 配置、环境变量、打包、签名、自动更新、发布链路时阅读

---

## 主动建议规则
- 发现环境变量、构建脚本、签名配置、打包链路、自动更新或发布链路存在不一致、不可复现或文档缺失时，应主动提醒
<!-- include: shared/infra/confirm-risk.md -->
- 发现可以复用现有启动脚本或发布脚本时，应优先建议复用，不新增平行部署链路
- 不确定端口占用、外部服务地址或密钥来源时，应按根 `AGENTS.md` 的查证优先级处理，禁止凭经验写死配置

---

## 默认构建与发布约束

- 优先复用现有 `electron-builder` 配置与前端构建脚本
- 桌面应用默认不需要 Docker 作为主交付链路
- 发布链路必须可追踪、可复现
- 不要把密钥、签名材料、更新私钥写入仓库
- 若宿主环境与目标平台不一致，必须明确说明目标平台（Windows / macOS / Linux）与平台限制
- 使用原生模块时，打包前必须完成与 Electron ABI 的重编译，并在产物中验证原生模块可用

---

<!-- include: shared/infra/desktop-env.md -->
- 分开管理前端构建期、Electron 主进程运行期、发布 / 签名阶段变量。

<!-- include: shared/infra/desktop-signing.md -->

---

## 构建与交付规则

### 总体要求
- 前端构建与 Electron 打包都必须可独立执行
- 前端构建：`vite build`（或 `electron.vite` 对应的渲染进程构建命令）
- Electron 打包：`electron-builder`（按目标平台生成安装包）
- 优先使用仓库已有脚本组织构建流程，避免把复杂命令散在文档正文
- 发布前至少验证一次最终运行产物

### 交付验证至少包括
- 前端构建是否成功
- `electron-builder` 打包是否成功
- 应用是否可启动
- 渲染进程到主进程的 IPC 通道是否通畅
- 核心本地能力（数据库、文件、系统对话框等）是否可用
- 若启用了自动更新或签名，对应链路是否已同步验证或明确说明未验证原因

### 提交前最小回归
- 修改环境变量、配置项或外部服务地址时：确认 `.env.example`、文档和运行方式同步更新
- 修改 `electron-builder`、`electron.vite` 配置、构建脚本、打包脚本、签名或更新配置时：至少执行一次构建与启动验证
- 修改 IPC 链路、preload 暴露面或窗口创建逻辑时：至少执行一次启动与 IPC 通道验证
<!-- include: shared/infra/desktop-path-regression.md -->

<!-- include: shared/no-test-fallback.md -->

<!-- include: shared/application/anti-patterns.md -->

---
