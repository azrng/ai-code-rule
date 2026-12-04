# 设计与组件规则的唯一事实来源。
# 颜色、主题、字体、风格关键词当前为内置基线值：首次界面任务前按产品品牌定制，完成后把 meta.status 改为「已定制」
# status 为「已定制」后 use-ai-rule 重新生成不再覆盖本文件；结构契约与定制流程见界面子规则的设计系统小节
# 该文件面向人和 AI 共同使用：可读、可解析、非可执行、易于比对。
# 技术栈：React + TypeScript + Tailwind CSS 4 + shadcn/ui + lucide-react + recharts(仅实际需要时启用) + Zustand
# 设计体系：Tailwind CSS 4 + shadcn/ui；图标 lucide-react；图表 recharts（仅实际需要时启用）。

meta:
  name: "AI 应用设计系统"
  version: "1.1.0"
  last_updated: "2026-11-15"
  status: "基线待定制"
  owners:
    - "design"
    - "frontend"
  tech_stack:
    styling: "Tailwind CSS 4 + shadcn CSS 变量（唯一样式引擎）"
    components: "shadcn/ui（复制式组件，落在 src/components/ui/，基于 Radix UI）"
    variants: "class-variance-authority + clsx + tailwind-merge（shadcn 标配）"
    icons: "lucide-react（唯一图标库，尺寸 16-24px）"
    charts: "recharts（shadcn 原生图表方案，仅实际需要时引入，默认不安装）"
    state_global: "Zustand（跨组件全局状态，含 Agent 会话与消息流）"
    state_local: "React Hooks（组件本地状态）"
