---
rule_id: frontend-agents
version: 1.23.0
last_updated: 2026-11-27
dependencies: [agents-root]
---

# 前端规则

> 本规则 UI 采用 **Tailwind CSS 4 + shadcn/ui**；图标用 **lucide-react**；图表为 **recharts（仅实际需要时启用）**。更契合 AI Agent 产品中"自定义结果卡、流式输出、非标准交互"的场景，且 AI Coding 对这套组合高度熟悉。

## 适用范围

- 作用域：前端实现、页面、组件、路由、状态、样式与前端测试
- 触发场景：涉及页面、布局、组件、交互、样式、流式展示、前端 smoke test 时阅读

---

## 技术栈

### 前端
- React + TypeScript + Vite；版本以仓库锁定为准，不主动升级，新项目先联网检索当前最新正式版
- Tailwind CSS 4（原子化样式，唯一样式引擎：CSS-first 配置，主题 token 集中在 `src/styles/globals.css` 的 `@theme`）
- shadcn/ui（基于 Radix UI 的复制式组件，不是 npm 安装的组件库，组件代码落在 `src/components/ui/`）
- lucide-react（唯一图标库）
- React Router（路由管理）
- Zustand（全局状态管理：用户信息、权限、通知、Agent 会话等跨组件共享状态）
- Axios（HTTP 客户端）
- class-variance-authority + `cn` 包（shadcn 标配的变体与类名合并工具）

### 设计系统
<!-- include: shared/ui/design-system-liveness.md -->
- 视觉 token 定义在 `design-system.yaml`，落地为 Tailwind CSS 4 主题（`globals.css` 的 `@theme`）与 shadcn 的 CSS 变量（`src/styles/globals.css`） <!-- if-feature: design-system -->
- 视觉 token 定义在项目现有主题与样式资源，落地为 Tailwind CSS 4 主题（`globals.css` 的 `@theme`）与 shadcn 的 CSS 变量（`src/styles/globals.css`） <!-- unless-feature: design-system -->
- 优先复用 `src/components/ui/` 下 shadcn 组件与 Radix 能力，再考虑自定义组件
- 禁止 inline style 硬编码颜色 / 间距 / 圆角；颜色统一走语义化 Tailwind 类或 shadcn CSS 变量

<!-- include: shared/ui/spec-lock.md -->

### 关于 shadcn/ui 的工作方式（重要）
- shadcn/ui **不是依赖包**，而是把组件源码"复制进"项目（`src/components/ui/`），由项目持有与定制
- 新增组件优先用 CLI（`npx shadcn@latest add <component>`）拉取到本地，再按需定制；不要手写已被 shadcn 覆盖的基础组件
<!-- include: shared/frontend/shadcn-cli.md -->
<!-- include: shared/frontend/shadcn-a11y.md -->
- 复制进来的组件仍受本规则与 `design-system.yaml` 约束（颜色用 token、尺寸用 Tailwind 工具类） <!-- if-feature: design-system -->
- 复制进来的组件仍受本规则与项目现有主题与样式资源约束（颜色用 token、尺寸用 Tailwind 工具类） <!-- unless-feature: design-system -->

<!-- include: shared/application/tech-choice.md -->

---

<!-- include: shared/frontend/advisory.md -->
- 样式基线为 shadcn CSS 变量；绕过 shadcn 手写重复基础组件时，应先说明差异和影响
- 发现 Agent 输出展示缺少 loading / 流式中断 / error / empty 反馈时，应主动提醒
## 推荐目录结构

- 前端目录聚焦在 `frontend/` 下组织，优先复用现有结构，不强制迁移。

```text
frontend/
├── public/
├── src/
│   ├── api/               # 按业务域拆分的请求模块（含流式 / SSE 封装）
│   ├── components/
│   │   ├── ui/            # shadcn/ui 组件（复制进来，可定制）
│   │   ├── common/        # 通用业务组件
│   │   ├── layout/        # 布局组件
│   │   └── agent/         # Agent 输出相关组件（消息卡、流式打字机、步骤条、确认按钮）
│   ├── pages/             # 页面级组件（按业务域拆分）
│   ├── router/
│   │   ├── index.tsx      # 路由配置
│   │   └── routes.tsx     # 路由定义
│   ├── stores/            # Zustand stores（按业务域拆分）
│   ├── hooks/             # 自定义 Hooks（useXxx）
│   ├── types/             # TypeScript 类型定义
│   ├── utils/             # 纯工具函数（含 cn 类名合并等）
│   ├── styles/
│   │   └── globals.css    # Tailwind 指令 + shadcn CSS 变量
│   ├── lib/
│   │   └── utils.ts       # shadcn 约定的 cn() 等工具
│   ├── App.tsx
│   └── main.tsx
├── components.json        # shadcn 配置
├── 部署文件                # 按 infra-AGENTS.md 部署拓扑生成 <!-- if-feature: infra -->
├── package.json
├── vite.config.ts
└── tsconfig.json
```

---

### 阶段 1 — 前端实现（前端实现角色主导）

**入场要求**：阶段 0 设计文档已由用户确认；本次改动命中原型跳过条件时直接实现，否则沉淀型真栈原型在阶段 1 内实现，其用户确认是阶段 1 的首个门控（确认时点见「原型设计与确认」）

