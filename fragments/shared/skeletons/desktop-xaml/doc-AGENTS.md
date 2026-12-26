---
rule_id: doc-agents
version: 1.38.0
last_updated: 2026-09-02
dependencies: [agents-root]
---

# 文档规则

<!-- include: shared/doc/scope.md -->

---

<!-- include: shared/doc/advisory.md -->

---

## 阶段 0 设计文档

<!-- include: shared/doc/stage0-design.md -->

<!-- include: shared/doc/design-checklist.md -->

---

## DTO 契约规范

<!-- include: shared/desktop/dto-contract.md -->

---

<!-- include: shared/doc/design-system-file.md -->

---

<!-- include: shared/doc/doc-update.md -->

## 工程与技术栈退役

移除工程、替换宿主框架、废弃原型或停止维护某项能力时，先查找其他模块仍依赖的业务规则和共享资料，迁移到仍在维护的位置并更新引用，再清理旧工程及其专属资料。收尾前按影响范围核对：

- [ ] 核对设计系统中的框架、组件和主题说明，确保符合现用界面。
- [ ] README、文档索引、需求与设计文档指向当前入口，契约中的源码链接指向有效实现。
- [ ] 逐项确认旧配置兼容、数据迁移、发布与更新路径，标明保留的旧入口及用途。
- [ ] 核对开发日志、暂停任务与未完成事项的后续归属。保留历史事实，更新失效指引或标注替代位置。
- [ ] 校验受影响的 Markdown 相对链接，确认相关 YAML 文件可解析。

<!-- include: shared/doc/readme.md -->

<!-- include: shared/doc/doc-directory.md -->

<!-- include: shared/doc/requirement.md -->

<!-- include: shared/doc/retro-format.md -->

---
