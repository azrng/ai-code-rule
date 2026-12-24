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
- 存档、设置与进度统一走项目的存储封装（如 `src/lib/storage.ts` 的 `safeGet` / `safeSet`），禁止在游戏页面里直接读写 `localStorage` / `IndexedDB`
- 新游戏的键名用 `buildGameKey(slug, field)`（`app_game_<slug>_<field>`）；与旧静态页互通的既有游戏沿用其历史裸键，重命名会导致双线存档不通
- 存储不可用（隐私模式、配额）时静默降级为不持久化，功能不中断；读取时对坏值与旧结构兜底，损坏存档不得白屏

### 设计系统

<!-- include: shared/ui/design-system-liveness.md -->
- 大厅、菜单、设置、结果页等 UI 使用 `design-system.yaml` 的 token 落地（`@theme` 与 shadcn 变量）；不得硬编码颜色 / 间距 / 圆角 <!-- if-feature: design-system -->
- 大厅、菜单、设置、结果页等 UI 使用项目现有主题与样式资源；不得硬编码颜色 / 间距 / 圆角 <!-- unless-feature: design-system -->
- 每个游戏自带一套配色（含 Canvas 与 DOM 表现层），集中在游戏目录的样式常量里，不强制套用 UI token；同一游戏内两套取值的边界写在游戏目录说明中
- 游戏配色集中为具名常量（页头样式常量或 `style tokens` 文件），新增取值先加常量再引用，禁止在 JSX 里零散出现新的色值

<!-- include: shared/ui/spec-lock.md -->

<!-- include: shared/application/tech-choice.md -->

---

## 阶段 2 起的游戏实现

**入场要求**：阶段 1 玩法创意与设计已确认（试验按游戏规则豁免）；核心循环的灰盒验证通过后，才进入表现层实现

<!-- include: shared/ui/prototype-workflow.md -->

### 单游戏结构

- 每个游戏一个目录：`games/<slug>/`，与大厅清单、路由登记一一对应
- 三件套职责固定：
  - `logic.ts`：纯规则与状态机，不依赖 React / DOM；可直接被 node 断言
  - `useXxx.ts`：React 适配层，负责输入、帧循环、订阅、存档读写与清理
  - `XxxPage.tsx`：布局、HUD、弹层与路由参数，不写规则
- `logic.ts` 允许依赖纯工具函数与存储键构造（如 `@/lib/storage` 的 `buildGameKey`），但不得在其中做 IO 或持有页面状态
- 随机数集中在 `logic.ts` 的生成函数里。需要可复现（回放、模拟、关键测试）时注入种子（参考 `shanghai-monopoly/src/game/random.ts`）；测试断言不得依赖未固定的随机结果
- 页面统一用 `GameShell` 包裹，获得返回按钮与文档标题切换，不各自重写返回逻辑
- 新增游戏必须同步三处登记：`public/data/games.js` 清单、`lib/catalog.ts` 的图标 / 分类 / 卡片配色、`PlayPage.tsx` 的 `GAME_PAGES` 与 `CONVERTED_GAMES`；页面一律 `lazy()` 按需加载，缺一处即视为未接入

### 标杆实现

改动或新建游戏前，先读对应的现有实现对齐写法，不另立风格：

| 类型 | 参考 | 学什么 |
|------|------|--------|
| 标准三件套（DOM） | `games/minesweeper/` | `logic.ts` 零 UI 依赖、`useXxx` 管状态与存档、页面集中样式常量 |
| 帧循环 + 最高分 | `games/snake/` | `requestAnimationFrame` 时间累积、补走步数上限、存档只增不减 |
| Canvas 命令式渲染 | `games/breakout/` | 模拟核心原地推进、canvas 每帧直读、dpr 缩放与坐标换算 |
| 声音与特效拆分 | `games/word-duel/` | `useSound` / `effects` 独立层、音频资源按需加载 |
| 大型 3D | `shanghai-monopoly/` | 多模块拆分、种子随机、node 规则测试 |

### 游戏主循环

- 使用 `requestAnimationFrame` 驱动；逻辑按固定步长累加推进，单帧补走设上限（掉帧后不追帧卡死），渲染按当前帧插值
- 页面不可见（`visibilitychange`）、窗口失焦、路由离开、Esc 暂停时停止循环与音频；恢复时按暂停时刻续算，不补算离屏时间
- 卸载时必须清理：`requestAnimationFrame`、定时器、事件监听、音频节点、Web Worker
- 禁止在循环里创建对象 / 闭包 / 数组导致的每帧分配；高频路径上的临时对象复用
- Canvas 游戏：模拟状态用 ref 持有、原地推进，只把 UI 需要的最小状态镜像进 React state，避免每帧重渲染

