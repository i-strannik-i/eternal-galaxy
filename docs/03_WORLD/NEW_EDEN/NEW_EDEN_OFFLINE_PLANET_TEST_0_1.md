# New Eden Offline Planet Test 0.1

**Status:** implementation added; Unity compilation and Android build pending CI.  
**Branch:** `rebuild/new-eden-topology-foundation`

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

The workflow requires repository Actions secrets `UNITY_EMAIL` and `UNITY_PASSWORD`, plus either `UNITY_LICENSE` (Personal) or `UNITY_SERIAL` (Professional) for Unity activation. The APK is not considered delivered until the workflow completes successfully and the artifact is available. Unity compilation, device installation, and runtime behavior must still be checked.

## Controls

- Drag the upper globe area to rotate the planet.
- Pinch with two fingers to zoom.
- Select **НАЗЕМНЫЙ** or **ВОЗДУШНЫЙ** to switch prototypes.
- Use the four directional controls to move.
- In air mode, use **+** and **−** to change altitude.
