---
rule_id: doc-agents
version: 1.43.0
last_updated: 2026-09-03
dependencies: [agents-root]
---

# 文档规则

<!-- include: shared/doc/scope.md -->

---

<!-- include: shared/doc/advisory.md -->

---

## 阶段 0 设计文档

<!-- include: shared/doc/stage0-head.md -->

**文档必须包含以下四个部分**：

| 部分 | 内容要求 |
| --- | --- |
| 需求追溯 | 关联 `REQ-` 编号、明确本次设计覆盖的范围和未覆盖项，不重复粘贴需求正文 |
| 技术设计 | 模块职责、页面与服务关系、数据流向和技术决策说明 |
| 界面范围 | 列出页面、关键交互和状态（loading / empty / error）；默认以正式工程中的 Fake 页面演示，不要求单独画图 |
| 交互与异常 | 操作流程、状态流转、边界场景、错误处理方式和验证方式 |

<!-- include: shared/doc/stage0-gate.md -->

<!-- include: shared/doc/design-checklist.md -->

---

## 接口契约规范

### 契约要求

- **唯一来源**：Blazor 服务层 DTO、独立 API 接口定义与相关请求 / 响应模型。
- **验证方式**：页面调用链路和 Swagger（如提供独立 API）共同用于验证契约是否正确。
- **变更规则**：接口契约变更时，必须先修改 DTO 或接口定义，再同步修改页面调用、服务实现、测试与相关文档。
- **文件结构建议**：按业务域拆分 DTO，避免将全部请求和响应堆叠在单个文件中。

---

<!-- include: shared/doc/design-system-file-web.md -->
- 主题配置映射按项目实际引用的组件库落地（BootstrapBlazor 或 MudBlazor，以后端 / 前端子规则选型为准）

---

<!-- include: shared/doc/doc-update.md -->

<!-- include: shared/doc/readme.md -->

<!-- include: shared/doc/doc-directory.md -->

<!-- include: shared/doc/requirement.md -->

<!-- include: shared/doc/retro-format.md -->

---
