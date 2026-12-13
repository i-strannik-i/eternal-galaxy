# New Eden Population Cap & Unity Baseline Audit 1.0

**Date:** 12–13 December 2026  
**Base:** `integration/eternal-galaxy-unified-review`  
**Base SHA:** `11f31edb706f27e01f460fdd9008d75b41007b4d`  
**Branch:** `fix/new-eden-population-cap-and-baseline-audit-1-0`  
**Status:** population decision and source corrections committed; Unity runtime validation still required.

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

## 3. Android build settings isolation — source fix committed

`Assets/Editor/World/NewEdenAndroidBuild.cs` now snapshots every global setting it changes before applying the temporary Android build configuration:

- Android build system and APK/AAB mode;
- product and company names;
- Android application identifier;
- bundle version;
- Android minimum SDK and target architectures;
- Android scripting backend.

The build operation is enclosed in `try/finally`. The previous values are restored in reverse order whether BuildPipeline reports a failed build or throws an exception. Scene preflight remains before the temporary settings are changed.

The getter/setter API pattern was checked against Unity 6000.0 scripting API documentation for `PlayerSettings.GetApplicationIdentifier(NamedBuildTarget)`, `GetScriptingBackend(NamedBuildTarget)`, and `EditorUserBuildSettings.buildAppBundle`. This is API-documentation review, **not** a successful compile against the installed project editor. The pinned project editor is Unity `6000.0.77f1`; compilation and execution remain mandatory gates.

No claim is made that every possible Unity Editor side effect of `BuildPipeline.BuildPlayer` is isolated. The patch restores the explicit global settings modified by this method.

## 4. CI and runtime evidence

On base HEAD `11f31edb706f27e01f460fdd9008d75b41007b4d`, the three reviewed workflow runs reported FAILURE:

| Workflow | Run ID | Job ID | Job steps |
|---|---:|---:|---|
| Unity validation and Windows x64 Player | `48770793847` | `149934096348` | Empty step list |
| New Eden Offline Android APK | `48770793960` | `149934096988` | Empty step list |
| New Eden topology validation | `48770793887` | `149934097208` | Empty step list |

The workflow definitions were also inspected on the same integration base:

- `.github/workflows/unity-validation-windows.yml`: `windows-player` on `ubuntu-latest`; checkout, then `game-ci/unity-builder@v4` targeting `StandaloneWindows64` with Unity `6000.0.77f1`, then artifact upload.
- `.github/workflows/new-eden-offline-android.yml`: `build-android` on `ubuntu-latest`; disk cleanup/check, checkout with LFS, `game-ci/unity-builder@v4` targeting Android with Unity `6000.0.77f1`, APK manifest/ARM64 verification, then artifact upload.
- `.github/workflows/new-eden-topology.yml`: `topology-data-validation` on `ubuntu-latest`; checkout, Python `3.13`, topology/partition/mask/connectivity scripts and Python unit tests.

The three workflows therefore share the `ubuntu-latest` runner class, but their job steps and workloads differ. The connector returned empty job-step lists for all three jobs. Attempts to download each job log returned Azure `BlobNotFound` (HTTP 404). Therefore the failing phase and root cause remain **unconfirmed**. A common runner/Actions execution issue is a possibility worth checking with usable logs, not a proven diagnosis. These results do not establish a source-code failure, nor do they prove runner provisioning was the cause. Workflow definitions were not changed and no workflow was manually dispatched or rerun.

Unity Baseline Validation 1.0 was blocked because the disposable project copy had write-denying NTFS ACLs on directories Unity needed to initialize. This does not establish incompatibility with Unity 6000.7.0f1.

No Unity Editor, scene, Play Mode, Windows Player, Android ARM64/IL2CPP or physical-device test was run during this audit. Source corrections and API documentation review are not runtime verification.

## 5. Next gates

1. Re-run Unity import/compilation in a writable disposable copy using the agreed Unity 6000.7.0f1 editor.
2. Open all five validation scenes and verify component requirements and missing scripts.
3. Run both topology Preview scenes and terrain import checks.
4. Verify `ArrivalTitle → PlanetStart` independently from the diagnostic Preview Player.
5. Compile and exercise the Android build entry point; verify all snapshotted settings are unchanged after both successful and failed build attempts.
6. Diagnose CI only when usable runner/job logs or other concrete failure evidence are available; do not rerun workflows without authorization.
7. Test Android ARM64/IL2CPP on a physical device.

No PR was created and no merge was performed.
