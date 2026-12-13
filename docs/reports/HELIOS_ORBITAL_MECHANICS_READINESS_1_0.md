# HELIOS ORBITAL MECHANICS READINESS 1.0

**Status:** DESIGN / READINESS AUDIT — implementation not started  
**Branch:** `design/helios-orbital-mechanics-readiness-1-0`  
**Base:** `audit/eternal-galaxy-foundation-deep-audit-1-0`  
**Scope:** assess the existing Helios scene and define the safe path toward a functioning orbital simulation without changing the approved system configuration.

## 1. Executive result

The repository contains a visual orbital scene and a working player flight/navigation prototype, but it does not yet contain a physical simulation of the complete Helios system.

The current scene positions are Unity local-space coordinates. They are not approved astronomical orbital elements and cannot be interpreted as physical distances, semimajor axes, eccentricities, inclinations, or orbital periods.

A physical orbital model is technically feasible. However, implementing system-wide planetary motion now would bypass the current ROADMAP dependency: finish the New Eden planetary alpha and its functional local orbital layer before expanding the rest of Helios.

This task therefore records the readiness boundary and implementation design. It deliberately does not alter runtime code, project decisions, ROADMAP, scene coordinates, or the system's body catalog.

## 2. Existing implementation confirmed

Source: `Assets/Scripts/PlanetStart.Orbit.cs`.

The current `OrbitalDestinations` catalog contains:
- Helios — star;
- Ash — rocky planet;
- New Eden — inhabited planet;
- Selena — New Eden moon;
- Gran — gas giant;
- Meridian — transport/trade station;
- Stone Belt — asteroid field;
- Outer Belt — asteroid field;
- Helios Gate — interstellar portal.

The orbit scene also creates:
- a training ship;
- Meridian station geometry;
- two decorative asteroid-belt groups (29 generated rocks per belt);
- freight buoy M-02;
- course beacon and navigation visuals.

The five rendered celestial bodies are placed at fixed positions by `BuildOrbitalBody`. The two belts are generated as static decorative geometry. These methods do not calculate orbital propagation.

Source: `Assets/Scripts/PlanetStart.Celestial.cs`.

Selena and Gran have visible sky tracks with gameplay cycles of 19 and 113 game days. These are sky-rendering cycles and are not validated physical orbital periods.

## 3. ROADMAP gate

The current `docs/01_PRODUCT/ROADMAP.md` explicitly establishes this order:

1. Complete the New Eden economic cycle.
2. Complete the starting region.
3. Complete population and local economy.
4. Add a second region and surface logistics.
5. Make the local orbital layer functional: surface ↔ orbit ↔ Meridian, working docks, storage and servicing.
6. Only after these gates, expand Helios to other planets, moons, stations, extraction, population, trade and interplanetary logistics.

Therefore:
- local New Eden orbital functionality is a roadmap step;
- system-wide orbital mechanics and expansion to Ash, Selena, Gran and the belts belong to the later Helios expansion gate;
- this readiness task does not silently reorder or waive those dependencies.

## 4. Physical model requirements

Before any runtime implementation, the project must approve or define a consistent game-physics dataset:

### 4.1 Central star
- simulation reference frame and origin;
- star radius and mass parameter (or an explicitly game-scaled gravitational parameter);
- luminosity/lighting model if physical illumination is coupled to orbital distance.

### 4.2 Planetary orbits
For each orbiting body:
- parent body;
- semimajor axis or equivalent game-space orbital radius;
- eccentricity;
- inclination;
- longitude of ascending node;
- argument of periapsis;
- epoch / initial mean anomaly;
- orbital period or gravitational parameter from which it is derived;
- rotation period and axial tilt, if surface day/night is coupled to the model.

### 4.3 Hierarchical bodies
- Selena must be modeled relative to New Eden, then transformed into the Helios frame.
- Any future moons of Gran must be children of Gran, not independent star-orbit objects.
- Meridian's station-keeping/orbit model must be defined separately from planetary ephemerides.
- Belts require bounded orbital populations or deterministic representative objects; current decorative rocks are not mineable resource records.

### 4.4 Simulation and networking
- one authoritative simulation clock and epoch;
- deterministic state evaluation from time, rather than frame-rate-dependent incremental drift;
- server authority for shared positions and travel state;
- client interpolation for rendering;
- explicit handling of pause, time acceleration, reconnect and server restart;
- versioned orbital data so clients cannot silently use different system configurations.

## 5. Recommended technical architecture (proposal, not approved implementation)

Use a hierarchical Keplerian model for the first playable version rather than full N-body gravity.

Reasons:
- deterministic and inexpensive;
- suitable for a small fixed catalog of celestial bodies;
- supports repeatable server/client state reconstruction;
- provides stable positions for navigation and travel planning;
- can later be extended where perturbations are gameplay-relevant.

Recommended layers:

