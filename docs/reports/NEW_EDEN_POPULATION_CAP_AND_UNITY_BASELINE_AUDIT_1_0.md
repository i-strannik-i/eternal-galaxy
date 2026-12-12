# New Eden Population Cap & Unity Baseline Audit 1.0

**Date:** 12 December 2026  
**Base:** `integration/eternal-galaxy-unified-review`  
**Base SHA:** `11f31edb706f27e01f460fdd9008d75b41007b4d`  
**Branch:** `fix/new-eden-population-cap-and-baseline-audit-1-0`  
**Status:** source/documentation corrections committed; Unity runtime validation still required.

## 1. Approved population invariant

Decision EG-020 is recorded in `DECISIONS.md`:

- New Eden has at most **1,000 NPCs across the entire planet**.
- This is a global sum across cities, settlements, rural/mobile groups and all other planetary population categories.
- No city or settlement allocation has been approved.
- Earlier city ranges (35,000–400,000) and the 637,380–1,091,650 network envelope are obsolete and must not be used.

`CITY_POPULATION_FRAMEWORK_0_1.md` has been corrected accordingly. The eight-city/five-settlement network remains a design proposal; it does not approve the network or population distribution.

## 2. UnityValidation.cs source corrections

The following source-level defects were corrected:

1. Removed the duplicate `CheckPreview(BasePreview, ...)` call.
2. Changed required-component lookup to search the complete scene hierarchy, including inactive children, rather than root GameObjects only.
3. Moved `Validate()` before Windows Player build creation, so invalid scenes/imported terrain fail before an expensive build is attempted.

The Windows scene list and its first diagnostic Preview scene were deliberately left unchanged. The correct production/diagnostic startup contract must be decided and verified separately; a successful Preview Player is not evidence that the `ArrivalTitle → PlanetStart` gameplay route works.

## 3. Remaining Unity build concern

`NewEdenAndroidBuild.Build()` still changes global `EditorUserBuildSettings` and `PlayerSettings` values (Android build system, bundle mode, product/company names, application identifier, version, minimum SDK, architecture and scripting backend) without restoring them.

This needs a separate safe change using supported Unity APIs and a `try/finally` restoration strategy, followed by Editor validation. It was not changed in this pass because the exact getter/setter compatibility must be confirmed against the project's pinned Unity API before editing.

## 4. CI and runtime evidence

On base HEAD `11f31edb706f27e01f460fdd9008d75b41007b4d`, the reviewed Unity Windows, Android Offline and New Eden Topology workflow runs all reported FAILURE. Job logs could not be retrieved through the available GitHub connector, so the root cause remains unknown. Do not attribute these failures to source code without logs.

Unity Baseline Validation 1.0 was blocked because the disposable project copy had write-denying NTFS ACLs on directories Unity needed to initialize. This does not establish incompatibility with Unity 6000.7.0f1.

No Unity Editor, scene, Play Mode, Windows Player, Android ARM64/IL2CPP or physical-device test was run during this audit. Source corrections are not runtime verification.

## 5. Next gates

1. Re-run Unity 6000.7.0f1 import/compilation in a writable disposable copy.
2. Open all five validation scenes and verify component requirements and missing scripts.
3. Run both topology Preview scenes and terrain import checks.
4. Verify `ArrivalTitle → PlanetStart` independently from the diagnostic Preview Player.
5. Repair Android build-setting isolation after confirming API compatibility.
6. Re-run all three CI workflows and retain their job logs.
7. Test Android ARM64/IL2CPP on a physical device.

No PR was created and no merge was performed.
