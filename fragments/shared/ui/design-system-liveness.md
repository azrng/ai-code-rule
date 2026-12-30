#### 设计系统基线与定制 <!-- if-feature: design-system -->
- `design-system.yaml` 中的颜色、主题、字体、风格关键词默认是内置基线，按产品品牌定制后才是本项目的规范 <!-- if-feature: design-system -->
- `meta.status` 为「基线待定制」时，首次界面任务前必须先完成定制，并把 `meta.status` 改为「已定制」： <!-- if-feature: design-system -->
  - 已有产品资料（VI / 品牌色 / 设计稿）：按资料更新 token 与主题策略 <!-- if-feature: design-system -->
  - 仓库已有样式实现：从现有代码反向提炼产品 token 回填 `design-system.yaml`，不强行套用基线值 <!-- if-feature: design-system -->
  - 资料缺失：先向用户询问品牌色、明暗主题、密度等偏好，禁止把基线色默认当作产品主色 <!-- if-feature: design-system -->
- `meta.status` 为「已定制」后，`use-ai-rule` 重新生成会保留本地 `design-system.yaml` 不覆盖；定制后忘记改状态，下次生成会被基线覆盖 <!-- if-feature: design-system -->
- `meta.tech_stack` 与界面子规则声明的技术栈不一致（如规则为 Tailwind + shadcn/ui 而文件仍是 React + Ant Design 旧基线，或基线组件库与项目实际引用的组件库不同）时，该文件视为过期基线：框架 / 组件库专属章节（组件主题映射、状态管理、构建环境变量、前端端口）一律不适用，仅可参考与框架无关的色彩 / 间距 token；先按上述定制流程重建或用 `use-ai-rule` 重新生成正确技术栈的基线再开始界面任务，并把不一致作为待确认项提请用户 <!-- if-feature: design-system -->
- 技术栈级更换（框架 / 组件库 / UI 范式替换）任务的收口必做：同步重建 `design-system.yaml` 的框架专属章节——重命名 `default_ports` 端口键、重写组件库原则、同步 `usage.read_order` 的主题文件路径，并与部署配置（Dockerfile `EXPOSE`、Compose / chart 映射）实测值交叉核对一致；已定制文件不会被 `use-ai-rule` 重新生成覆盖，栈更换后必须手动完成本项，不得留到下次界面任务才暴露 <!-- if-feature: design-system -->
- 调整 token 先改 `design-system.yaml`，再同步声明的样式、主题或图表资源，最后改界面。验收时核实资源路径存在、组件实际引用的颜色与字体等符合声明，不能只改 `meta.status` <!-- if-feature: design-system -->
- 语义 token 的命名、分层与「token → 实现资源 → 组件」引用管线属于结构契约：可以改值、增删 token，不得另建平行 token 体系或在界面绕过 token 硬编码 <!-- if-feature: design-system -->
#### 项目主题与样式 <!-- unless-feature: design-system -->
- 以现有主题、样式资源和组件库的语义 token 为准。把确认的视觉取值同步到已有资源，避免新增平行 token 体系。 <!-- unless-feature: design-system -->
