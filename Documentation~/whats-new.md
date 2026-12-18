---
uid: whats-new
---

# What's New

This section contains information about new features, improvements, and issues fixed.

For a complete list of changes made, refer to the **Changelog** page.

The main updates in this release include:

## [3.0.1] - 2026-12-18

### Fixed

- Entering and exiting Play Mode no longer recompiles scripts twice when the active App UI settings have Editor Only enabled, for example with the Sentis package installed. App UI now waits for Edit Mode before it adds or removes the `APP_UI_EDITOR_ONLY` define, instead of changing it while Play Mode runs and having the Editor revert it on exit.
- Typos in the Navigation Graph destination tooltips ("Whether or not to") and in the Drag And Drop sample story ("from other panels").
- `App UI - Editor 7 Dark.tss` and `App UI - Editor 7 Light.tss` now take their surfaces from Unity 7's editor skin, so they read darker than the Editor themes instead of nearly the same. Editor 7 Dark cards and raised surfaces are `[#323232](https://github.com/Unity-Technologies/unity-app-ui/issues/323232)` and fields `[#232323](https://github.com/Unity-Technologies/unity-app-ui/issues/232323)`. Editor 7 Light surfaces are `#d7d7d7` and fields `#f5f5f5`.
- Web builds with "Enable Native C/C++ Multithreading" no longer fail to link with "--shared-memory is disallowed by parseRawGrammar.cpp.o". The WebGL TextMateLib plugin is now compiled with `-pthread`, so the same archive links into single-threaded and multithreaded Web builds.

