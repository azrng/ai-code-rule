---
rule_id: frontend-agents
version: 1.45.0
last_updated: 2026-09-03
dependencies: [agents-root]
---

# 前端规则

<!-- include: shared/frontend/scope.md -->

---

## 技术栈

### 前端
- HTML5 语义化标签
- Bootstrap 5（唯一 CSS 框架，通过 CDN 引入）
- Bootstrap Icons（唯一图标库，尺寸统一 18-24px，通过 CDN 引入）
- Chart.js（唯一图表库，通过 CDN 引入）
- 原生 JavaScript（ES6+，禁止引入 React/Vue/jQuery 等框架）
- 数据持久化：localStorage / sessionStorage

### 依赖引入方式
- 所有第三方库统一通过 CDN 引入（Bootstrap CSS/JS、Bootstrap Icons、Chart.js）
- 禁止使用 npm/yarn/pnpm 等包管理器
- 引入未列出的第三方库需要确认

### 默认端口
| 类型 | 说明 |
|------|------|
| 静态页面 | 通过本地 HTTP 服务器访问（如 VS Code Live Server、`python -m http.server 3000`），默认端口 3000 |

### 设计系统
<!-- include: shared/ui/design-system-liveness.md -->
- 使用 Bootstrap 5 主题系统，所有视觉规范在 `design-system.yaml` 中定义 <!-- if-feature: design-system -->
- 使用 Bootstrap 5 主题系统，所有视觉规范在项目现有主题与样式资源中定义 <!-- unless-feature: design-system -->
- 优先使用 Bootstrap 组件和工具类，禁止 inline style，禁止硬编码颜色/间距/圆角

<!-- include: shared/ui/spec-lock.md -->

<!-- include: shared/application/tech-choice.md -->

---

<!-- include: shared/frontend/advisory.md -->

## 推荐目录结构
<!-- include: shared/common/structure-preamble.md -->

```text
project-root/
├── index.html               # 登录页 / 入口页
├── dashboard.html           # 仪表盘主页
├── pages/                   # 业务页面
│   ├── user/
│   │   ├── list.html        # 用户列表
│   │   └── detail.html      # 用户详情
│   ├── patient/
│   │   ├── list.html
│   │   └── detail.html
│   └── ...                  # 按业务域拆分
├── components/              # 可复用 HTML 片段（通过 JS 动态加载）
│   ├── layout/
│   │   ├── sidebar.html     # 侧边栏
│   │   ├── header.html      # 顶部栏
│   │   └── footer.html      # 底部栏
│   ├── common/
│   │   ├── modal.html       # 弹窗模板
│   │   └── confirm.html     # 确认框模板
│   └── charts/
│       ├── bar-chart.html   # 柱状图模板
│       └── line-chart.html  # 折线图模板
├── css/
│   ├── custom.css           # 全局自定义样式（唯一自定义 CSS 文件）
│   └── variables.css        # CSS 变量定义（颜色、间距等 token）
├── js/
│   ├── app.js               # 应用入口、全局初始化
│   ├── router.js            # 简易路由 / 页面导航管理
│   ├── store.js             # 基于 localStorage 的数据管理
│   ├── utils.js             # 工具函数
│   ├── components.js        # 通用组件（Toast、Modal、Confirm 等）
│   ├── auth.js              # 登录认证逻辑
│   └── pages/               # 按业务域拆分的页面脚本
│       ├── user.js
│       ├── patient.js
│       └── ...
├── data/
│   ├── mock.js              # 开发预览用 Fake 数据，不进入发布产物
│   └── constants.js         # 业务常量
├── assets/
│   ├── images/              # 图片资源
│   └── favicon.ico          # 应用图标
├── doc/                 # 从 doc/index.md 导航需求与设计 <!-- if-feature: doc -->
├── AGENTS.md
├── CLAUDE.md
├── GEMINI.md
├── GROK.md
├── design-system.yaml <!-- if-feature: design-system -->
└── TASK.md
```

---

