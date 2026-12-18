---
uid: whats-new
---

# What's New

This section contains information about new features, improvements, and issues fixed.

For a complete list of changes made, refer to the **Changelog** page.

The main updates in this release include:

## [4.0.0-pre.3] - 2026-12-18

### Fixed

- Entering and exiting Play Mode no longer recompiles scripts twice when the active App UI settings have Editor Only enabled, for example with the Sentis package installed. App UI now waits for Edit Mode before it adds or removes the `APP_UI_EDITOR_ONLY` define, instead of changing it while Play Mode runs and having the Editor revert it on exit.
- `CheckboxCheckedTokenTests` and `DropdownTests.ItemDescription_ReadsTextSecondary_AtTheSmStep` no longer fail in a standalone player. They read the package's USS source off disk, which a player build does not ship, so all 46 cases failed with "Could not locate" on the Unity trunk package promotion. They now carry the `IgnoreInPlayer` condition, like the other tests that read the USS source.
- Typos in the Navigation Graph destination tooltips ("Whether or not to") and in the Drag And Drop sample story ("from other panels").
- Web builds with "Enable Native C/C++ Multithreading" no longer fail to link with "--shared-memory is disallowed by parseRawGrammar.cpp.o". The WebGL TextMateLib plugin is now compiled with `-pthread`, so the same archive links into single-threaded and multithreaded Web builds.

