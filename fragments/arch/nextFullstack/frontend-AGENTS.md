---
rule_id: frontend-agents
version: 1.16.0
last_updated: 2026-11-15
dependencies: [agents-root]
---

# 前端规则

## 适用范围

- 作用域：Next.js 页面、布局、组件、状态、样式与前端测试
- 触发场景：涉及 App Router、Server Component、Client Component、表单、交互、前端 smoke test 时阅读

---

## 技术栈

### 前端
- Next.js（App Router）+ React + TypeScript；版本以仓库锁定为准，不主动升级，新项目先联网检索当前最新正式版
- Tailwind CSS 4（唯一样式体系：CSS-first 配置，主题 token 集中在 `globals.css` 的 `@theme`）
- `next/font`（统一字体接入）
- shadcn/ui + Radix UI（如仓库已使用则沿用）
- lucide-react（唯一图标库）
- React Hook Form + Zod（表单与校验）
- Zustand（仅用于：侧边栏折叠、全局筛选、通知、轻量会话上下文）

### 设计系统
<!-- include: shared/ui/design-system-liveness.md -->
- 所有视觉规范以 `design-system.yaml` 为唯一事实来源 <!-- if-feature: design-system -->
- 所有视觉规范以项目现有主题与样式资源为唯一事实来源 <!-- unless-feature: design-system -->
- 优先复用项目已有组件、布局、样式变量与交互模式
- 禁止 inline style，禁止硬编码颜色、间距、圆角、阴影、断点

<!-- include: shared/ui/spec-lock.md -->

<!-- include: shared/application/tech-choice.md -->

---

<!-- include: shared/frontend/advisory-fullstack.md -->

---

## 阶段 1 — 页面与交互实现

**入场要求**：阶段 0 设计文档已确认；本次改动命中原型跳过条件时直接实现，否则沉淀型真栈原型在阶段 1 内实现，其用户确认是阶段 1 的首个门控（确认时点见「原型设计与确认」）

<!-- include: shared/ui/prototype-workflow.md -->

<!-- include: shared/ui/mock-boundary.md -->

**工作内容**：
1. 基于 Next.js App Router 实现页面、布局、组件和导航结构。
2. 优先使用 Server Component 搭建页面骨架，必要时再下沉到 Client Component。
3. 阶段内允许使用 mock 数据、假接口或静态数据文件，但页面交互必须完整可演示。
4. 同步产出契约说明：字段定义、筛选条件、分页参数、表单校验规则、权限要求。

**门控规则**：
- 用户确认页面符合设计文档预期。
- 页面交互逻辑经手工 smoke test 验证通过。
- 前端契约、字段说明和 schema 已初步定稳；阶段 2 若发现契约缺口，按 `collaboration-AGENTS.md`「纠错、回退与重构」先回到契约变更流程。
- 视觉验收按「视觉验收」小节执行，满足该节条件后进入阶段 2。

<!-- include: shared/ui/visual-acceptance.md -->

---

## 前端规则

### React / App Router 规范
- 页面、布局、模板统一使用 App Router 目录规范
- 默认使用 Server Component；只有需要交互时才使用 Client Component
- `use client` 只写在最小必要边界，不要整页下沉为客户端组件
- 表单优先使用 React Hook Form + Zod
- 页面状态优先使用 `loading.tsx`、`error.tsx`、`not-found.tsx`
- 复用逻辑使用 hooks，放在 `src/hooks/` 或按业务域收敛

### 组件通信规范
- 父传子：props
- 子传父：回调函数
- 跨组件共享的客户端状态：Zustand
- 仅 UI 级共享配置可使用 React Context
- 避免 props drill 过深；但不要为了少量传值滥用全局状态

### 路由管理规范
- 页面路由即文件系统路由，目录命名必须表达业务语义
- 页面跳转优先使用 `next/link`
- 客户端跳转使用 `useRouter`
- 服务端重定向优先使用 `redirect`
- 高级路由能力仅在明确有必要时使用

### 状态管理规范
- 服务端数据默认不存入 Zustand
- Server Component 优先直接读取服务层结果
- 客户端缓存若仓库已使用 TanStack Query，则沿用；否则根据 `collaboration-AGENTS.md`「纠错、回退与重构」决定是否引入新方案
- **缓存策略优先级**：TanStack Query 用于客户端数据缓存（浏览器端），Next.js 缓存用于服务端数据缓存（服务端），两者不得针对同一数据源重复缓存
- Zustand 仅用于侧边栏折叠、全局筛选、通知、轻量会话上下文等纯客户端状态

### 样式规则
- 统一使用 Tailwind CSS 与设计 token
- 字体统一通过 `next/font` 接入
- 优先复用项目现有 `ui` 组件、`cn()`、`cva` 或等价封装
- 禁止 inline style
- 禁止硬编码颜色值、阴影值、圆角值、z-index、断点
- 响应式遵循移动优先原则；存量样式文件已是桌面优先写法（max-width 查询 + 桌面基础样式）时，增量改动沿用该文件既有约定，不整体重写扩大 diff，新增文件仍遵循移动优先

### 组件规则
- 优先复用 `src/components/` 与 `src/features/` 现有组件
- 只有确认存在复用价值时，才新增共享组件
- 页面状态必须完整：`loading`、`empty`、`error`、`no-permission`
- 不要为单次需求过度抽象组件

### 请求与数据获取规则
- Server Component 内禁止为了取同站点数据再请求自己的 `/api`
- 页面读操作优先直接调用服务层函数
- 浏览器端访问同站点接口统一使用相对地址 `/api`
- 业务写操作优先 Server Action，成功后使用 `revalidatePath` / `revalidateTag`
- 客户端不得直接持有数据库连接、服务端密钥或服务端专用环境变量

<!-- include: shared/frontend/code-organization.md -->

---

## 测试规则

<!-- include: shared/frontend/general-requirements.md -->

<!-- include: shared/frontend/pre-commit-regression.md -->

### 前端测试
- 组件测试优先使用 Vitest + Testing Library
- 关键页面至少应完成一次手工或 Playwright smoke test
- Client Component 的交互、校验、禁用态、错误态应有验证

<!-- include: shared/no-test-fallback.md -->

---
