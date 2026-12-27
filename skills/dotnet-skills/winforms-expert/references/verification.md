# DPI、可用性、无障碍与验证步骤

### 6. Check usability and accessibility

- Set logical `TabIndex` order and verify keyboard-only traversal.
- Add unambiguous mnemonics where the product uses them.
- Set meaningful accessible names/descriptions for actionable controls when labels or context do
  not already provide them.
- Verify default focus, accept/cancel behavior, resizing, clipping, and localized text growth.
- Check at the DPI/theme combinations relevant to the change. System colors adapt to theme;
  hard-coded colors and owner-drawn controls do not.
- For owner drawing, `DataGridView`, icons, and custom painting, verify contrast in every supported
  theme rather than assuming dark-mode adaptation.

### 7. Validate in increasing-cost order

1. Re-read the designer diff and confirm every statement is serialization-safe and every referenced
   field/handler exists in the correct partial class.
2. Discover and run the repository's narrowest task-specific validation script or test when one is
   present. A generic build does not replace a designer/layout/binding validator.
3. Run the repository's smallest applicable restore/build/analyzer command. Use Visual Studio
   MSBuild when the project type or .NET Framework dependencies require it.
4. Run any remaining relevant automated tests.
5. Launch the affected UI when possible and exercise creation, load, resize, keyboard navigation,
   binding, async/error paths, and close/disposal behavior.
6. When Visual Studio with a compatible WinForms Designer is available:
   1. Open every changed Form/UserControl in the Designer.
   2. Confirm the design surface, toolbox integration, property grid, component tray, and inherited
      controls load without errors.
   3. Make a harmless reversible property change, save, close, reopen, and confirm the designer can
      serialize and reload the component.
   4. Revert only the harmless validation change, not the requested implementation.
   5. Build again after the serialization round trip.
