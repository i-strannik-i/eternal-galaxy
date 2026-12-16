# Ship model blueprint registration — report

**Date:** 2026-12-16  
**Branch:** `codex/ship-model-blueprint-registration-2026-12-16`  
**Base branch:** `codex/ship-model-library`  
**Base SHA:** `e1cfad30b8c933bfcee3a4a66d2a85ee3f5e58cc`

## Completed

1. Audited `Art/Ships/` and found two model families: Kern and Rubezh R-07.
2. Confirmed Kern's `model.json` binds `INDUSTRIAL_KERN` to `BP_INDUSTRIAL_KERN` v1 / `INDUSTRIAL`; the production catalog already contains that blueprint and BOM.
3. Registered the existing Kern model ↔ blueprint relationship in the art catalog and production documentation. No duplicate blueprint was created.
4. Registered all three Rubezh R-07 weapon scenes (BEAM, PULSE, VECTOR) in the model-to-blueprint matrix and model manifest as visual-only candidates.
5. Recorded why R-07 cannot yet be opened for production: no approved canonical class, dimensions, hull BOM, variant BOM or corresponding server production definitions.
6. Recorded the universal escape-pod rule and the production-site rule: all ships/equipment at shipyards except Kern on New Eden.

## Not completed / blockers

- Rubezh R-07 has **not** been added to the server's purchasable/production-enabled blueprint catalog. Doing so without an approved ClassId and complete BOM would invent game rules and consume incorrect resources.
- No Machariel model exists in the supplied `Art/Ships/` branch tree; only Kern and Rubezh R-07 were found.
- No runtime code, NPC offers, prices, inventory stock, migration or Unity assets were changed.

## Validation

- Repository branch and HEAD inspected.
- Source model folders, model README, Kern model manifest, production blueprint catalog and class catalog inspected.
- No build or tests run because this is a documentation/model-registry-only change.
- GitHub Actions not run.
- No PR, merge, main or integration changes.

## Next gate

Approve the R-07 canonical class and dimensions, then approve the common hull BOM and the three armament-variant BOMs. After that, implement server blueprint records and catalog tests.
