# NEW EDEN — Unity visual audit and implementation log 0.1

**Repository:** `i-strannik-i/eternal-galaxy`  
**Code branch:** `codex/new-eden-p0-visual-pass`  
**Unity version:** `6000.0.77f1`  
**Status:** source audit completed; first visual-development code pass committed; Unity build/device validation pending.

## 1. What was inspected

The active Unity project is in the `codex/new-eden-economy` branch. The documentation-only branch `docs/world-development-1.0` does not contain the Unity source tree, so visual implementation was correctly made in the code branch rather than mixing source changes into the documentation branch.

Inspected:
- `ProjectSettings/ProjectVersion.txt`
- `Packages/manifest.json`
- `Assets/Scenes/PlanetStart.unity`
- `Assets/Scripts/PlanetStart.cs`
- `Assets/Scripts/PlanetStart.Landscape.cs`
- `Assets/Scripts/PlanetStart.Architecture.cs`
- `Assets/Scripts/PlanetStart.Weather.cs`
- `Assets/Scripts/PlanetStart.Settlement.cs`
- `Assets/Resources/Colony/`

## 2. Confirmed project facts

### 2.1 Unity and rendering dependencies

- The project version is Unity `6000.0.77f1`.
- `Packages/manifest.json` contains Unity built-in modules only. It does not declare URP, HDRP, or another Scriptable Render Pipeline package.
- The surface, sky, rain, orbital and atmosphere shader assets are maintained under `Assets/Resources/Colony`.
- The current implementation configures the skybox and lighting at runtime through `RenderSettings`, `Light`, `QualitySettings` and shader globals.

**Decision:** do not migrate the prototype to URP in this pass. First stabilize and profile the existing rendering path; a pipeline migration would affect all current custom shaders and needs a separate tested conversion.

### 2.2 Scene construction

`Assets/Scenes/PlanetStart.unity` is a very small bootstrap scene. Its root object carries the `PlanetStart` component; the playable outpost and environment are assembled procedurally at runtime by partial `PlanetStart` classes.

This means the immediate visual development work belongs in the runtime scene-building code and its Resources, not in an assumed pre-authored Terrain scene.

### 2.3 Existing visual systems

The inspected source already includes:
- a procedural terrain mesh generated from a height function;
- vertex-coloured ground and a ground-cover mesh;
- rock outcrops and procedural conifers;
- a wetland pool;
- modular habitat, workshop, relay, academy, spaceport and settlement structures;
- a custom sky shader and HDR sky resource;
- cloud and surface textures;
- a directional sun, changing time of day and weather;
- rain effects and a colony lighting model.

The terrain mesh currently uses a 105 × 107 vertex grid. The grass pass samples up to 2,600 clump positions before filtering. The main landscape pass places 36 conifers; the settlement pass adds further vegetation. These are source-code counts, not measured GPU or memory budgets.

### 2.4 Known limitations from this audit

- The terrain and structures are generated procedurally at runtime; there is no evidence in the inspected scene file of a sculpted, artist-authored terrain asset.
- The visual code uses many primitive-based modular objects. Their visual quality and draw-call cost must be measured in the running build.
- The project source does not include captured profiling results for representative physical Android devices in the inspected files.
- No Unity Editor build or device test was run as part of this source-only GitHub operation.

## 3. First implementation pass

### 3.1 New source file

Added:

`Assets/Scripts/PlanetStart.VisualDevelopment.cs`

The new partial class adds `BuildVisualDevelopmentPass`, called from `PlanetStart.BuildOutpost()` immediately after the existing terrain is created.

It adds two concrete visual features:

1. **Three layered distant mountain ridges.** Each ridge is a lightweight vertex-coloured mesh with a different depth, silhouette and atmospheric colour. They extend the valley's horizon and strengthen the sense that the playable outpost sits inside a larger landscape.
2. **A winding valley river ribbon.** A terrain-following strip mesh runs through the right-hand side of the valley. Its vertices sample the existing terrain height function and use a restrained blue-green vertex-colour gradient. It is decorative at this stage and does not change player navigation or server state.

