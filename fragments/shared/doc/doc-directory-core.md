### 文档目录约定

- 新项目、多模块项目按业务模块和功能拆分，禁止按技术层拆分。新功能在同模块成对创建 `doc/requirements/<module>/<feature>.md` 和 `doc/design/<module>/<feature>.md`。
- `doc/index.md` 只导航模块、功能、状态、路径和关联。`doc/requirements/index.md` 维护项目目标、范围、模块和需求索引。`doc/design/index.md` 维护导航和整体设计状态，`doc/design/architecture.md` 只记跨模块架构、公共数据流、技术决策与约束。
- `doc/contracts/<module>.md` 按需作跨模块索引、补充说明或补登已有契约。阶段 0 新契约草案放 `doc/contracts/<module>/<feature>.md`，落地后以代码或共享 Schema 为准。
- 新文档 YAML front matter 至少含 `doc_id`、`doc_type`、`module`、`status`、`last_updated` 和关联文档路径。需求、设计、契约草案分别用稳定的 `REQ-`、`DES-`、`CON-` 编号互链。
- 状态限 `draft`、`in-review`、`approved`、`superseded`。草稿和评审稿仅经用户明确确认后由当前会话改为 `approved`，禁止自行批准，收尾列出待确认文档。对应需求、设计和新增契约草案全部 `approved` 才能进入阶段 1。
- 已批准内容发生业务或技术变更先退回 `in-review`，重新确认后再批准。旧 `confirmed` 视同 `approved`，下次内容变更同样送审，不单独迁移。
- 仅单模块小项目的未迁移旧文档可暂用单文件。超过约 300 行、跨业务模块或任务通常只需局部内容，任一即须拆分。旧入口 `doc/requirement.md`、`doc/design/设计文档.md` 按模块和功能切分并更新索引后，只留迁移说明和链接。
