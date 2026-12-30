### 代码组织规范
- 页面、布局、组件、Hook、Store 各自独立文件，一个文件一个主对象，文件名与导出主对象一致。仅本组件使用的局部子组件、紧耦合类型和测试 fixture 例外。
- 组件职责单一。出现多个主组件、props 或状态持续堆叠、无关业务混杂或阅读成本明显上升，须拆成子组件、Hook 或工具函数。
<!-- include: shared/application/comment-discipline.md -->