## 开发流程

### 总体阶段划分

所有新功能开发必须严格经历以下两个阶段，阶段之间有明确的门控条件，不满足条件不得进入下一阶段：

```
阶段 0          阶段 1
设计文档   →   页面实现
（用户确认）   （AI Agent）
```

**例外情况**（AI 自动判断，无需走阶段 0）：
- Bug 修复（功能行为不变，只修正错误）
- 已有页面的样式、文案微调
- 单个字段的增删（不涉及新页面或新业务流程）

---

阶段 0 的产物要求、门控规则与例外口径统一见 `doc-AGENTS.md`「阶段 0 设计文档」，本文件不重复维护；实现页面前须确认该阶段已由用户放行。 <!-- if-feature: doc -->
按根规则确认阶段 0 的需求、设计与放行条件，记录到项目现有文档。实现页面前须确认该阶段已由用户放行。 <!-- unless-feature: doc -->

### 阶段 1 — 页面实现（AI Agent）

**触发条件**：用户发出「开始开发」指令

**入场要求**：阶段 0 设计文档已由用户确认；本次改动命中原型跳过条件时直接实现，否则沉淀型真栈原型在阶段 1 内实现，其用户确认是阶段 1 的首个门控（确认时点见「原型设计与确认」）

<!-- include: shared/ui/prototype-workflow.md -->

<!-- include: shared/ui/mock-boundary.md -->

**工作内容**：
1. 按设计文档实现 HTML 页面和交互逻辑
2. 确认前通过接口注入开发用 Fake；确认后数据层使用 localStorage 持久化，发布版以空数据或用户明确要求的真实初始化数据起步
3. 严格遵循 `design-system.yaml` 和 Bootstrap 5 规范 <!-- if-feature: design-system -->
3. 严格遵循项目现有主题与样式资源和 Bootstrap 5 规范 <!-- unless-feature: design-system -->
4. 确认后所有 CRUD 操作必须真实生效，刷新页面后数据保留

**产物**：
- 可在浏览器中直接打开运行的完整 HTML 页面
- 数据持久化方案（localStorage）

**门控规则**：
- 用户确认页面符合设计文档预期
- 所有 CRUD 操作经刷新验证数据持久化成功
- 视觉验收按「视觉验收」小节执行，满足该节条件后进入阶段 2。

<!-- include: shared/ui/visual-acceptance.md -->

---

## 使用方式
- 确认当前开发阶段及其入场条件；小改动只读命中的规则段落，不默认通读全文
- `design-system.yaml` 用于处理颜色、间距、圆角、排版、页面状态与组件选择 <!-- if-feature: design-system -->
-项目现有主题与样式资源用于处理颜色、间距、圆角、排版、页面状态与组件选择 <!-- unless-feature: design-system -->
- 修改页面前先看该页面与相近页面的现有实现，优先复用当前结构，再决定是否新增文件

进行页面开发时：
1. 优先使用 Bootstrap 组件和工具类
3. 图标统一使用 Bootstrap Icons，尺寸 18-24px
4. 数据管理统一使用 `js/store.js`，禁止在页面脚本中直接操作 localStorage
5. 页面组件（Toast、Modal 等）统一使用 `js/components.js` 中的封装

---

## 核心规则
- 交付必须可直接在浏览器中打开使用，不能只停留在演示层。
- 不允许新增平行配置体系。
- 实证排查、不做无关重构、先复用再新增、职责单一与反巨型文件等通用纪律，按根 `AGENTS.md`「根文件原则」「全局工作规则」与 `代码组织规范`执行，本文件不重复维护。

## 编码规则
- 编码、乱码处置与中文注释口径按根 `AGENTS.md`「编码硬约束」执行，本文件不重复维护。
- 额外约束：禁止使用可能隐式改变编码的方式直接改写源码文件（如 shell 重定向、`Out-File`、`Set-Content`）；页面 `<head>` 必须声明 `<meta charset="UTF-8">`（见 HTML 结构规范）。

---