### 输入

- 键盘、触摸、指针统一收敛到输入层，游戏逻辑只消费语义化意图（左 / 右 / 确认 / 取消），不直接读键码
- 核心流程必须可仅用键盘完成，焦点可见；移动端触达区不小于 44px（棋盘类格子可压缩间距，但不小于 32px）
- 不劫持浏览器级快捷键；需要 Esc 等全局键时，仅在游戏激活状态下处理

### 资源与体积

- 图片、音频、字体放 `public/`，按游戏目录分文件夹；只在进入该游戏时加载
- 素材优先程序化生成（Canvas / CSS / SVG）；引入第三方素材必须记录来源与许可，禁止使用受版权保护的角色、标志或音源
- 单个游戏的首包体积与资源总量在上线前用构建体积报告核对；超出预算时先压资源，不改玩法

### 性能门禁

- 帧率、首屏可玩时间、包体上限与游戏内容规模直接相关，不设全局统一数值：每个游戏在 `GAME_PIPELINE.md` 按自身玩法与目标平台声明目标，实现阶段结束时至少完成一次实测
- 低端近似：DevTools CPU 降速（按游戏复杂度取 4 倍或以上）用于开发排查，发布前须在声明的目标平台真机实测达标，模拟与真机数据分列；掉帧点必须有记录与后续动作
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
│   └── <slug>/ 或 assets/<slug>/ # 各游戏图片与音频资源
├── src/
│   ├── components/
│   │   ├── ui/                # shadcn/ui 组件（复制进来，可定制）
│   │   ├── common/            # 通用组件（GameShell 等）
│   │   └── layout/            # 大厅布局
│   ├── games/<slug>/
│   │   ├── logic.ts           # 纯规则与状态机（可被 node 直接断言）
│   │   ├── use<Game>.ts       # React 适配层：输入、帧循环、存档、清理
│   │   ├── <Game>Page.tsx     # 页面：布局、HUD、弹层（用 GameShell 包裹）
│   │   ├── components/        # 该游戏专属子组件（复杂时）
│   │   └── data.ts / words.ts # 关卡、词表、配置
│   ├── pages/                 # 大厅与游戏路由分发（PlayPage 的 GAME_PAGES）
│   ├── router/                # 路由定义
│   ├── stores/                # Zustand（跨页面共享状态）
│   ├── hooks/                 # 通用 Hooks（useXxx）
│   ├── lib/                   # 清单元数据 catalog.ts、storage.ts、工具函数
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

- 唯一样式引擎为 Tailwind CSS 4；大厅与 UI 的颜色、间距、圆角、阴影统一使用 Tailwind 工具类或 shadcn CSS 变量
- 组件变体统一用 `class-variance-authority`，类名合并统一用 `cn()`
- 游戏表现层配色由该游戏自带，集中为具名常量（页头样式常量或 `style tokens` 文件），新增取值先加常量再引用
- 禁止 inline style（动态数值除外，且必须集中在一处）
- 响应式遵循移动优先；游戏画面至少覆盖桌面与窄屏两个视口，按钮与 HUD 不重叠安全区

<!-- include: shared/frontend/component-rules.md -->

<!-- include: shared/frontend/contract-type-rules.md -->

<!-- include: shared/frontend/code-organization.md -->

---

## 测试规则

<!-- include: shared/frontend/pre-commit-regression.md -->

### 游戏规则测试

- `logic.ts` 必须可被 node 直接断言（不改源码即可导入）；涉及计分、胜负、碰撞、状态流转、存档解析的规则改动，先补断言再改实现
- 规则测试用 `node --test` + `tsx` 直跑 `.test.mjs`（参考 `npm run test:shanghai` 的接线）；不要求每个游戏都建测试目录，但关键规则改动必须留回归
- 随机性：测试断言不得依赖未固定的随机结果；需要稳定断言时注入种子或只断言不变量（范围、唯一性、连通性）
- 引擎与渲染层不追求单测覆盖，但必须通过可玩 smoke test：完整一局、暂停恢复、重开、返回大厅

<!-- include: shared/frontend/general-requirements.md -->

<!-- include: shared/frontend/frontend-testing-minimal.md -->

<!-- include: shared/external-dependencies.md -->

<!-- include: shared/no-test-fallback.md -->

<!-- include: shared/application/anti-patterns.md -->

---
