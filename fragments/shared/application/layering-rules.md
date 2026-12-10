### 分层边界规则
- `View → ViewModel → Service → Repository → Model`：View 负责展示，ViewModel 负责状态与命令编排，Service 负责业务逻辑，Repository 负责数据访问边界，Model 负责领域数据表达
- View 只负责展示，不承载业务逻辑
- ViewModel 负责状态管理、命令触发、调用 Service 与处理用户可见结果
- Service 负责业务逻辑、流程编排和规则校验，不直接操作 View
- Repository 是数据访问边界，具体实现细则见 `infrastructure-AGENTS.md` <!-- if-feature: infra -->
- Repository 是数据访问边界，具体实现细则见项目基础设施实现约定<!-- unless-feature: infra -->
- Model / DTO 负责承载业务数据，不在其中夹带 UI 行为