The code uses the existing `AddLandscapeMesh` and surface-material path, so this pass does not introduce a new package or replace the current shaders.

### 3.2 Unity metadata and scene hook

Added Unity metadata:

`Assets/Scripts/PlanetStart.VisualDevelopment.cs.meta`

Updated:

`Assets/Scripts/PlanetStart.cs`

The call is inserted after `BuildLandscape(outpost)`, preserving the existing spawn, settlement, quest, navigation and server flow.

## 4. Validation status

### Completed
- Read the actual Unity version and package manifest.
- Read the active scene bootstrap and relevant procedural environment code.
- Confirmed the source files and Unity metadata exist on the code branch after commit.
- Confirmed the integration call exists in `PlanetStart.cs`.
- Performed source-level structural checks on the new file (balanced braces and expected method names).

### Not yet completed
- Unity C# compilation.
- Scene Play Mode review.
- Android APK build.
- Visual inspection on device.
- GPU/CPU/frame-time/memory/thermal profiling.
- Confirmation that the distant ridges and river compose correctly from every player route.

These checks require the Unity Editor/build environment and target devices. A successful GitHub commit is not a substitute for them.

## 5. Next engineering tasks

1. Open the project in Unity 6000.0.77f1 and compile.
2. Enter Play Mode and inspect the first-arrival camera, all walking routes, and the river's terrain contact.
3. Check ridge silhouette visibility and ensure the mountains do not look like flat cut-outs from the intended player camera.
4. Inspect the river at both banks for gaps, terrain intersections, excessive shine and visible mesh edges.
5. Build Android development APK and test on at least one lower-tier and one higher-tier physical device.
6. Profile the existing procedural vegetation and primitive-based buildings before increasing object density.
7. Only after these checks, decide whether to add bank stones, water surface animation, improved tree silhouettes, terrain material blending or a dedicated render-pipeline migration.

## 6. Change record

- `Assets/Scripts/PlanetStart.VisualDevelopment.cs` — added.
- `Assets/Scripts/PlanetStart.VisualDevelopment.cs.meta` — added.
- `Assets/Scripts/PlanetStart.cs` — integrated the new visual pass.
- Existing scenes, server logic, quests, player spawn and economy were not intentionally changed.

**Current classification:** source code added and GitHub-verified; Unity runtime behaviour is not yet verified.

## 7. Второй проход · Альфа 5,018