<!-- include: shared/ui/prototype-workflow.md -->

<!-- include: shared/ui/mock-boundary.md -->

**工作内容**：
1. 按设计文档实现页面和组件，遵循 `design-system.yaml` 和 Tailwind + shadcn/ui 规范 <!-- if-feature: design-system -->
1. 按设计文档实现页面和组件，遵循项目现有主题与样式资源和 Tailwind + shadcn/ui 规范 <!-- unless-feature: design-system -->
2. 数据层使用 mock（静态 mock 数据），不依赖真实后端接口；流式交互允许用本地模拟事件流演示
3. 同步输出接口说明文档（含流式事件契约），供后端开发参考

**产物**：
- 可在浏览器中运行的前端页面
- 接口需求说明（含流式事件契约，用于后端开发）

**门控规则**：
- 用户确认前端页面符合设计文档预期
- 前端页面交互逻辑（含流式展示关键路径）已验证通过
- 视觉验收按「视觉验收」小节执行，满足该节条件后进入阶段 2。
- 满足以上三点后，才允许进入阶段 2

<!-- include: shared/ui/visual-acceptance.md -->

---

## 前端规则

<!-- include: shared/frontend/react-hooks.md -->

<!-- include: shared/frontend/component-communication-react.md -->

<!-- include: shared/frontend/routing-management-react.md -->
- Agent 对话类路由示例：`/chat/:sessionId`、`/writing/outline`

<!-- include: shared/frontend/zustand.md -->
- Agent 会话与消息流建议独立 store（如 `useChatStore`、`useAgentStore`），便于流式增量更新与多会话切换

### 样式规则
- 唯一样式引擎为 Tailwind CSS；颜色、间距、圆角、阴影统一使用 Tailwind 工具类或 shadcn CSS 变量，禁止硬编码
- 组件变体统一用 `class-variance-authority`（shadcn 标配），类名合并统一用 `cn()`（上游 `cn` 包）
- 自定义样式使用 Tailwind 工具类为主；确需全局或复杂样式时用 CSS Modules 或 `globals.css`，变量来自 `design-system.yaml` <!-- if-feature: design-system -->
- 自定义样式使用 Tailwind 工具类为主；确需全局或复杂样式时用 CSS Modules 或 `globals.css`，变量来自项目现有主题与样式资源<!-- unless-feature: design-system -->
- 禁止 inline style 硬编码颜色值（如 `style={{ color: '#1677ff' }}`）
- 暗色模式通过 shadcn 的 `dark` 类与 CSS 变量切换，不另建一套颜色
- 响应式设计遵循移动优先原则，使用 Tailwind 断点（`sm:` / `md:` / `lg:` ...）；存量 CSS 已是桌面优先写法（max-width 查询）时，增量改动沿用该文件既有约定，不整体重写扩大 diff，新增文件仍遵循移动优先

### 组件规则
- 优先复用 `src/components/ui/` 下 shadcn 组件与 `src/components/` 下已有业务组件，禁止重复创建
- 只有 shadcn 未覆盖、且确实有复用价值时才新增自定义组件，避免为单次需求过度抽象
- 页面状态必须完整：`loading`（Skeleton / Spinner）、`empty`（Empty 占位）、`error`（错误提示 + 重试）、`no-permission`
- 除非仓库已在使用，否则不要引入新的组件库或 UI 体系（不与 shadcn / Tailwind 并存第二套）

### 流式与 Agent 输出展示规则
- 对话 / Agent 输出优先做流式打字机展示；增量片段追加到消息 store，不整包替换
- 必须处理：流式进行中（loading / 可取消）、流式完成、网络中断、空响应、超时
- Agent 中间产物（候选选题、草稿、步骤进度）用结构化卡片展示，让用户能"选择 / 确认 / 编辑"后继续，而不只是一段文字
- 涉及用户确认的关键节点（高风险动作、下一步分支）必须有明确的确认按钮，不靠用户猜
- 流式事件结构以后端契约为准（见 `doc-AGENTS.md`），前端只做渲染与状态管理 <!-- if-feature: doc -->
- 流式事件结构以后端契约为准，前端只做渲染与状态管理 <!-- unless-feature: doc -->

<!-- include: shared/frontend/request-rules.md -->
- 流式接口单独封装（基于 fetch + ReadableStream 或 EventSource），与普通 Axios 请求分层，命名用 `streamXxx`

<!-- include: shared/frontend/contract-type-rules.md -->

<!-- include: shared/frontend/code-organization.md -->
- 例外补充：`src/components/ui/` 下的 shadcn 组件遵循 shadcn 自身的组织约定

---

## 测试规则

<!-- include: shared/frontend/pre-commit-regression.md -->
- 流式展示改动：按交互改动口径补一次流式渲染与内容呈现的 smoke test

<!-- include: shared/frontend/general-requirements.md -->

### 前端测试
- 鼓励用 AI 辅助生成关键交互与组件的单元测试（Vitest + React Testing Library）；样板与边缘用例也可借助 AI 生成
- 仍必须以手动 smoke test 兜底核心功能（含 Agent 输出与流式展示的关键路径）

<!-- include: shared/external-dependencies.md -->
- 真实模型接口同属第三方服务，测试统一 mock（见「AI 测试」口径）

<!-- include: shared/no-test-fallback.md -->

---
