---
rule_id: frontend-agents
version: 1.0.0
last_updated: 2026-12-24
dependencies: [agents-root]
---

# 前端规则（网页小游戏）

<!-- include: shared/frontend/scope.md -->

---

## 技术栈

<!-- include: shared/frontend/stack-react-tailwind.md -->
- 游戏渲染按需引入：DOM / Canvas 2D 优先；需要精灵、物理、场景管理时用 Phaser；3D 需求才引入 three；同一游戏只用一套渲染管线
- 引擎与渲染库版本以仓库锁定为准，不主动升级；引入新引擎前先说明理由并获用户确认

### 数据与存档

<!-- include: shared/frontend/no-backend-data.md -->
- 存档、设置与进度统一走项目的存储封装，禁止在游戏页面里直接读写 `localStorage` / `IndexedDB`
- 存档键名统一 `app_game_<slug>_<field>`；读取时对缺失字段与旧版本结构做兜底，损坏存档不得导致白屏

### 设计系统

<!-- include: shared/ui/design-system-liveness.md -->
- 大厅、菜单、设置、结果页等 UI 使用 `design-system.yaml` 的 token 落地（`@theme` 与 shadcn 变量）；不得硬编码颜色 / 间距 / 圆角 <!-- if-feature: design-system -->
- 大厅、菜单、设置、结果页等 UI 使用项目现有主题与样式资源；不得硬编码颜色 / 间距 / 圆角 <!-- unless-feature: design-system -->
- 游戏内 Canvas / WebGL 画面属于内容渲染，使用游戏自身配色与风格规范，不套用 UI token；同一游戏内两套取值的边界必须写在游戏目录的说明里

<!-- include: shared/ui/spec-lock.md -->

<!-- include: shared/application/tech-choice.md -->

---

## 阶段 1 — 游戏实现

**入场要求**：阶段 0 的玩法与设计文档已确认；核心循环的灰盒验证通过后，才进入表现层实现

<!-- include: shared/ui/prototype-workflow.md -->

### 单游戏结构

- 每个游戏一个目录：`games/<slug>/`，与大厅清单、路由登记一一对应
- 三件套职责固定：
  - `logic`：纯规则与状态机，无 React、无 DOM、无随机源依赖；可直接单测
  - `useXxx`：React 适配层，负责输入、帧循环、订阅与清理
  - 页面组件：布局、HUD、弹层与路由参数，不写规则
- 禁止把玩法规则写进页面组件；禁止在 `logic` 里读 `window`、`document`、时间戳或 `Math.random()` 直接产生副作用（随机源由调用方注入，便于测试与回放）
- 新增游戏必须同步三处登记：大厅数据清单、目录元数据（图标 / 分类 / 配色）、页面路由映射；缺一处即视为未接入

### 游戏主循环

- 使用 `requestAnimationFrame` 驱动；逻辑按固定步长累加推进，渲染按当前帧插值，帧率与逻辑解耦
- 页面不可见（`visibilitychange`）、窗口失焦、路由离开、Esc 暂停时停止循环与音频；恢复时按暂停时刻续算，不补算离屏时间
- 卸载时必须清理：`requestAnimationFrame`、定时器、事件监听、音频节点、Web Worker
- 禁止在循环里创建对象 / 闭包 / 数组导致的每帧分配；高频路径上的临时对象复用

### 输入

- 键盘、触摸、指针统一收敛到输入层，游戏逻辑只消费语义化意图（左 / 右 / 确认 / 取消），不直接读键码
- 核心流程必须可仅用键盘完成，焦点可见；移动端触达区不小于 44px
- 不劫持浏览器级快捷键；需要 Esc 等全局键时，仅在游戏激活状态下处理

### 资源与体积

- 图片、音频、字体放 `public/`，按游戏目录分文件夹；只在进入该游戏时加载
- 素材优先程序化生成（Canvas / CSS / SVG）；引入第三方素材必须记录来源与许可，禁止使用受版权保护的角色、标志或音源
- 单个游戏的首包体积与资源总量在上线前用构建体积报告核对；超出预算时先压资源，不改玩法

### 性能门禁

