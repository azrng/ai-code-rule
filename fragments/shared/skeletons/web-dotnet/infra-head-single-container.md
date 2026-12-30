---
rule_id: infra-agents
version: 1.38.0
last_updated: 2026-09-02
dependencies: [agents-root]
---

# 基础设施规则

<!-- include: shared/infra/scope.md -->

---

<!-- include: shared/infra/advisory-docker.md -->

---

## 技术栈

### 部署
- Docker + Docker Compose（应用为合并单容器：仓库级单多阶段 Dockerfile，前端构建产物并入后端镜像，同进程同端口供静态与 API）
- 数据库：PostgreSQL（基线默认；存量项目以仓库现有 Provider 为准，不改写既有连接）

---
