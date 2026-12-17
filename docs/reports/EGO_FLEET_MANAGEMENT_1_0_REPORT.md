# EGO Fleet Management 1.0 — documentation report

Date: 2026-12-17  
Branch: docs/ego-fleet-management-spec-1-0  
Base: feature/ego-meridian-autonomous-docking-0-1 @ 78b40115cf81009b865bc8dab7011276927c3f9e

## Delivered

- Added the detailed EGO Fleet Management 1.0 specification.
- Preserved the existing seven EGO tabs from EGO 0.2.9 and extended their hierarchy instead of inventing a competing fleet menu.
- Specified fleet/ship/crew/contract/order entities, ownership and delegation boundaries, three crew-control modes, task lifecycle, hiring, roles, trade, mining, logistics, offline simulation, permissions, command vocabulary, UI pages, notifications, server modules, invariants, failure handling and staged acceptance.
- Included the three-ship example but made the architecture independent of a fixed fleet size.
- Preserved EG-030 autonomous Meridian docking and its no-manual-request-button rule.
- Kept Unity/Android as the final stage after server-side work and acceptance.

## Existing concept retained

The specification carries forward earlier decisions:
- EGO is persistent and character-linked, not ship-bound.
- The world and approved operations continue server-side while the player is offline.
- NPC ships with separate NPC owners cannot be controlled as player property.
- EGO autonomy is bounded by owner-granted budgets, allowed actions, transaction caps, risk and assigned assets/territories.
- Corporations only delegate rights that their authorized owner/governance grants.
- Three control levels: automatic, tactical and full management.
- Server is authoritative for state, logistics, money and resources.

## Important boundaries

This is a design document, not implementation evidence. No fleet backend, crew hiring, autonomous trading/mining, or new menu UI was implemented in this branch. Existing server APIs, Ledger, NPC registries and logistics must be audited before implementation. Prices, wages, NPC formulas, crew-loss rules, fleet caps, credit rules, simulation tick rates and concrete API routes remain open; no invented numeric values were introduced.

No Unity/Android test, .NET build, Server.Tests, GitHub Actions, PR, merge, main or integration changes were made.

## Next steps

1. Review and approve/revise the specification and its open parameters.
2. Run a source audit and produce a reuse/gap matrix for Fleet Registry, NPC/crew, contracts, Ledger, trade, mining, logistics, world scheduler and EGO command paths.
3. Derive separate implementation stages and server contracts from the audit.
4. Implement and test server-side stages; Unity/Android remains the final acceptance stage.
