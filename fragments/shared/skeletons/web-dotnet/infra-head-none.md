---
rule_id: infra-agents
version: 1.38.0
last_updated: 2026-09-02
dependencies: [agents-root]
---

# 基础设施规则

## 适用范围
涉及端口、环境变量、启动、构建打包、主机部署或交付验证时阅读。

---

## 主动建议规则
- 环境变量、端口、构建打包脚本、CI/CD 或发布链路不一致、不可复现或缺文档时主动提醒。
- 优先建议复用启动和发布脚本，不建平行部署链路。
<!-- include: shared/infra/verify-and-confirm.md -->

---

## 技术栈

### 部署
- 采用主机进程部署。对于 .NET 项目可将 `dotnet publish` 产物交给 systemd 或 IIS，Python 项目构建后可用 uvicorn / gunicorn。
- 数据库：PostgreSQL（基线默认；存量项目以仓库现有 Provider 为准，不改写既有连接）

---
