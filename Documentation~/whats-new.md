---
uid: whats-new
---

# What's New

This section contains information about new features, improvements, and issues fixed.

For a complete list of changes made, refer to the **Changelog** page.

The main updates in this release include:

## [4.0.0-pre.1] - 2026-12-08

### Changed

- The minimum supported Unity version is now **7000.0.0b1** (previously 6000.3 LTS). Unity 7 moves the UI Toolkit controls, such as `Button`, into the built-in module `com.unity.modules.uielementscontrols`, and the package now declares that module as a dependency. No 6000.x editor ships the module, so the package no longer resolves there. App UI 3 stays the version for Unity 6000.3 to 6000.7. The package manifest declares `"unity": "7000.0"` and `"unityRelease": "0b1"`, the first Unity 7 build that ships the module, and the CI editor matrix (validation, API validation, preview APV, project tests and visual regression) now covers Unity 7 editors only.
- `LocalizedTextElement` and the elements that derive from it, such as `Text`, `Heading` and `Link`, no longer bubble the `ChangeEvent<string>` UI Toolkit sends when their text is rewritten, and send none when an element with no text is attached. Relabeling a `Radio` no longer reads as its `RadioGroup` value changing. A callback registered on the element itself still runs.
- The package declares the built-in module `com.unity.modules.imgui`. Its runtime code uses IMGUI types such as `GUIUtility` and `Event`, and until now it got the module through `com.unity.modules.uielements`, which stops depending on it in Unity 7.
- TextMateLib is now pinned to v0.2.4, and its native plugins are rebuilt from that tag in CI.

### Fixed

- `AsyncRelayCommand<T>.Execute` takes `object?`, matching `ICommand`, so it no longer raises CS8767 on newer editors.
- `Draggable` now measures the pointer's movement against its drag `threshold` in panel pixels instead of in the pointer's position units. On a world-space panel, an XR controller's position is in world units, about 100 pixels each, so a drag only started after about 400 pixels of movement: `TouchSlider` drags rarely started, and a `Slider` thumb couldn't be dragged, only moved by pressing where it should go. On a world-space panel, both ends of the movement are now mapped into the UI Document root's space, which carries the panel's pixels-per-unit scale. A screen-space panel is unchanged: the pointer's position is in panel pixels there, so a `scale` set on its document root does not change the threshold. A target that moves after the press, such as a `VuMeter` marker, or that is drawn with a `scale`, such as a `CanvasNode` in a zoomed `Canvas`, still starts a drag after 4 panel pixels.
- Menus (including `Dropdown` lists), popovers and modals using `OutsideClickStrategy.Pick` no longer close when a press targets an element inside them but its position picks something else. With an XR controller on a world-space panel shared by several `UIDocument`s, the position could pick an element of another document, so a `Dropdown` list closed on the press and the item was never selected. The outside-click check now trusts the event target before picking by position. With `OutsideClickStrategy.Pick`, a press on a popover's modal backdrop or on a modal's backdrop now counts as outside, as it already did for menus.
- Marked every App UI type that holds static state with `[NoAutoStaticsCleanup]`, so Unity 6.5 and later no longer log UAL0010 and UAL0013 warnings when domain reload is off. Older editors get an internal stand-in for the attribute.
- Added the missing `ScriptedImporter` block to 120 `.uss` and `.uxml` metas, which Unity 6.6 and later reported as "below the supported minimum (2)".
- `NumericProperty<TValue, TField>` now carries `[UxmlElement]`, so UI Builder no longer warns that it has `[UxmlAttribute]` members without one.
- The Package Manager warning about AI agent skills now names a local or embedded source correctly, instead of "the '' registry", and appears once per editor session.
- `TextField` and `SearchBar` no longer send a `ChangeEvent<string>` to their value listeners when the field is attached to a panel, or when its suffix or a text element in its leading or trailing slot changes. The suffix label added in 3.0 sent one on attach, which put `com.unity.behavior`'s Blackboard in a rename loop.
- The vendored TextMateLib bindings compile on editors whose `string.IsNullOrEmpty` has no nullable annotation, which failed with CS8604 where warnings are errors. TextMateLib is now pinned to v0.2.3.
- The package no longer names `IMGUIContainer` in its runtime assembly. Unity 7 moves that type from `UnityEngine.UIElements` to the editor-only `UnityEditor.UIElements`, which a runtime assembly cannot reference. `VisualElementExtensions.GetExclusiveRootElement` now recognizes the container by its type name, so it compiles before and after the move.
- Web builds no longer fail at link with "undefined symbol: \_embind\_\*" on Unity 6000.6 and later (WebAssembly 2023). The WebGL TextMateLib plugin no longer carries its unused JavaScript bindings. TextMateLib is now pinned to v0.2.4. (UUM-164351)

### Removed

- `ValueOutOfRangeException` and `VisualElementNotFoundException` no longer have private formatter-serialization constructors, which newer editors flag as obsolete (SYSLIB0051).

