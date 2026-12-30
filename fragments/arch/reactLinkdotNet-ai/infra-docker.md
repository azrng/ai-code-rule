## Docker 规则

<!-- include: shared/infra/general-requirements.md -->
- 部署链路要可追踪
- SQLite 默认场景下，数据文件通过卷挂载持久化，避免写进容器可写层

<!-- include: shared/infra/docker-delivery-web.md -->
- 模型对接配置的新增或修改同样触发上述容器化验证；验证清单额外包括：模型调用链路是否可达（密钥已注入，非真实业务调用可通过健康检查 / 日志确认配置加载）

<!-- include: shared/infra/docker-multi-arch.md -->

<!-- include: shared/infra/pre-commit-regression.md -->

<!-- include: shared/no-test-fallback.md -->

---
