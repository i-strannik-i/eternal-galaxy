# Universal transporter blueprint reconciliation · 16.12.2026

## Scope

Correct the production catalog so one TRANSPORTER hull is manufactured. Goods, ore and gas specialisation remains in replaceable cargo modules. No hull BOM was invented: the existing TRANSPORTER_GENERAL v0.2 BOM is retained as the canonical base specification.

## Source findings

- Server/ShipProductionCatalog.cs at candidate base SHA c2a3f39f142e37fc70a660805ef458260b5df2d3 exposed three separate TRANSPORTER production blueprints: GENERAL, ORE and GAS, each with a different cargo component BOM.
- Server/ShipModuleCatalog.cs at candidate base SHA fc3ba3d39fb5a6d5dff4c355517121778d854f51 already defines MODULE_CARGO_GOODS_M, MODULE_CARGO_ORE_M and MODULE_CARGO_GAS_M. All three are compatible with class TRANSPORTER.
- Server/ShipFittingCatalog.cs at candidate base SHA fef5e6f2d13f27d42e48e58126570eb1d97cd212 defines the TRANSPORTER fitting profile with medium slots; the cargo modules use the MEDIUM slot group and M size.
- Server.Tests/ShipProductionTests.cs at candidate base SHA de2382ca5033c2e08a7d17c32bc5289a0dcd7e07 used only BP_TRANSPORTER_GENERAL in the production scenario; no separate production tests for the ore/gas hull blueprints were present.

## Changes committed on this branch

1. Removed TRANSPORTER_ORE and TRANSPORTER_GAS from the current ShipProductionCatalog.All list. There is now exactly one current TRANSPORTER hull blueprint: BP_TRANSPORTER_GENERAL v0.2.
2. Kept the existing general cargo hull BOM unchanged. No new base-hull components, capacities or production quantities were invented.
3. Added compatibility aliases for already-persisted BP_TRANSPORTER_ORE v0.2 and BP_TRANSPORTER_GAS v0.2 instances. Both resolve to the canonical universal transporter BOM and register the resulting ship as TRANSPORTER_GENERAL. Build orders retain the legacy blueprint instance ID/version so reservation, consumption and completion checks continue to match the persisted blueprint record.
4. Prevented deprecated aliases from being newly granted by trusted systems or configured as NPC blueprint offers. They are resolution-only for existing persisted instances.
5. Preserved legacy BlueprintId/Version on new build orders created from persisted aliases; canonical BOM supplies the universal variant and inputs. This is required by reservation/consumption/completion evidence checks.
6. Reconciled authoritative transport catalog, ship-production, module-fitting and BOM documents with the one-hull decision; corrected current Meridian blueprint count from 12 to 10 and noted that active in-progress legacy orders are not migrated automatically.
7. Updated ShipProductionTests:
   - catalog size: 11 total ship blueprints, 10 Meridian ship blueprints;
   - exactly one current TRANSPORTER production blueprint;
   - goods/ore/gas cargo modules are class-compatible with TRANSPORTER;
   - deprecated persisted ore/gas blueprint instances resolve to the universal hull BOM and the test advances them through REGISTERED; 
   - deprecated aliases are not accepted as new blueprint grants/offers;
   - production API catalog count updated from 13 to 11.

## Verification status

Static source review completed on the branch. Branch history contains seven code/test commits and eight documentation commits, including this report and reconciliation of the transport, BOM, module-fitting and ship-production specifications.

**Not run:** dotnet build, Server.Tests, runtime ship production, fresh-server acceptance. The current assistant execution environment has no local repository checkout and no .NET SDK. These changes are therefore an unverified code candidate, not a test PASS.

No PR merge, main/integration update, production save modification, or GitHub Actions run was performed.

## Review and next actions

- Review the diff and run the complete Server.Tests suite in an environment with .NET SDK 10.x.
- Specifically verify both legacy alias test cases, current blueprint catalog API count, cargo module compatibility, and existing blueprint listing/build flows.
- Before deployment, inspect for any already-running legacy transporter build orders; they retain their saved BOM/VariantId and are not rewritten by this change. If the candidate passes, merge only after separate user approval.
