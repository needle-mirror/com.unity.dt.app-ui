---
uid: whats-new
---

# What's New

This section contains information about new features, improvements, and issues fixed.

For a complete list of changes made, refer to the **Changelog** page.

The main updates in this release include:

## [2.3.4] - 2026-12-14

### Fixed

- `Draggable` now measures the pointer's movement against its drag `threshold` in panel pixels instead of in the pointer's position units. On a world-space panel, an XR controller's position is in world units, about 100 pixels each, so a drag only started after about 400 pixels of movement: `TouchSlider` drags rarely started, and a `Slider` thumb couldn't be dragged, only moved by pressing where it should go. On a world-space panel, both ends of the movement are now mapped into the UI Document root's space, which carries the panel's pixels-per-unit scale. A screen-space panel is unchanged: the pointer's position is in panel pixels there, so a `scale` set on its document root does not change the threshold. A target that moves after the press, or that is drawn with a `scale`, still starts a drag after 4 panel pixels.
- Menus (including `Dropdown` lists), popovers and modals using `OutsideClickStrategy.Pick` no longer close when a press targets an element inside them but its position picks something else. With an XR controller on a world-space panel shared by several `UIDocument`s, the position could pick an element of another document, so a `Dropdown` list closed on the press and the item was never selected. The outside-click check now trusts the event target before picking by position. With `OutsideClickStrategy.Pick`, a press on a popover's modal backdrop or on a modal's backdrop now counts as outside, as it already did for menus.

### Changed

- TextMateLib is now pinned to v0.2.4, and its native plugins are rebuilt from that tag in CI.

