### 组件通信规范
- 父传 `defineProps` 只读属性，子用 `defineEmits` 声明事件。修改走 v-model 或 emit，禁止改 props。
- 跨级首选 Pinia，其次 `provide` / `inject`。兄弟间经共同父组件或 Pinia 中转。
