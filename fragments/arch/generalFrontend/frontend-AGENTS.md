---
rule_id: frontend-agents
version: 1.41.0
last_updated: 2026-09-02
dependencies: [agents-root]
---

# 前端规则

## 适用范围

- 作用域：界面、页面、视图、组件、交互、样式与前端测试
- 触发场景：涉及任何用户可见界面、前端交互、客户端状态、组件拆分、界面回归时阅读

---

## 技术栈

<!-- include: shared/frontend/general-principles.md -->

### 数据来源
<!-- include: shared/frontend/no-backend-data.md -->

### 设计系统
<!-- include: shared/ui/design-system-liveness.md -->
- 所有视觉规范以 `design-system.yaml` 为唯一事实来源 <!-- if-feature: design-system -->
- 所有视觉规范以项目现有主题与样式资源为唯一事实来源 <!-- unless-feature: design-system -->
- 优先复用项目已有组件、布局、样式变量与交互模式
- 禁止在无约束情况下随意硬编码颜色、间距、圆角、阴影、断点；若现有技术栈无法完全避免，必须优先抽成可复用 token 或常量

<!-- include: shared/ui/spec-lock.md -->

<!-- include: shared/application/tech-choice.md -->

---

<!-- include: shared/frontend/advisory.md -->

---

## 阶段 1 — 页面与交互实现

**入场要求**：阶段 0 设计文档已确认；本次改动命中原型跳过条件时直接实现，否则沉淀型真栈原型在阶段 1 内实现，其用户确认是阶段 1 的首个门控（确认时点见「原型设计与确认」）

<!-- include: shared/ui/prototype-workflow.md -->

<!-- include: shared/ui/mock-boundary.md -->

**工作内容**：
1. 基于当前项目使用的界面技术实现页面、布局、组件和导航结构。
2. 先搭建页面骨架、数据状态和交互闭环，再补细节优化。
3. 数据层按无后端口径执行：本地静态 / mock 数据、本地存储或第三方 / 远端 API，页面交互必须完整可演示。
4. 同步产出数据口径说明：字段定义、筛选条件、分页参数、表单校验规则。

**门控规则**：
- 用户确认页面符合设计文档预期。
- 页面交互逻辑经手工 smoke test 验证通过。
- 数据口径、字段说明和类型定义已初步定稳；后续发现缺口时按 `collaboration-AGENTS.md`「纠错、回退与重构」处理。
- 视觉验收按「视觉验收」小节执行，满足该节条件后进入阶段 2。

<!-- include: shared/ui/visual-acceptance.md -->

---

<!-- include: shared/frontend/component-structure.md -->

### 状态与数据流规则
- 远端 API 主数据源不要长期塞进纯客户端全局状态中
- 优先沿用项目已有的数据请求、缓存和失效策略
- 同一份数据只保留一个主要事实来源，避免页面本地状态、全局状态、缓存层互相打架
- 写操作成功后必须刷新受影响视图，禁止出现“提交成功但页面没更新”的伪完成状态

<!-- include: shared/frontend/component-rules.md -->

<!-- include: shared/frontend/component-behavior.md -->

### 请求与前端数据获取规则
- 客户端请求应通过项目统一封装、统一网关地址或现有调用方式发起，不要在页面里散落硬编码环境地址
- 客户端不引入密钥等敏感凭据；第三方 / 远端 API 的鉴权材料通过环境变量或服务端代理注入
- 若当前技术栈支持预取或本地缓存，优先沿用现有方案，不做无意义绕路请求

<!-- include: shared/frontend/code-organization.md -->

<!-- include: shared/application/anti-patterns.md -->

---

<!-- include: shared/frontend/test-guidance.md -->

---
