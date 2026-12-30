---
rule_id: infra-agents
version: 1.32.0
last_updated: 2026-09-02
dependencies: [agents-root]
---

# 基础设施规则

<!-- include: shared/infra/scope.md -->

---

## 部署方式

- 默认部署方式：Docker + Docker Compose
- 部署链路要可追踪，可定位到镜像版本和配置来源

<!-- include: shared/infra/advisory-docker.md -->

---

<!-- include: shared/infra/default-ports.md -->

---

## Docker 规则

<!-- include: shared/infra/general-requirements.md -->

<!-- include: shared/infra/docker-delivery-web.md -->

<!-- include: shared/infra/local-data-safety.md -->

---

<!-- include: shared/infra/service-delivery.md -->

---

<!-- include: shared/infra/pre-commit-regression.md -->

<!-- include: shared/no-test-fallback.md -->

---
