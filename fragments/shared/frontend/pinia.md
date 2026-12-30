### Pinia 状态管理规范
- 在 `src/stores/` 按业务域用 `defineStore` 定义。state 存数据，getters 做同步计算，actions 负责异步和所有状态修改，禁止组件直接改 state。
