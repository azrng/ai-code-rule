# 项目约束、控件布局和初始化顺序

### 1. Establish the project constraints

1. Inspect the solution/project, target framework, language, nullable setting, package management,
   application startup, and existing build commands.
2. Identify whether the app targets modern .NET or .NET Framework. Preserve its current family
   unless migration is requested.
3. Read the complete partial-file set and `.resx` for every affected Form/UserControl before
   editing. Check base classes and nearby controls for repository conventions.
4. If the defect is designer-specific, record the exact load/serialization error and determine
   whether the problem occurs before making broad changes.

### 2. Plan the serialization boundary

1. Classify each change as serialized UI state or runtime behavior.
2. Put only designer-representable state in `InitializeComponent`.
3. Put conditional setup, dynamic content, data loading, conversions, validation, and service
   interaction in the main partial class or another runtime type.
4. Prefer the smallest designer diff. Do not reorder or reformat the whole generated file.
5. If editing generated code is avoidable, use the Designer or a runtime initialization method
   instead. If direct editing is necessary, follow the existing generated shape exactly.

### 3. Implement the UI structure

For new or substantially revised layouts:

- Prefer `TableLayoutPanel`, `FlowLayoutPanel`, `SplitContainer`, and nested UserControls over
  brittle absolute positioning.
- Divide complex screens into small layout regions. Avoid a single oversized grid.
- Prefer `AutoSize` for caption/single-line rows and columns, `Percent` for expandable content,
  and `Absolute` only for genuinely fixed-size content.
- Preserve the existing form's `AutoScaleMode`. For new forms, choose scaling deliberately based
  on the project conventions rather than copying coordinates from another DPI.
- Ensure an autosized child container participates in the full sizing chain; a fixed-height
  `Panel` or `GroupBox` inside an autosized row can still clip its contents.
- Set meaningful minimum sizes where a resizable or localized dialog could otherwise become
  unusable.
- Keep localized UI text in the project's resources and allow labels/buttons to grow.

For dialogs:

- Set `AcceptButton`, `CancelButton`, and appropriate `DialogResult` values.
- Validate the form as a whole when submitting. Do not trap users in a field by canceling every
  focus change.
- Dispose modal forms according to the project's ownership pattern.