## HTML 规范

### HTML 结构规范
- 使用 HTML5 语义化标签（`<header>`、`<nav>`、`<main>`、`<section>`、`<article>`、`<aside>`、`<footer>`）
- 每个页面必须包含完整的 `<head>` 结构（meta、title、CDN 引入）
- 页面统一使用 UTF-8 编码
- 页面标题格式：`页面名称 - 系统名称`
- 表单元素必须关联 `<label>`，通过 `for` 属性关联 `id`
- 图片必须设置 `alt` 属性
- 禁止使用已废弃的 HTML 标签（`<font>`、`<center>`、`<b>` 等，使用 CSS 替代）

### 页面加载规范
- Bootstrap CSS CDN 放在 `<head>` 中
- Bootstrap JS CDN 放在 `</body>` 前最后加载
- 自定义 CSS（`css/custom.css`）放在 Bootstrap CSS 之后
- 自定义 JS（`js/app.js` 等）放在 Bootstrap JS 之后
- 所有页面统一使用相同的 `<head>` 模板（CDN 版本一致）

### CDN 引入模板
```html
<!DOCTYPE html>
<html lang="zh-CN">
<head>
    <meta charset="UTF-8">
    <meta name="viewport" content="width=device-width, initial-scale=1.0">
    <title>页面名称 - 系统名称</title>
    <!-- Bootstrap 5 CSS -->
    <link href="https://cdn.jsdelivr.net/npm/bootstrap@5.3.3/dist/css/bootstrap.min.css" rel="stylesheet">
    <!-- Bootstrap Icons -->
    <link href="https://cdn.jsdelivr.net/npm/bootstrap-icons@1.11.3/font/bootstrap-icons.min.css" rel="stylesheet">
    <!-- 自定义样式 -->
    <link href="css/variables.css" rel="stylesheet">
    <link href="css/custom.css" rel="stylesheet">
</head>
<body>
    <!-- 页面内容 -->

    <!-- Bootstrap 5 JS Bundle（含 Popper） -->
    <script src="https://cdn.jsdelivr.net/npm/bootstrap@5.3.3/dist/js/bootstrap.bundle.min.js"></script>
    <!-- Chart.js -->
    <script src="https://cdn.jsdelivr.net/npm/chart.js@4.4.7/dist/chart.umd.min.js"></script>
    <!-- 自定义脚本 -->
    <script src="js/utils.js"></script>
    <script src="js/store.js"></script>
    <script src="js/components.js"></script>
    <script src="js/auth.js"></script>
    <script src="js/app.js"></script>
    <!-- 页面脚本 -->
    <script src="js/pages/xxx.js"></script>
</body>
</html>
```

---

## JavaScript 规范

### 编码规范
- 使用 ES6+ 语法（`const`/`let`、箭头函数、模板字符串、解构赋值、`async`/`await`）
- 禁止使用 `var`
- 禁止使用 `eval()`
- 禁止使用 `==` / `!=`，统一使用 `===` / `!==`
- 禁止直接操作 DOM 时拼凑 HTML 字符串（使用 `createElement` 或模板片段）
- 异步操作使用 `async`/`await` + `Promise`，禁止回调地狱
- 事件绑定使用 `addEventListener`，禁止 `onclick` 等 HTML 内联事件属性（Bootstrap 组件自带事件除外）

### 类型纪律（无构建的类型安全）
- 保持 `.js` 文件形态，不引入 TypeScript 编译或任何构建步骤，与本项目「无框架无构建」的定位一致
- 新建 JS 文件首行添加 `// @ts-check`，让编辑器与 CI 能基于 JSDoc 做类型检查
- `js/` 下共享模块（`store.js`、`router.js`、`components.js` 等）的函数必须写 JSDoc 注解：`@param`（含类型与含义）、`@returns`；复杂数据结构用 `@typedef` 定义一次、处处引用
- 页面脚本调用共享模块时以 JSDoc 类型为准，不得凭猜测传参；类型不匹配时先修正注解或调用方
- 可在项目根添加 `jsconfig.json`（`checkJs: true`、`noEmit: true`）统一检查口径，仅用于编辑器 / CI 检查，不产出任何构建物
- 脚本规模超出单文件或简单模块（出现复杂状态流转、多实体关联、需要测试框架）时，应主动提示用户评估迁移到带构建的前端组合（如 React / Vue Profile），而不是在本项目内引入构建或 TypeScript 工具链