1. **OrbitalDefinition** — immutable, versioned data for a body and its parent-relative orbit.
2. **OrbitalClock** — authoritative simulation time and epoch.
3. **OrbitalSolver** — pure mathematical evaluation of position and velocity at a given time.
4. **CelestialHierarchy** — composes parent-relative states into the Helios reference frame.
5. **OrbitalStateService** — server authority and persistence/versioning.
6. **ClientPresentation** — interpolated transforms, visuals and navigation markers.
7. **Travel/Encounter layer** — ship movement and arrival logic, kept separate from celestial ephemerides.

The solver should be testable outside Unity where possible. Unity transforms should be presentation outputs, not the source of truth for orbital state.

## 6. Coordinate migration rule

Do not convert existing Unity coordinates into astronomical values by guessing.

The current scene coordinates may be retained as visual layout anchors during a later migration, but the migration must explicitly define:
- the reference frame;
- game-unit-to-distance convention;
- parent-child relationships;
- visual scale versus simulation scale;
- whether existing positions are preserved exactly or repositioned under an approved migration.

No physical unit conversion is currently justified by the repository evidence.

## 7. Corrected staged execution and Meridian dependency

The ROADMAP's local orbital layer is a required part of completing the New Eden planetary gameplay loop. Meridian is not a later decorative expansion: it is the orbital transport/trade endpoint that the planet's spaceport, cargo flow and player travel must connect to.

The distinction is between **New Eden's local orbital infrastructure**, which is required to complete the planet, and **full Helios system-wide orbital simulation**, which remains a later expansion.

### Stage 0 — readiness and dependency definition
This document records the current boundary. No runtime implementation is claimed.

### Stage 1 — make the New Eden ↔ Meridian route functional
This is a prerequisite for declaring New Eden's planetary transport loop complete. It must include:
- a defined and working transition from the surface spaceport to local orbit;
- a consistent local orbital reference frame and approach corridor;
- Meridian as an operational destination, not only station geometry;
- approach, holding, docking, undocking and return/transfer states;
- berth/slot availability and server-authoritative docking state;
- station storage, servicing and cargo handoff interfaces;
- persistence and reconnect recovery for ship/station state;
- a tested end-to-end passenger or cargo route between New Eden and Meridian.

The local route can use a deliberately bounded gameplay-scale orbital model. It does not require full N-body simulation or physically accurate motion of every planet in Helios.

### Stage 2 — complete the remaining New Eden planetary gates
Continue the other ROADMAP requirements (regional development, population/economy, surface logistics and runtime validation) and connect them to the now-functional orbital transport endpoint. The exact sequencing of parallel tasks remains governed by the ROADMAP; this report does not reorder it.

### Stage 3 — approve the full Helios orbital data specification
Only after the New Eden local orbital route is functional and the ROADMAP's system-expansion gate is satisfied, define and approve the hierarchy and parameters for the full body catalog. Keep Planet IV and Planet V out of the established catalog unless separately approved.

### Stage 4 — full-system orbital solver prototype
Implement a pure, deterministic solver for the approved star/planet/moon hierarchy and automated tests for:
- epoch reproducibility;
- parent-relative moon motion;
- bounded numerical error;
- deterministic results;
- time acceleration and pause policy;
- coordinate-frame transformations.

### Stage 5 — full-system scene integration and server authority
Replace fixed celestial positions incrementally, preserve the existing visual catalog, and connect ephemerides to navigation, travel and server-authoritative state. Interplanetary travel and logistics remain separate approved stages.

## 8. Acceptance criteria for a future orbital mechanics implementation

- Every body has an explicit parent and versioned orbital definition.
- Positions and velocities are reproducible for the same simulation time and data version.
- Selena's position is computed relative to New Eden.
- No Unity scene coordinate is mislabeled as a physical astronomical parameter.
- Client frame rate does not affect authoritative orbital state.
- Navigation and ship arrival use the same authoritative coordinate frame.
- Existing destinations and names remain intact unless a separate decision approves changes.
- Tests cover epoch, hierarchy, determinism, time controls and boundary conditions.
- Unity scene, Windows Player and Android ARM64/IL2CPP validation are reported separately; source inspection alone is not marked VERIFIED.

## 9. Explicit non-goals

This task does not:
- add planets, moons, stations or mining bases;
- assign unapproved physical orbital values;
- convert Unity coordinates into km or AU;
- change the approved Helios body catalog;
- implement asteroid mining or resource deposits;
- implement interplanetary freight routes;
- change ROADMAP or decision statuses;
- modify `PlanetStart.Orbit.cs`, `PlanetStart.Celestial.cs`, scenes, server code or build settings.

## 10. Verification limits

This is a repository/documentation audit only. No Unity Editor import, C# compilation, Play Mode, Windows Player build, Android ARM64/IL2CPP build, or live server simulation was run for this task.

The report records a safe implementation path; it does not claim that orbital mechanics are implemented or running.
