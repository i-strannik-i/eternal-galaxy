# New Eden Offline Planet Test 0.1

**Status:** offline topology scene and ARM64 Android APK build passed in CI on base commit `175df476`; later changes on the planetary feature branch are not yet covered by Unity CI. Physical Android runtime remains unverified.  
**Original implementation branch:** `rebuild/new-eden-topology-foundation`  
**Current audit branch:** `feature/new-eden-planetary-world-1-1`

## Purpose

This is a temporary, fully offline Android test entry point for inspecting the candidate global topology of New Eden. It does not connect to a game server, authenticate, create a network profile, or depend on server services.

The scene uses the separate Island Group 5 relocation candidate mask. It does not promote that candidate to canon or alter the baseline topology mask, source physical map, candidate partition, or DEM.

## Included in the test

- Global spherical preview at 0.5-degree topology-mask resolution.
- Touch drag to rotate the planet and pinch gesture to zoom.
- A simple geometric ground rover prototype.
- A simple geometric air vehicle prototype.
- On-screen controls for movement and switching transport modes.
- Keyboard controls in the Unity Editor: WASD/arrows to move; Space and Left Ctrl change air altitude.
- The initial vehicle marker is placed at the New Eden candidate coordinate (13.5E, 38.5N). This is only a navigation/test anchor, not an approved construction site.

## Important limits

- The planet is currently a constant-radius topology globe. The 1-degree DEM is not yet applied as terrain elevation.
- The 0.5-degree mask is a macro land/water classification. It is not detailed local ground collision, a road network, or a surveyed driving surface.
- Ground movement is permitted only while the next sampled macro cell is classified as land. This is a coarse topology guard, not realistic vehicle physics.
- The rover and aircraft are temporary primitive prototypes, not final vehicle models or a complete transport simulation.
- The relocation of Island Group 5 remains a candidate and must be visually reviewed before approval.
- The test APK is intended for visual and interaction feedback, not performance certification or final gameplay.

## Android build

GitHub Actions workflow: `.github/workflows/new-eden-offline-android.yml`.

It uses Unity `6000.0.77f1`, builds an ARM64 Android APK through the dedicated Editor entry point, and publishes `NewEden-Offline-Android-APK` as a 14-day workflow artifact.

The workflow requires repository Actions secrets `UNITY_EMAIL` and `UNITY_PASSWORD`, plus either `UNITY_LICENSE` (Personal) or `UNITY_SERIAL` (Professional) for Unity activation.

**Verified CI result:** run [48513392351](https://github.com/i-strannik-i/eternal-galaxy/actions/runs/48513392351) completed successfully on `175df476` with the Unity Android build and APK upload steps successful. Artifact `NewEden-Offline-Android-APK` was produced (25,880,694 bytes; retention expiry 2026-12-24). Topology data validation also passed in [run 48513392390](https://github.com/i-strannik-i/eternal-galaxy/actions/runs/48513392390), including all 24 unit tests.

These runs predate the macro-preview component and the latest offline transport-control/material-cleanup edits on `feature/new-eden-planetary-world-1-1`; they do not validate those changes. The workflow push filter includes `rebuild/new-eden-topology-foundation`, `feature/unity-validation-scene-repair-1-0` and `integration/eternal-galaxy-unified-review`, but not the current planetary feature branch. Its pull-request filter targets `main`, not `integration`; no PR or workflow run exists for this branch. No new workflow run was started during this audit. Physical device installation, touch behavior, runtime performance, and thermal behavior remain unverified.

## Controls

- Drag the upper globe area to rotate the planet.
- Pinch with two fingers to zoom.
- Select **НАЗЕМНЫЙ** or **ВОЗДУШНЫЙ** to switch prototypes.
- Use the four directional controls to move.
- In air mode, use **+** and **−** to change altitude.