### 数据管理规范（localStorage）
- 所有 localStorage 操作统一通过 `js/store.js` 封装
- 数据结构使用 JSON 序列化/反序列化
- 存储键名使用统一前缀 `app_`（如 `app_users`、`app_patients`）
- 数据变更后必须触发相关的 UI 更新
- 删除操作使用软删除（标记 `deleted: true`），保留数据可恢复性
- 每个数据实体必须包含 `id`（UUID 或时间戳）、`createdAt`、`updatedAt` 字段
- 禁止在页面脚本中直接调用 `localStorage.getItem` / `localStorage.setItem`

### 页面导航规范
- 页面跳转统一通过 `js/router.js` 管理
- 使用 `window.location.href` 或 `router.navigate('page.html')` 进行页面跳转
- 侧边菜单点击事件统一处理，记录当前激活状态到 localStorage
- 页面加载时从 localStorage 恢复菜单激活状态

### 组件封装规范
- 通用 UI 组件（Toast、Modal、Confirm）统一封装在 `js/components.js`
- 组件使用工厂函数或类的方式封装，暴露简洁的 API
- 组件状态通过闭包或私有变量管理
- 组件销毁时清理事件监听和 DOM 引用

### 请求/数据交互规范
- 本项目无后端 API，所有数据通过 localStorage 管理
- 模拟异步操作（如保存延迟）使用 `Promise` + `setTimeout`，保持异步一致性
- 开发预览按需从 `data/mock.js` 加载 Fake；发布版不得加载假数据，localStorage 为空时使用空状态或用户明确要求的真实初始化数据

### 图表规范
- 图表统一使用 Chart.js，通过 `js/components.js` 封装统一配置
- 图表颜色来自 `design-system.yaml` 中的 token 定义 <!-- if-feature: design-system -->
- 图表颜色来自项目现有主题与样式资源中的 token 定义 <!-- unless-feature: design-system -->
- 图表必须处理 loading、empty、error 三种状态
- 图表实例在页面卸载时必须销毁（`chart.destroy()`）

---

## 样式规范

### CSS 规则
- 优先使用 Bootstrap 工具类（`text-primary`、`bg-light`、`p-3`、`rounded` 等）
- 自定义样式统一写在 `css/custom.css` 中，禁止在 `<style>` 标签内写内联样式
- 颜色、间距、圆角等视觉 token 在 `css/variables.css` 中定义为 CSS 变量
- 禁止使用 `!important`（Bootstrap 覆盖场景除外）
- 禁止硬编码颜色值（如 `#1A90FF`），使用 CSS 变量或 Bootstrap 语义类
- 响应式设计遵循移动优先原则，使用 Bootstrap 断点（`sm`、`md`、`lg`、`xl`、`xxl`）；存量样式文件已是桌面优先写法（max-width 查询）时，增量改动沿用该文件既有约定，不整体重写扩大 diff，新增文件仍遵循移动优先
- 动效使用 CSS transition / animation，保持流畅自然

### CSS 变量命名
- 全部设计 token（颜色 / 间距 / 圆角 / 阴影）统一在 `css/variables.css` 以 `--app-*` 前缀定义，取值以 `design-system.yaml` 的 `tokens` 为唯一事实源，不在规则或页面层维护第二份值清单 <!-- if-feature: design-system -->
- 全部设计 token（颜色 / 间距 / 圆角 / 阴影）统一在 `css/variables.css` 以 `--app-*` 前缀定义，取值以项目现有样式变量为准，不在规则或页面层维护第二份值清单 <!-- unless-feature: design-system -->
- 新增变量先补进 `design-system.yaml` 再落地 `css/variables.css`，两处不一致时以 `design-system.yaml` 为准并当场修正 <!-- if-feature: design-system -->
- 新增变量在 `css/variables.css` 中定义，沿用现有命名和引用方式 <!-- unless-feature: design-system -->

