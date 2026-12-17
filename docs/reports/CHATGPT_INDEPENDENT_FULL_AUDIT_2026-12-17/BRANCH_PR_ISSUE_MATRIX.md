# Branch / PR / Issue matrix — ETERNAL GALAXY
Snapshot date 17.12.2026. Branch metadata was retrieved from GitHub; branch existence alone does not mean code is integrated.

## Baselines
| Ref | SHA | Role |
|---|---|---|
| main | c0342cda9f13ad4490b3676e1e64ae2e79342ea4 | Current default branch; contains revert commit and is not the selected game-code baseline |
| docs/gate0-baseline-reconciliation-2026-12-17 | 459b48a00693b91f2a4578c6812582a8ea81b55b | Controlling ROADMAP / PROJECT_DEVELOPMENT_STATE snapshot |
| work/stage-01-player-kern-production-ui-2026-12-16 | ae965f28300d41a07e1a12250c4a24d764dd28be | Best evidenced current code candidate for Stage 01 |
| codex/eskin-market | 2d635a0c7dee3c8146165b4554b30b1ab8d23136 | Related market line; comparison to Stage01 shows documentation divergence, not a reason to reimplement market |
| Issue #62 Stage C | f70913fcad16a657ed310ecd37ebb348038f9f75 | Ancestor of Stage01; two-client replication evidence |
| feature/ego-meridian-autonomous-docking-0-1 | 78b40115cf81009b865bc8dab7011276927c3f9e | Separate EG-030 overlay, not integrated |
| codex/interactive-helios-orbit | c11c60a24e282020ab08d6f036ab1c3d586523cb | Divergent large visual/navigation line; includes deferred map/vegetation work |
| fix/universal-transporter-blueprint-2026-12-16 | f9c21dd5d68d6ae16211ea6d779a6a124019bb36 | Separate PR57 line; do not cherry-pick wholesale over Stage01 |

Stage C is a direct ancestor of Stage01: 20 ahead / 0 behind. Stage01 is not release-approved.

## Open Draft PRs
| PR | State | Head → base | Changed files | Disposition |
|---|---|---|---:|---|
| #36 | OPEN DRAFT | integration/eternal-galaxy-unified-review → main | 306 | Large historical integration candidate; no merge |
| #46 | OPEN DRAFT | feature/new-eden-mobile-controls-1-0 → integration | 21 | Android Stage05 owner accepted; do not use PR status as a reason to repeat device tests |
| #53 | OPEN DRAFT | codex/new-eden-visual-system-tour-0-2 → main | 704 | Large visual/planet branch; includes deferred scope |
| #54 | OPEN DRAFT | audit/full-project-2026-12-15 → #53 head | 5 | Audit overlay dependent on #53 |
| #55 | OPEN DRAFT | integration/flight-module-candidate-2026-12-15 → #54 head | 24 | Not standalone; contains integration/config concerns; no merge |
| #56 | OPEN DRAFT | docs/current-gates-0-2-20-2026-12-15 → #55 base | 5 | Historical docs snapshot |
| #57 | OPEN DRAFT | fix/universal-transporter-blueprint-2026-12-16 → old integration | 9 | Semantic transporter delta already represented in Stage01; review only, no wholesale cherry-pick |
| #59 | OPEN DRAFT | codex/interactive-helios-orbit → vegetation/map task branch | 90 | Divergent; do not merge wholesale because it contains deferred visual/map scope and shared client files |

PR #61 was merged to main historically, but current main HEAD is a later revert. PR #63/#64 were merged into codex/eskin-market, not thereby merged into main. Issue #60 and Issue #62 are Issues; do not infer same-number PR status.

## Open Issues / task status
| Issue | Purpose | Audit disposition |
|---|---|---|
| #51 | New Eden planetary industry / bootstrap | Use as historical requirements/evidence; don't reopen completed server steps |
| #52 | Helios/Meridian Gate1 fresh-server acceptance | OPEN / unresolved fresh-server Release evidence |
| #60 | Alpha RC readiness | OPEN; gate aggregation |
| #62 | Kern + world replication evidence | Issue, not PR; Stage A/B/C reports are the evidence baseline |
| #65 | Full audit / baseline reconciliation | Prior Stage01 player-UI implementation language is superseded by owner's APK confirmation; keep audit-only until source/APK reconciliation |
| #66 | Codex independent full project audit | OPEN; detailed read-only task created for Codex, no code changes authorized |

## No integration permission
No merge, PR creation, main/integration update, migration, release or source fix was performed by this audit.
