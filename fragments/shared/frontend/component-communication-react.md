### 组件通信规范
- 父传只读 Props，子用 `onXxx` 回调。双向绑定用受控组件（value + onChange），禁止改 Props。
- 跨级首选 Zustand，其次 React Context。兄弟间经共同父组件或 Zustand 中转。
