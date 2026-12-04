---
rule_id: infra-agents
version: 1.31.0
last_updated: 2026-09-02
dependencies: [agents-root, ai-agents]
---

# 基础设施规则

> 本规则：数据库 **SQLite 默认、PostgreSQL 可选**；Redis 不默认；含 **模型相关环境变量**（密钥、Base URL、模型名）。理念：第一版本地零依赖即可跑通，按需升级。

## 适用范围

- 作用域：端口、环境变量、模型密钥、Docker、构建发布与交付验证规则
- 触发场景：涉及 Docker、端口、环境变量、模型对接配置、启动方式、构建打包、部署链路时阅读

---

## 技术选择原则
第一版优先保证本地零依赖可跑通；生产级基础设施（PostgreSQL、Redis、对象存储等）按需引入，不在 MVP 强加。

---

<!-- include: shared/infra/advisory-docker.md -->
- 发现环境变量、模型密钥、端口、Docker 配置、构建脚本、部署脚本或发布链路存在不一致、不可复现或文档缺失时，应主动提醒（含模型对接配置）
- 发现模型密钥、Base URL 硬编码在源码或下发前端时，必须提醒迁移到环境变量
## 技术栈
