# 设计与组件规则的唯一事实来源。
# 颜色、主题、字体、风格关键词当前为内置基线值：首次界面任务前按产品品牌定制，完成后把 meta.status 改为「已定制」
# status 为「已定制」后 use-ai-rule 重新生成不再覆盖本文件；结构契约与定制流程见界面子规则的设计系统小节
# 该文件面向人和 AI 共同使用：可读、可解析、非可执行、易于比对。
# 技术栈：Vue 3 + TypeScript + Element Plus + ECharts + Pinia

meta:
  name: "企业级应用设计系统"
  version: "2.0.0"
  status: "基线待定制"
  owners:
    - "design"
    - "frontend"
  tech_stack:
    styling: "Element Plus SCSS + CSS 变量（唯一样式引擎）"
    icons: "Element Plus Icons（@element-plus/icons-vue，唯一图标库，尺寸 18-24px）"
    charts: "ECharts + vue-echarts（唯一图表库）"
    state_global: "Pinia（跨组件全局状态）"
    state_local: "Vue Composition API（ref、reactive、computed）"