- 每个游戏在 `GAME_PIPELINE.md` 记录目标机型与目标帧率；实现阶段结束时至少完成一次实测
- 低端近似：DevTools CPU 降速 ≥4 倍下仍达到目标帧率；掉帧点必须有记录与后续动作
- 降级档只降表现（粒子数量、纹理尺寸、阴影），不改变判定、碰撞与数值

### 可玩性验收

- 实现完成的判定是"能玩"，不是"能渲染"：从头玩到结束、再重开一次、暂停与返回大厅各走一遍
- 覆盖必要状态：加载中、失败、暂停、重开、无权限（若涉及）、空数据（若涉及榜单 / 存档）
- 玩法改动后必须重玩受影响关卡，确认难度与引导未回退

---

<!-- include: shared/frontend/advisory.md -->

## 推荐目录结构

<!-- include: shared/common/structure-preamble.md -->

```text
project-root/
├── public/
│   ├── data/games.js          # 大厅清单
│   └── assets/<slug>/         # 各游戏资源
├── src/
│   ├── components/
│   │   ├── ui/                # shadcn/ui 组件（复制进来，可定制）
│   │   └── layout/            # 大厅与游戏外壳布局
│   ├── games/<slug>/
│   │   ├── logic/             # 纯规则与状态机（可单测）
│   │   ├── use<Game>.ts       # React 适配层：输入、帧循环、清理
│   │   ├── <Game>Page.tsx     # 页面：布局、HUD、弹层
│   │   └── data/              # 关卡、词表、配置
│   ├── pages/                 # 大厅与游戏容器页
│   ├── router/                # 路由与清单映射
│   ├── stores/                # Zustand（跨页面共享状态）
│   ├── hooks/                 # 通用 Hooks（useXxx）
│   ├── lib/                   # 清单元数据、存储封装、工具函数
│   ├── types/                 # TypeScript 类型定义
│   ├── styles/globals.css     # Tailwind CSS 4 @theme + shadcn 变量
│   ├── App.tsx
│   └── main.tsx
├── components.json            # shadcn 配置
├── GAME_PIPELINE.md           # 制作进度与证据（随项目提交）
├── index.html
├── package.json
├── vite.config.ts
└── tsconfig.json
```

---

## 前端规则

<!-- include: shared/frontend/react-hooks.md -->

<!-- include: shared/frontend/component-communication-react.md -->

<!-- include: shared/frontend/routing-management-react.md -->

<!-- include: shared/frontend/zustand.md -->

### 样式规则

- 唯一样式引擎为 Tailwind CSS 4；UI 的颜色、间距、圆角、阴影统一使用 Tailwind 工具类或 shadcn CSS 变量，禁止硬编码
- 组件变体统一用 `class-variance-authority`，类名合并统一用 `cn()`
- 游戏画布内的配色来自该游戏自身的风格规范，不引用 UI token；两者边界写在游戏目录说明中
- 禁止 inline style（动态数值除外，且必须集中在一处）；禁止硬编码颜色值
- 响应式遵循移动优先；游戏画面至少覆盖桌面与窄屏两个视口，按钮与 HUD 不重叠安全区

<!-- include: shared/frontend/component-rules.md -->

<!-- include: shared/frontend/contract-type-rules.md -->

<!-- include: shared/frontend/code-organization.md -->

---

## 测试规则

<!-- include: shared/frontend/pre-commit-regression.md -->

### 游戏规则测试

- `logic` 层的关键规则（计分、胜负、碰撞、状态流转、随机种子的确定性）必须有自动化测试；改规则先补测试再改实现
- 引擎与渲染层不追求单测覆盖，但必须通过可玩 smoke test：完整一局、暂停恢复、重开、返回大厅
- 随机性可复现：测试与回放使用注入的种子，禁止在规则里直接用 `Math.random()`

<!-- include: shared/frontend/general-requirements.md -->

<!-- include: shared/frontend/frontend-testing-minimal.md -->

<!-- include: shared/external-dependencies.md -->

<!-- include: shared/no-test-fallback.md -->

<!-- include: shared/application/anti-patterns.md -->

---
