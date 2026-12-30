### Composition API 规范
- 必须用 `<script setup lang="ts">`。基础类型用 `ref`，对象用 `reactive`，计算用 `computed`，副作用用 `watch` / `watchEffect`。
- 生命周期用 `onMounted`、`onUnmounted` 等，复用逻辑封装为 `hooks/` 下的 `useXxx`。