Первый проход зафиксирован в коммитах `bb778e2` и `b0cb33d`. Второй проход сверили с [планом визуального развития](https://github.com/i-strannik-i/eternal-galaxy/blob/docs/world-development-1.0/docs/world/NEW_EDEN_VISUAL_DEVELOPMENT_1.0_RU.md), визуальной библией и географией Новой Эдем.

- У реки есть врезанное в сетку рельефа русло с уклоном вдоль долины, мелководье, влажные берега и камыш. Рельеф и коллизии используют одну сетку. Вода рисуется одним проходом с процедурной рябью и общими параметрами освещения и тумана.
- Три горных хребта получили объёмные склоны. Земля у построек, маршруты и точка высадки сохранены. Деревья теперь опираются на поверхность сетки, в том числе у крутых берегов. Рендеринг остаётся на Built-in.
- Unity 6000.6.12f1 скомпилировала проект. В Play Mode проверили высадку и 105 сечений русла рейтрейсами по коллайдеру земли. В каждом проверенном сечении середина ниже воды, оба края меша воды скрыты берегами. Проверили шейдер, геометрию хребтов и камыша, сняли стартовый ракурс и берег при ясной погоде, дождевой погоде и ночью. Версия редактора в проекте 6000.0.77f1.
- Собрали Android APK 5,018. В BlueStacks App Player 4 проверили запуск новой версии, переход в игру без сервера и высадку в ночной колонии.

Следующий визуальный проход — материалы грунта и зданий, силуэты деревьев и детализация берегов. Частоту кадров, память и нагрев ещё нужно измерить на физическом Android.

## 5. P0 visual development — follow-up pass

**Commit:** `3d40040cf93dba8defbc1b5c9df745195b3e3abf` (plus the preceding riverbank commit in the same PR).

Added to the existing runtime landscape path:

- Two terrain-conforming riverbank transition meshes, with damp-soil and wet-grass vertex colours.
- A batched native-shrub mesh with deterministic placement, varied low-poly crowns and colour variation. Placement filters avoid the immediate arrival route, settlement approach and the river's wet margin.
- Both features reuse the existing landscape mesh/material path and do not add packages or alter the rendering pipeline.

### Source-level checks
- Both build methods are called from the existing landscape construction sequence.
- Shrub placement stays within the current terrain mesh's horizontal bounds.
- The combined shrub mesh remains below the default 16-bit mesh vertex-index limit at the configured maximum cluster count.
- Riverbank vertex heights use the same triangle interpolation as the visible terrain mesh.

### Still pending
No Unity Editor or command-line Unity compilation has been run. No Play Mode inspection, screenshots, Android build, physical-device test, frame-time/GPU/memory/thermal profiling or visual sign-off has been performed. These additions are source changes, not yet verified in a running build.


## 6. P0 visual development — river cobble pass

**Commit:** `630a6f347dce31610442a97205a35af6dda00e62`

Added a deterministic, batched low-poly cobble mesh along both sides of the existing valley river:
- 112 individually varied stones with four muted mineral colour variants.
- Irregular horizontal radii, flattened profiles, varied heights and deterministic placement.
- Stones sample the same terrain surface interpolation used by the riverbank details.
- One combined mesh is submitted through the existing landscape material path; shadow casting and receiving are disabled for this small detail layer.
- Triangle winding was checked and corrected so the upper and lower faces point outward.

### Source-level validation
- Confirmed the build method is called from `BuildVisualDevelopmentPass`.
- Confirmed the method definition and generated mesh are present in the branch.
- Configured geometry: 112 stones × 8 vertices = 896 vertices; 112 × 6 segments × 2 faces = 1,344 triangles.
- Braces and expected integration points were checked in the fetched source.

### Not verified
No C# compiler, Unity Editor, Play Mode, screenshot review, Android build or device profiling was available in this GitHub-only pass. The mesh appearance, terrain contact, culling and material response remain runtime checks.



## 7. P0 visual development — geological terrain colour pass

**Commit:** `9199804594843fd836bf3e8979df3354525ccf6a`

Updated the existing terrain vertex-colour generation in `PlanetStart.Landscape.cs`:

- Combined broad and fine procedural variation so soil, moss and mineral patches read at more than one spatial scale.
- Added slope sampling from the existing `GroundHeight` function and blended exposed mineral tones into steeper slopes.
- Added a restrained elevation contribution so higher ridgelines transition toward rock instead of remaining uniformly grassy.
- Preserved the river-valley alluvium/moisture blend and did not change terrain vertices, collider geometry, navigation or the rendering pipeline.

### Source-level checks
- The change is confined to the existing terrain vertex-colour loop.
- Slope samples use the same height function as the terrain mesh.
- Existing terrain mesh topology, vertex count, collider assignment and material path are unchanged.
- The river-side alluvium blend remains applied after the geological blend.

### Not verified
This is a source-level material/colour improvement only. No Unity compilation, Play Mode screenshot review, Android build, physical-device test or GPU/frame-time/memory/thermal profiling has been performed for this commit. Actual colour balance under the project's day/night lighting must be reviewed in Unity.


## 8. P0 visual development — shrub terrain-conformity correction

**Commit:** `0da8c716a1e5f5c63da5019a50acc8b0ea09ea49`

Corrected the native shrub cluster placement in `PlanetStart.Landscape.cs`:
- Each individual crown lobe now samples `GroundHeight` at its own displaced X/Z position.
- Previously, all lobes in a cluster reused the cluster origin height; on uneven ground this could make outer lobes visibly float or intersect the terrain.
- Added a small consistent embed offset so the crown bases visually meet the ground.
- Placement remains deterministic; no additional GameObjects, materials, packages or render-pipeline changes were introduced.

### Source-level checks
- Confirmed the per-lobe X/Z coordinates are computed before the height sample.
- Confirmed each lobe uses `GroundHeight(lobeX, lobeZ)`, not the cluster-origin height.
- Confirmed the existing deterministic random seed, cluster filters, mesh batching and renderer settings remain unchanged.

### Not verified
No Unity compilation, Play Mode inspection, screenshots, Android build or physical-device performance/thermal profiling was run. Terrain contact and visual quality still require runtime inspection.


## 9. P0 visual development — mixed tree silhouettes

**Commits:**
- `62f73ed14d6923487d93cd7a2be7093dba100a88` — broadleaf canopy mesh.
- `fe2d4f0039c9625119efcd5be78b2c47c9c722a9` — deterministic species selection in tree construction.

Added a second tree silhouette to the existing New Eden vegetation system:
- A broadleaf canopy is built as one combined low-poly mesh with four or five overlapping, irregular crown lobes.
- Vertex colours vary between shaded inner foliage, mid-tone leaves and sunlit upper surfaces.
- Existing conifers remain unchanged; tree construction now selects a broadleaf variant deterministically from the existing per-tree rotation value.
- The broadleaf mesh is attached to the existing tree transform and uses the existing landscape material path. No per-leaf GameObjects or new packages are introduced.

### Source-level checks
- Confirmed `BuildTree` selects between broadleaf and conifer crowns.
- Confirmed the broadleaf method builds a single mesh and submits it through `AddLandscapeMesh`.
- Confirmed both canopy types remain attached to the same tree transform and preserve existing tree placement calls.
- Confirmed deterministic selection uses the existing `turn` value; no new random state or nondeterministic runtime behaviour is introduced.

### Not verified
No Unity compilation, Play Mode screenshot review, canopy lighting/face-culling inspection, Android build, physical-device test or frame-time/GPU/memory/thermal profiling was run. Tree species proportions, silhouettes, shadow cost and visual blending need runtime validation.


## 10. P0 visual development — river water shading pass

**Commit:** `cc502026f7dd93b05c174046e5481551be3bdc16`

Updated `Assets/Resources/Colony/NewEdenRiver.shader` while retaining the existing Built-in render path and shader lookup:

- Rebalanced the water colour toward deeper blue-green water with a gradual shallow-water transition across the existing river UV.
- Added a second, smaller procedural wave layer to vary the water normal and break up the previous uniform ripple pattern.
- Added a restrained, procedurally broken foam accent near the two river edges. It uses shader math only; no texture, material slot or additional scene object is required.
- Split the sun glint into broad and sharper components to give the moving surface more readable highlights.
- Preserved the existing ambient/sun/fog uniforms, opaque render queue, vertex interface and `Colony/NewEdenRiver` resource name.

### Source-level checks
- Confirmed the shader still declares the same shader name and the vertex stage still forwards world position and the across-river UV.
- Confirmed the fragment stage uses the existing colony lighting and fog uniforms; no new script-side property bindings are required.
- Confirmed the implementation remains a single pass with shader target 3.0 and adds no texture samples or package dependencies.
- The change is limited to the river material shader; river geometry, terrain, collision and navigation are unchanged.

### Not verified
No Unity shader compilation, Play Mode inspection, rendered screenshot comparison, Android build, physical-device test or GPU/frame-time/memory/thermal profiling has been run for this pass. The foam edge placement, highlight intensity, visual stability under rain/night lighting and target-device shader support still require Unity runtime validation.


## 11. P0 visual development — habitat and workshop architectural detailing

**Commit:** `d4b07c9aaebb1d3e9bb9cb5c963b4a48eca76749`

Updated `Assets/Scripts/PlanetStart.Architecture.cs` with a focused detail pass on two existing facilities:

- Habitat: added a layered frame around the panoramic facade glazing, three vertical ceramic facade fins and restrained illuminated inset accents. Existing window mullions, entrance, roof and solar array remain intact.
- Workshop: added three roof ventilation housings with grille slats and a visible side service marker to make the building read more clearly as an operational industrial facility.
- All details reuse the existing `Panel` / `Part` surface path and established Alloy, Ceramic, Frame and Safety palette. No new shader, texture, package or material binding was introduced.
- Existing building roots, interaction anchors, collision setup and facility naming were not changed.

### Source-level checks
- Confirmed both detail groups are inside their intended `BuildHabitat` and `BuildWorkshop` methods.
- Confirmed the additions use existing helper methods and existing palette colours.
- Confirmed insertion anchors retained the existing solar array, cargo props and facility signs.
- Confirmed opening and closing brace counts match in the edited C# source.

### Not verified
Unity C# compilation, Play Mode visual inspection, lighting/shadow review, Android build, device testing and performance profiling have not been run. In particular, roof vent clearance, facade overlap from oblique camera angles, and additional primitive draw-call cost require runtime review.


## 12. P0 visual development — clinic architectural detailing

**Commit:** `49a52e6ddd79dfef6d4cb4f931f48e9dd5e7a162`

Extended the existing arrivals clinic in `Assets/Scripts/PlanetStart.Settlement.cs`:

- Added paired ceramic entrance fins with restrained medical-red inset accents to strengthen the entrance hierarchy and align the clinic with the habitat/workshop facade vocabulary.
- Added two low-profile rooftop filtration housings with grille details to communicate medical air-handling infrastructure.
- Added a compact side service panel using the existing glass/alloy/frame palette.
- Preserved the existing medical cross, windows, entrance glazing, facility sign, root transform and interaction/site setup. No new materials, shaders, packages or standalone scene objects were introduced; all details use the existing `Panel` helper.

### Source-level checks
- Confirmed the additions are inside `BuildClinic` and use the established `Panel` helper and existing palette values.
- Confirmed the medical cross and `AddFacilitySign` call remain present.
- Confirmed the rooftop details sit above the existing roof slab by their configured local coordinates; exact visual clearance and overlap still require Unity inspection.
- Confirmed balanced braces and the clinic build call remains in `BuildSettlement`.

### Not verified
No Unity compilation, Play Mode inspection, rendered screenshots, Android build, physical-device test or performance profiling was run. Facade overlap from oblique views, roof equipment silhouette, lighting response and primitive draw-call impact remain runtime validation items.


## 13. P0 visual development — arrival route infrastructure pass

**Commit:** `6a6fcf4b6139bb06d455a78449fd96b8cb283a9b`

Extended `BuildArrivalRoad` in `Assets/Scripts/PlanetStart.Architecture.cs`:

- Added paired low-profile utility raceways alongside the road, with regularly spaced service covers.
- Added eight shielded wayfinding bollards (four per side) with layered housings, bases and restrained cyan emissive lenses.
- The bollards use the existing `Panel` / `Part` path and emissive material parameter; no real-time point lights were added, avoiding an unmeasured per-light cost on Android.
- Existing road surface, arrival platform, edge markers and posts remain unchanged. The new infrastructure is placed outside the 5.3 m road slab.

### Source-level checks
- Confirmed the details are inside the existing `BuildArrivalRoad` method, which is still called during `BuildOutpost`.
- Confirmed two utility raceways and eight bollard assemblies are generated deterministically from fixed loops.
- Confirmed all details use existing helper methods and existing palette/material flow; no new dependencies or standalone scripts were introduced.
- Confirmed balanced braces and retained original road/platform construction calls.

### Not verified
No Unity compilation, Play Mode inspection, night-scene screenshot, Android build, physical-device test or performance profiling was run. Actual emissive visibility, terrain clearance, camera readability, material response and draw-call impact remain to be checked in Unity. The bollards are visual wayfinding markers, not physically illuminating light sources.


## 14. P1 living-colony — resident duty-route slice

**Branch:** `codex/new-eden-p1-resident-routines`

Added a first client-side activity pass for the three named arrival-colony residents:

- Mira (arrival dispatcher) follows a short route from her arrival-side home anchor to a nearby dispatch point and returns.
- Lev (workshop technician) follows a compact route beside the workshop/plaza edge.
- Ada (medical resident) follows a short route toward the clinic approach and returns.
- Residents pause at each endpoint, turn toward their travel direction, use the existing walk animation, and stop their route while the player is close or a conversation is active.
- Routes are fixed, deterministic, local to the existing settlement layout, and reuse the existing `ResidentMotion` / `ColonistAppearance` path. No NavMesh package, new scene system, or extra resident GameObjects were introduced.

### Scope boundary

This is **client-side visible routine movement only**. It does not claim that residents are completing authoritative jobs, consuming inventory, producing goods, earning wages, or changing the server economy. Those remain separate server-side simulation work.

### Source-level checks

- Confirmed the three existing `AddResident` calls now pass role-specific local duty offsets.
- Confirmed the resident interaction site remains attached to the same resident transform.
- Confirmed route movement is disabled while a resident is speaking or the player is within the existing attention radius.
- Confirmed endpoint pauses and existing animation / facing calls are retained.
- No Unity compilation, Play Mode, collision/path-obstacle inspection, screenshots, Android build, or device performance test has been run. Route clearance and appearance must be validated in Unity before treating this slice as runtime-verified.


## 15. P1 server economy — autonomous NPC workshop batch

**Branch:** `codex/new-eden-p1-autonomous-workshop`

Implemented the first bounded, server-authoritative NPC production loop in the shared New Eden district:

- The workshop receives one production opportunity per 30-minute UTC world interval.
- One completed batch consumes 2 units of shared district ore and creates 1 unit of alloy in the shared district market stock.
- Catch-up after downtime is capped by elapsed intervals, available ore and remaining alloy storage capacity; it cannot create materials without inputs or exceed the configured stock capacity.
- The server persists completed batch and ore-consumption counters and exposes them in the existing New Eden economy snapshot.
- The district advancement result is now persisted on read-only economy requests as well as successful/failed order requests, so offline catch-up is not lost when the client only opens the economy panel.
- The operation is serialized under the existing AccountStore lock and advances from a persisted interval cursor, preventing duplicate batch execution across repeated requests in the same interval.

### Scope boundary

This is a minimal shared-district NPC workshop simulation, not yet a full employee model. It does not simulate named NPC attendance, wages, quality, equipment wear, input procurement, contracts, logistics or per-enterprise ownership. It is not a continuous background worker: elapsed world intervals are processed deterministically when the authenticated economy state is accessed.

### Source-level checks

- Confirmed the production calculation is bounded by elapsed 30-minute intervals, ore input and alloy capacity.
- Confirmed the interval cursor and production counters are persisted in the existing district JSON store.
- Confirmed the existing API snapshot only gains additive production counters.
- Confirmed read-only requests persist time advancement and error responses persist any elapsed world changes.
- No .NET build, automated tests, live API integration, concurrency load test or production database migration test has been run.


## 16. P1 server economy — workshop staffing gate

**Branch:** `codex/new-eden-p1-workshop-staffing`

The shared district workshop now has a persisted worker-assignment count (defaulting to one when older JSON saves are deserialized). Production batches are only completed when at least one worker is assigned. The snapshot reports the assigned worker count and whether the workshop currently has the minimum conditions to operate (staff present, at least 2 ore, and free alloy capacity).

The production bound now clamps free alloy capacity to zero before calculating catch-up batches, protecting the inventory conversion from invalid over-capacity saved state.

**Scope boundary:** the count is an abstract district staffing allocation, not yet linked to named residents, attendance, wages, individual shifts, or per-enterprise employment. Production remains a deterministic 30-minute UTC batch process; an actual shift/attendance roster is a later slice.

**Source-level checks:** additive JSON property with default value; worker gate; non-negative output capacity; additive snapshot fields. No .NET build or runtime integration test has been run.


## 17. P1 key-NPC employment — Lev assigned to the workshop

**Branch:** `codex/new-eden-p1-lev-workshop-role`

The server-side New Eden district now identifies the workshop lead using the canonical roster entry **NPC-NE-002 — Lev, мастер**. The assignment is persisted in the district save and surfaced in the economy snapshot alongside a compact operational task status:

- `UNSTAFFED` — no assigned workshop workers;
- `WAITING_FOR_ORE` — the recipe input (2 ore) is unavailable;
- `OUTPUT_STORAGE_FULL` — no alloy storage capacity remains;
- `ASSIGNED_AND_READY` — the workshop has staff, inputs and output capacity for its next scheduled batch.

The existing batch remains the authoritative production action; this change binds its staffing identity to the documented key NPC rather than introducing a duplicate resident.

**Scope boundary:** this does not yet simulate Lev's attendance, daily shift, wages, skill progression, personal inventory, animation-to-task synchronization or dialogue state. The status is a server-derived readiness state, not a claim that a continuously running worker animation or real-time job is active. The existing district worker count remains an aggregate capacity gate.

**Source-level checks:** canonical NPC ID/name, persisted assignment defaults, snapshot exposure, and all four status branches. No .NET build or runtime test has been run.

## 18. P1 server economy — staffed workshop shift and job assignment

**Branch:** `codex/new-eden-p1-workshop-shifts`

Extended the shared-district workshop from an unconditional 30-minute production opportunity into a minimal enterprise/workstation model:

- Persisted district state now includes assigned workshop worker count, workstation operational state and the assigned task identifier (`alloy-smelting`). Defaults preserve the existing one-operator/one-workstation prototype when older JSON saves omit the new properties.
- Alloy smelting is scheduled only during the daily 08:00–16:00 UTC shift.
- A staffed and operational workstation with the expected task can complete at most one batch per eligible 30-minute slot.
- Shift catch-up counts eligible slots arithmetically rather than iterating every elapsed slot, then clamps production by available ore and non-negative remaining alloy capacity.
- The economy snapshot additively exposes assigned workers, workstation state, task identifier and whether the current UTC time is inside the shift.
- Initializing the workshop tick is now marked as a state change, ensuring the first cursor value is persisted even when no other economy field changes.

### Source-level checks

- Confirmed shift slots are counted in [08:00, 16:00) UTC, with 16 eligible half-hour slots per day.
- Confirmed production is disabled when worker count is zero, the workstation is offline, or the task identifier does not match.
- Confirmed the maximum output is bounded by eligible shift slots, ore stock divided by two and non-negative alloy capacity.
- Confirmed legacy JSON compatibility relies only on additive properties with defaults; snapshot additions are appended.
- Confirmed no per-interval loop is used for long offline periods.
- Confirmed workshop cursor initialization reports a state change.

### Scope boundary / not verified

This remains a single shared district workshop prototype. It does not yet bind a named resident to a persisted employee record, calculate attendance or wages, model skills/quality, consume maintenance parts, or use procurement/contracts/logistics. It is not a continuous background worker.

No .NET build, automated tests, API integration, concurrency load test or save migration test has been run. Runtime status and client UI presentation remain unverified.


## 19. P1 server economy — bind workshop operator to canonical resident NPC

**Branch:** `codex/new-eden-p1-workshop-employee`

Bound the prototype workshop operator to the existing New Eden resident registry entry:

- The workshop employee uses canonical NPC ID `NPC-NE-002` (Lev), matching the existing starting roster and the resident already placed beside the workshop in the Unity settlement.
- Persisted district state now records employee NPC ID, display name, profession, skill level and active status. Additive defaults allow older JSON district records to deserialize without a manual migration.
- Production now requires the canonical employee assignment, active employee status and a positive skill level in addition to the existing worker-count, workstation, task, shift, ore and alloy-capacity gates.
- The economy snapshot additively exposes employee identity and employment metadata so a later client UI can display the actual operator rather than an anonymous worker count.

### Scope boundary

The server employee record is now linked to the canonical NPC identity, but the client resident's visual routine is not yet synchronized to server attendance. No payroll, fatigue, illness, leave, absences, skill-based throughput or product quality is simulated. Skill level is currently a validated eligibility attribute, not a production multiplier. The workshop still writes to shared district stock rather than an employee-owned inventory.

### Source-level checks

- Confirmed `NPC-NE-002` is the canonical Lev entry in the starting NPC roster.
- Confirmed the Unity settlement already instantiates Lev beside the workshop; no duplicate resident was added.
- Confirmed the production gate requires the canonical employee ID, active status, positive skill, assigned worker, operational workstation and expected task.
- Confirmed the new district properties and snapshot fields are additive and retain defaults for older JSON saves.
- Confirmed the employee identity fields are exposed through the economy snapshot.

No .NET build, automated tests, live API integration, save migration test, Unity compilation or runtime synchronization test has been run.


## 20. P1 economy MVP — balanced colony treasury and visible workshop output

**Branch:** `codex/new-eden-economy-mvp-finish`

The New Eden alpha economy now has a closed, bounded money loop for the existing player and district systems:

- New district saves start with a 250-credit colony treasury. A persisted one-time initialization flag seeds older JSON saves whose existing treasury field is still zero, while preserving any positive treasury balance.
- Player purchases debit the player and credit the district treasury. Player sales credit the player and debit the treasury. A sale is rejected with `treasury-insufficient` before any inventory or balance mutation if the district cannot pay.
- The displayed sale price already includes the one-credit levy; the previous extra treasury credit on each sale was removed.
- The Unity client DTO now reads the treasury and the existing workshop/employee snapshot fields. The market panel displays colony funds; the refinery panel displays Lev's completed workshop batches and district stock.
- Economy time advancement is persisted even when a stale client revision causes the requested transaction to be rejected.

### Scope

This completes the starter-district economy loop, not the full planetary economy. There is no NPC payroll, procurement, freight, contracts, complex demand simulation or autonomous off-screen world service. Economy ticks are advanced on authenticated API access.

### Source-level checks

- Checked that both directions of market settlement update the same persisted district treasury.
- Checked that treasury insufficiency is validated before any trade mutation.
- Checked that the sale levy is not double-counted.
- Checked that the client DTO names match the server's camel-case JSON snapshot fields.
- Checked that the market and refinery UI expose the new values and that the workshop counters remain server-authoritative.

GitHub Actions verified the .NET 10 Release build and all 12 economy/API tests on both Ubuntu and Windows, then successfully published a `win-x64` test package on commit `e20718098e7ffa557effb6fb697ae611d9bb8a04` (run `48070488739`). The suite includes JSON persistence/reload through `AccountStore`, an in-process HTTP API flow from registration through a market sale, and a concurrent two-account market test proving only one buyer can execute against a shared quote. A Windows x64 artifact `EternalGalaxy-Server-win-x64-test` was uploaded by the workflow. This is not a real LAN test. Physical two-device testing, production-save migration, Unity compilation, Play Mode and Android device testing remain pending.

## 21. Интеграционная Play Mode-проверка Льва

На Unity 6000.6.12f1 исправлена ошибка компиляции генератора прибрежных камней. Сцену PlanetStart запустили в Play Mode. Клиент получил тестовые JSON-снимки через тот же обработчик, что и при опросе API. Проверены рабочая позиция, ожидание ресурсов, заполненный склад, недоступное рабочее место, перерыв, возврат домой и смена назначения. Точка перерыва перенесена на сторону входа в мастерскую, так что путь больше не пересекает стену. Проверены пересечения по пути и осмотрены кадры рабочего и перерывного состояния. Сквозное соединение Unity с сервером и Android-устройство остаются отдельными проверками.
