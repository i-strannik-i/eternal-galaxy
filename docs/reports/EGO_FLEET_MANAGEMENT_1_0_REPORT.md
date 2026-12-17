# EGO Fleet Management 1.0 — documentation report

Date: 2026-12-17  
Branch: docs/ego-fleet-management-spec-1-0  
Base: feature/ego-meridian-autonomous-docking-0-1 @ 78b40115cf81009b865bc8dab7011276927c3f9e

## Delivered

- Added the detailed EGO Fleet Management 1.0 specification.
- Corrected the menu model to preserve the **ten** approved top-level EGO tabs: Обзор · Финансы · Рынок · Имущество · Задания · Контракты · Навигация · Развитие · Общение · Настройки.
- Added explicit integration with the already designed and implemented EGO market; EGO must use the same market domain and operations, not create a parallel market.
- Specified how EGO fleet orders use the existing categories Оборудование / Материалы / Чертежи and actions Купить / Продать / Мои ордера.
- Documented current market semantics: NPC blueprint offers; player listings for equipment/materials; escrow/reservation; atomic Credits and item settlement; seven-day listing expiry; cancel/expiry release; unique consumable blueprint instances; RequestId reconciliation.
- Added the boundary between the implemented EGO market and wider economy features that must be audited before autonomous commodity trading (NPC buyers/offers for ordinary goods, price discovery, regional supply/demand, trade history, fees/taxes, and market-to-logistics bridge).
- Specified fleet/ship/crew/contract/order entities, ownership and delegation, three management modes, hiring, roles, trade, mining, logistics, offline simulation, permissions, commands, UI, notifications, server modules, invariants, failure handling and staged acceptance.
- Preserved EG-030 autonomous Meridian docking and its no-manual-request-button rule.
- Kept Unity/Android as the final stage after server-side work and acceptance.

## Source audit performed for this correction

Inspected branch `codex/eskin-market` and these existing source documents/files:
- `docs/02_GAMEPLAY/EGO_MENU_HIERARCHY_0_1.md`
- `docs/02_GAMEPLAY/SHIP_PRODUCTION_AND_BLUEPRINT_MARKET_0_1.md`
- `docs/reports/ESKIN_MARKET_AUDIT_2026-12-16.md`
- `docs/reports/ISSUE_50_SHIP_PRODUCTION_AND_BLUEPRINT_MARKET_REPORT.md`
- `Assets/Scripts/PlanetStart.EskinMarket.cs`
- `Assets/Scripts/ArrivalServer.Market.cs`
- `Server/EskinMarketCatalog.cs`
- `Server/AccountStore.EskinMarket.cs`
- `Server/EskinMarketEndpoints.cs`
- `Server.Tests/EskinMarketTests.cs`

The existing audit records a local Release run with 234 tests passed (71 market/production tests). Its Windows Player market recovery test passed; Android acceptance remained open due to the documented BlueStacks/ADB failure. These are historical results from the market audit branch, not tests run for this Fleet Management documentation update.

## Important boundaries

This is a design document, not fleet implementation evidence. No fleet backend, crew hiring, autonomous trading/mining or new menu UI was implemented in this branch. Existing market APIs and domain operations must be reused. Wider market capabilities not proven by current source/tests must be treated as gaps, not assumed to exist. Prices, wages, NPC formulas, crew-loss rules, fleet caps, credit rules, simulation tick rates and concrete EGO orchestration contracts remain open pending audit/decisions.

No Unity/Android test, .NET build, Server.Tests, GitHub Actions, PR, merge, main or integration changes were made.

## Next steps

1. Review/approve the fleet and market integration specification.
2. Run a source audit and reuse/gap matrix for Fleet/Ship Registry, NPC/crew, contracts, Ledger, existing Eskin Market, commodity NPC supply/demand, price formation, trade execution, mining, logistics, scheduler and EGO command paths.
3. Derive server contracts and implementation stages from that audit.
4. Implement and test server-side stages; Unity/Android remains the final acceptance stage.


## Owner approval · 2026-12-17

The user approved the complete ten-tab Eskin menu tree (EG-032). Canonical hierarchy: `docs/02_GAMEPLAY/EGO_MENU_HIERARCHY_0_1.md`, section 5. Fleet Management remains embedded in the existing hierarchy and does not add a separate Fleet top-level tab. Approval concerns the menu structure, not implementation status.