---

## 页面状态规范

每个页面/模块必须处理以下状态：

| 状态 | 说明 | 实现方式 |
|------|------|----------|
| loading | 数据加载中 | 骨架屏动画（Bootstrap placeholder 组件）或 spinner |
| empty | 无数据 | 空状态图示 + 简短说明 + 引导操作按钮 |
| error | 请求/操作失败 | 可读的错误原因 + 重试按钮 |
| no-permission | 权限不足 | 明确提示权限不足，不暴露内部细节 |

---

## 组件使用规则

### 通用规则
- 优先复用 `js/components.js` 下已有组件，禁止重复创建
- 只有确实有复用价值时才新增共享组件，避免为单次需求过度抽象
- 除非仓库已在使用，否则不要引入新的组件库或样式体系

### 组件清单
- **Toast**：轻提示，操作结果反馈，自动消失
- **Modal**：弹窗，用于表单、详情查看、确认操作
- **Confirm**：确认对话框，用于危险操作二次确认
- **Pagination**：分页组件
- **Table**：数据表格（支持排序、搜索、分页）
- **SearchBar**：搜索栏
- **FilterBar**：筛选栏
- **StatCard**：数据统计卡片
- **StatusTag**：业务状态标签
- **BarChartCard**：柱状图卡片（Chart.js）
- **LineChartCard**：折线图卡片（Chart.js）
- **PieChartCard**：饼图卡片（Chart.js）

---

## 测试规则

### 提交前最小回归
- 默认执行：页面加载、关键交互与资源引用检查；若仓库已有构建或静态检查脚本，按现有脚本执行
- 页面、表单、导航、交互改动：至少补一次受影响页面的手工 smoke test
- localStorage、图表、组件封装改动：至少补一次真实数据链路或等价验证，确认刷新后状态仍正确
- 仅样式或文案微调：至少确认受影响页面的关键状态、布局与主要交互未回退

<!-- include: shared/frontend/general-requirements.md -->

### 前端测试
- 关键页面至少完成一次手工 smoke test
- localStorage 相关改动需验证刷新后的数据持久化效果
- 图表、弹窗、表单、导航等关键交互应有验证

<!-- include: shared/no-test-fallback.md -->

<!-- include: shared/application/anti-patterns.md -->

## Git 与提交流程

### 分支命名
- `feat/<desc>`：新功能
- `fix/<desc>`：缺陷修复
- `refactor/<desc>`：无行为变更的重构
- `chore/<desc>`：工具、依赖、配置调整
- `docs/<desc>`：仅文档变更

### Commit 规范
- 提交信息优先采用 Conventional Commits：
  - `<type>(<scope>): <简短描述>`
- 示例：
  - `feat(auth): add login page with localStorage persistence`
  - `fix(user): correct table pagination reset`
  - `chore(styles): update CSS variables for new color tokens`

### 交付前自查
- 在浏览器中打开页面验证功能正常
- 验证 localStorage 数据持久化（刷新后数据保留）
- 验证所有 CRUD 操作正常工作
- 验证页面在不同断点下的响应式表现
- 验证页面状态（loading、empty、error）正常显示

### 提交触发规则
- 按根 `AGENTS.md` 的「提交触发规则」执行，不在本文件另设提交节奏
- 若本次开发生成了临时文件或缓存，应同步检查并更新 `.gitignore`

---

## 任务管理机制
- 任务记录、状态定义、触发条件与清理规则统一遵循 `collaboration-AGENTS.md` 的「任务管理」，本文件不再重复维护
- 开发过程中及时更新 `TASK.md`；范围变化时同步补充任务说明、验收标准和风险

---
