# Аудит веток и Pull Requests 1.0

Снимок на 10 декабря 2026 года. Интеграционная база `72b21da858f98a835da1199496bbbc8ff6a48c4a`, `main` на момент снимка `c688fccb56e6476d94784d0bd896ff5b001ebf0f`. Проверены все 47 веток и 42 PR, доступные в Git и GitHub API.

Для веток тройка чисел означает количество коммитов только в интеграции, только в сравниваемой ветке и количество её патчей без аналога по `git cherry`. Пересечение путей считается от общего предка обеих веток. Совпадение путей указывает на объём ручной сверки. Достижимость commit SHA подтверждает включение в историю. Состояние актуальных файлов проверено отдельно в [аудите интеграции](INTEGRATION_AUDIT_1_0.md).

Для PR указан последний видимый Actions run каждого workflow на конкретном head SHA. Отсутствие запуска на этом SHA не устанавливает результат исторических проверок. Merge-статус взят из GitHub, достижимость подтверждена Git. На снимке 27 открытых PR и 15 merged. Пробный merge расхождений выполнялся через `git merge-tree --write-tree` без слияния веток.

## Актуальные ветки

| Ветка | SHA и дата | Назначение | Связанные PR | Связь с интеграцией | Инт. / ветка / патчи | Общие пути | Актуальность и риск |
| --- | --- | --- | --- | --- | --- | --- | --- |
| [feature/corporate-registry-mvp](https://github.com/i-strannik-i/eternal-galaxy/tree/feature/corporate-registry-mvp) | `ae56e1b632` · 2026-12-10 | Corporate Registry 0.1 — server-side organization registration | [#41](https://github.com/i-strannik-i/eternal-galaxy/pull/41) | расходится, база `0dc216ef` | 2 / 9 / 9 | 2 из 7 | Отдельный кандидат #41. Тестовый merge чистый на снимке аудита. |
| [integration/eternal-galaxy-unified-review](https://github.com/i-strannik-i/eternal-galaxy/tree/integration/eternal-galaxy-unified-review) | `72b21da858` · 2026-12-10 | Интеграционный кандидат и отчёты ревизии | [#36](https://github.com/i-strannik-i/eternal-galaxy/pull/36) | достижима, база `72b21da8` | 0 / 0 / 0 | 0 из 0 | Назначенная интеграционная ветка. |
| [main](https://github.com/i-strannik-i/eternal-galaxy/tree/main) | `c688fccb56` · 2026-12-08 | Point default documentation at Android Alpha 5.019 (#17) | — | достижима, база `c688fccb` | 525 / 0 / 0 | 0 из 0 | Основная ветка. База Draft #36. |
| [rebuild/new-eden-topology-foundation](https://github.com/i-strannik-i/eternal-galaxy/tree/rebuild/new-eden-topology-foundation) | `175df476cd` · 2026-12-10 | docs: update README with offline APK and project roadmap | — | достижима, база `175df476` | 27 / 0 / 0 | 0 из 0 | Источник топологии и APK, целиком в истории интеграции. |
| [feature/unity-validation-scene-repair-1-0](https://github.com/i-strannik-i/eternal-galaxy/tree/feature/unity-validation-scene-repair-1-0) | `5ce72878e7` · 2026-12-10 | Unity Validation & Scene Repair 1.0 | [#42](https://github.com/i-strannik-i/eternal-galaxy/pull/42) | потомок, база `72b21da8` | 0 / 3 / 3 | 0 из 21 | Проверенный отдельный кандидат. FlightPrototype восстановлен в этой ветке. |

## Интегрированные ветки

| Ветка | SHA и дата | Назначение | Связанные PR | Связь с интеграцией | Инт. / ветка / патчи | Общие пути | Актуальность и риск |
| --- | --- | --- | --- | --- | --- | --- | --- |
| [docs/auth-alpha-nickname-beta-yandex](https://github.com/i-strannik-i/eternal-galaxy/tree/docs/auth-alpha-nickname-beta-yandex) | `d688c4840f` · 2026-12-09 | AUTHENTICATION ALPHA/BETA — nickname in Alpha, Yandex ID in Beta | [#33](https://github.com/i-strannik-i/eternal-galaxy/pull/33) | расходится, база `7d233a7e` | 343 / 4 / 3 | 4 из 4 | Каноническая спецификация перенесена через #39. Отдельные исходные коммиты остаются вне истории. |
| [docs/corporate-system-1.0](https://github.com/i-strannik-i/eternal-galaxy/tree/docs/corporate-system-1.0) | `1bf6fbe7ea` · 2026-12-08 | Docs: Corporate System 1.0 | [#30](https://github.com/i-strannik-i/eternal-galaxy/pull/30) | расходится, база `7d233a7e` | 343 / 3 / 2 | 3 из 3 | Каноническая спецификация перенесена через #39. Отдельные исходные коммиты остаются вне истории. |
| [docs/initial-documentation](https://github.com/i-strannik-i/eternal-galaxy/tree/docs/initial-documentation) | `3dc2339ebc` · 2026-12-07 | docs: add DECISIONS.md | — | достижима, база `3dc2339e` | 557 / 0 / 0 | 0 из 0 | Исходная история включена. |
| [docs/new-eden-government-helios-logistics-1.0](https://github.com/i-strannik-i/eternal-galaxy/tree/docs/new-eden-government-helios-logistics-1.0) | `f21be9a479` · 2026-12-09 | NEW EDEN 1.0 — government, cities and Helios logistics | [#35](https://github.com/i-strannik-i/eternal-galaxy/pull/35) | достижима, база `f21be9a4` | 170 / 0 / 0 | 0 из 0 | Исходная история включена. |
| [feature/auth-alpha-beta-gating](https://github.com/i-strannik-i/eternal-galaxy/tree/feature/auth-alpha-beta-gating) | `4f7bdcbce9` · 2026-12-09 | Integration: Alpha/Beta auth stage gating | [#34](https://github.com/i-strannik-i/eternal-galaxy/pull/34), [#38](https://github.com/i-strannik-i/eternal-galaxy/pull/38) | достижима, база `4f7bdcbc` | 340 / 0 / 0 | 0 из 0 | Исходная история включена. |
| [integration/docs-corporate-auth-review](https://github.com/i-strannik-i/eternal-galaxy/tree/integration/docs-corporate-auth-review) | `26327ac0bf` · 2026-12-10 | Integration: Corporate System and Alpha/Beta auth specifications | [#39](https://github.com/i-strannik-i/eternal-galaxy/pull/39) | достижима, база `26327ac0` | 25 / 0 / 0 | 0 из 0 | Исходная история включена. |
| [integration/physical-logistics-reconcile](https://github.com/i-strannik-i/eternal-galaxy/tree/integration/physical-logistics-reconcile) | `9a7ca68155` · 2026-12-10 | Integration: New Eden Physical Logistics 1.0 (reconciled) | [#40](https://github.com/i-strannik-i/eternal-galaxy/pull/40) | достижима, база `9a7ca681` | 3 / 0 / 0 | 0 из 0 | Исходная история включена. |

## Исторические ветки

| Ветка | SHA и дата | Назначение | Связанные PR | Связь с интеграцией | Инт. / ветка / патчи | Общие пути | Актуальность и риск |
| --- | --- | --- | --- | --- | --- | --- | --- |
| [codex/alpha-readme-status](https://github.com/i-strannik-i/eternal-galaxy/tree/codex/alpha-readme-status) | `9b6a9cb0ed` · 2026-12-07 | Document what works in the alpha and what comes next | [#5](https://github.com/i-strannik-i/eternal-galaxy/pull/5) | эквивалентные патчи, база `77516c33` | 557 / 1 / 0 | 1 из 1 | Отдельные изменения сохранены в ветке. Перед переносом нужен предметный обзор. |
| [codex/docs-reorganization](https://github.com/i-strannik-i/eternal-galaxy/tree/codex/docs-reorganization) | `ddb789dec3` · 2026-12-08 | Organize project documentation and add Codex guidance | [#13](https://github.com/i-strannik-i/eternal-galaxy/pull/13) | расходится, база `0108b2ab` | 482 / 10 / 10 | 33 из 33 | Merge #13 вошёл в историю, часть исходных патчей различается. |
| [codex/flight-prototype](https://github.com/i-strannik-i/eternal-galaxy/tree/codex/flight-prototype) | `b2144aa745` · 2026-12-06 | Каркас Unity и прототип первого полёта | [#1](https://github.com/i-strannik-i/eternal-galaxy/pull/1) | достижима, база `b2144aa7` | 555 / 0 / 0 | 0 из 0 | История предшествующей разработки. Наличие текущего runtime проверяется отдельно. |
| [codex/new-eden-autonomous-world-tick](https://github.com/i-strannik-i/eternal-galaxy/tree/codex/new-eden-autonomous-world-tick) | `5e258a35e0` · 2026-12-08 | New Eden — run colony simulation independently of player requests | [#27](https://github.com/i-strannik-i/eternal-galaxy/pull/27) | достижима, база `5e258a35` | 401 / 0 / 0 | 0 из 0 | История предшествующей разработки. Наличие текущего runtime проверяется отдельно. |
| [codex/new-eden-economy](https://github.com/i-strannik-i/eternal-galaxy/tree/codex/new-eden-economy) | `acf216a762` · 2026-12-08 | Районы, NPC и экономика Новой Эдем | [#2](https://github.com/i-strannik-i/eternal-galaxy/pull/2) | достижима, база `acf216a7` | 480 / 0 / 0 | 0 из 0 | История предшествующей разработки. Наличие текущего runtime проверяется отдельно. |
| [codex/new-eden-economy-mvp-finish](https://github.com/i-strannik-i/eternal-galaxy/tree/codex/new-eden-economy-mvp-finish) | `c3b9474a91` · 2026-12-08 | New Eden — finish the playable economy MVP | [#26](https://github.com/i-strannik-i/eternal-galaxy/pull/26) | достижима, база `c3b9474a` | 407 / 0 / 0 | 0 из 0 | История предшествующей разработки. Наличие текущего runtime проверяется отдельно. |
| [codex/new-eden-p0-visual-pass](https://github.com/i-strannik-i/eternal-galaxy/tree/codex/new-eden-p0-visual-pass) | `d35cb29056` · 2026-12-08 | New Eden P0 — riverbanks and native vegetation | [#16](https://github.com/i-strannik-i/eternal-galaxy/pull/16) | достижима, база `d35cb290` | 459 / 0 / 0 | 0 из 0 | История предшествующей разработки. Наличие текущего runtime проверяется отдельно. |
| [codex/new-eden-p1-autonomous-workshop](https://github.com/i-strannik-i/eternal-galaxy/tree/codex/new-eden-p1-autonomous-workshop) | `2acc9e865c` · 2026-12-08 | New Eden P1 — autonomous NPC workshop production | [#19](https://github.com/i-strannik-i/eternal-galaxy/pull/19) | достижима, база `2acc9e86` | 451 / 0 / 0 | 0 из 0 | История предшествующей разработки. Наличие текущего runtime проверяется отдельно. |
| [codex/new-eden-p1-lev-unity-sync](https://github.com/i-strannik-i/eternal-galaxy/tree/codex/new-eden-p1-lev-unity-sync) | `2267130e06` · 2026-12-08 | P1: synchronize Lev's Unity behavior with server workshop shifts | [#23](https://github.com/i-strannik-i/eternal-galaxy/pull/23) | достижима, база `2267130e` | 428 / 0 / 0 | 0 из 0 | История предшествующей разработки. Наличие текущего runtime проверяется отдельно. |
| [codex/new-eden-p1-lev-utc-shifts](https://github.com/i-strannik-i/eternal-galaxy/tree/codex/new-eden-p1-lev-utc-shifts) | `36329bddda` · 2026-12-08 | P1: add UTC shifts for Lev's workshop | [#22](https://github.com/i-strannik-i/eternal-galaxy/pull/22) | достижима, база `36329bdd` | 439 / 0 / 0 | 0 из 0 | История предшествующей разработки. Наличие текущего runtime проверяется отдельно. |
| [codex/new-eden-p1-lev-workshop-role](https://github.com/i-strannik-i/eternal-galaxy/tree/codex/new-eden-p1-lev-workshop-role) | `ea5c3ad4fe` · 2026-12-08 | New Eden P1 — assign Lev as workshop lead | [#21](https://github.com/i-strannik-i/eternal-galaxy/pull/21) | достижима, база `ea5c3ad4` | 444 / 0 / 0 | 0 из 0 | История предшествующей разработки. Наличие текущего runtime проверяется отдельно. |
| [codex/new-eden-p1-resident-routines](https://github.com/i-strannik-i/eternal-galaxy/tree/codex/new-eden-p1-resident-routines) | `86eaa2e86b` · 2026-12-08 | New Eden P1 — resident duty routines | [#18](https://github.com/i-strannik-i/eternal-galaxy/pull/18) | достижима, база `86eaa2e8` | 455 / 0 / 0 | 0 из 0 | История предшествующей разработки. Наличие текущего runtime проверяется отдельно. |
| [codex/new-eden-p1-workshop-employee](https://github.com/i-strannik-i/eternal-galaxy/tree/codex/new-eden-p1-workshop-employee) | `098526c850` · 2026-12-08 | New Eden P1 — bind workshop operator to resident Lev | [#25](https://github.com/i-strannik-i/eternal-galaxy/pull/25) | достижима, база `098526c8` | 447 / 0 / 0 | 0 из 0 | История предшествующей разработки. Наличие текущего runtime проверяется отдельно. |
| [codex/new-eden-p1-workshop-shifts](https://github.com/i-strannik-i/eternal-galaxy/tree/codex/new-eden-p1-workshop-shifts) | `579cf99b2f` · 2026-12-08 | New Eden P1 — staffed workshop shifts and production tasks | [#24](https://github.com/i-strannik-i/eternal-galaxy/pull/24) | достижима, база `579cf99b` | 448 / 0 / 0 | 0 из 0 | История предшествующей разработки. Наличие текущего runtime проверяется отдельно. |
| [codex/new-eden-p1-workshop-staffing](https://github.com/i-strannik-i/eternal-galaxy/tree/codex/new-eden-p1-workshop-staffing) | `026c21ca3b` · 2026-12-08 | New Eden P1 — workshop staffing gate and capacity safety | [#20](https://github.com/i-strannik-i/eternal-galaxy/pull/20) | достижима, база `026c21ca` | 447 / 0 / 0 | 0 из 0 | История предшествующей разработки. Наличие текущего runtime проверяется отдельно. |
| [codex/new-eden-planet-atlas](https://github.com/i-strannik-i/eternal-galaxy/tree/codex/new-eden-planet-atlas) | `eab684ac0b` · 2026-12-08 | Орбитальный атлас Новой Эдем и маршруты долины | [#14](https://github.com/i-strannik-i/eternal-galaxy/pull/14) | расходится, база `acf216a7` | 480 / 2 / 2 | 14 из 18 | Отдельные изменения сохранены в ветке. Перед переносом нужен предметный обзор. |
| [codex/planet-start](https://github.com/i-strannik-i/eternal-galaxy/tree/codex/planet-start) | `f3f94d102b` · 2026-12-06 | Build New Eden settlement and introductory quests | — | достижима, база `f3f94d10` | 551 / 0 / 0 | 0 из 0 | История предшествующей разработки. Наличие текущего runtime проверяется отдельно. |
| [codex/project-docs-index](https://github.com/i-strannik-i/eternal-galaxy/tree/codex/project-docs-index) | `e29d5112a6` · 2026-12-07 | Show project documentation and alpha status in README | [#4](https://github.com/i-strannik-i/eternal-galaxy/pull/4) | эквивалентные патчи, база `f3f70d84` | 558 / 1 / 0 | 1 из 1 | Отдельные изменения сохранены в ветке. Перед переносом нужен предметный обзор. |
| [codex/readme-stage-updates](https://github.com/i-strannik-i/eternal-galaxy/tree/codex/readme-stage-updates) | `01aaec532d` · 2026-12-07 | Keep the README current after each development stage | [#6](https://github.com/i-strannik-i/eternal-galaxy/pull/6) | эквивалентные патчи, база `d3887bd4` | 556 / 1 / 0 | 1 из 1 | Отдельные изменения сохранены в ветке. Перед переносом нужен предметный обзор. |
| [codex/restart-visual-foundation](https://github.com/i-strannik-i/eternal-galaxy/tree/codex/restart-visual-foundation) | `6d2bbbc921` · 2026-12-07 | Allow orbiting the New Eden camera across the playfield | — | достижима, база `6d2bbbc9` | 536 / 0 / 0 | 0 из 0 | История предшествующей разработки. Наличие текущего runtime проверяется отдельно. |
| [codex/world-development-1-0-new-eden-v0-1](https://github.com/i-strannik-i/eternal-galaxy/tree/codex/world-development-1-0-new-eden-v0-1) | `5c1bc941d8` · 2026-12-07 | Add icon-first orbital HUD and gesture-controlled warp | — | достижима, база `5c1bc941` | 489 / 0 / 0 | 0 из 0 | История предшествующей разработки. Наличие текущего runtime проверяется отдельно. |
| [codex/world-visual-simulation-brief](https://github.com/i-strannik-i/eternal-galaxy/tree/codex/world-visual-simulation-brief) | `cff79a6b6f` · 2026-12-08 | Add mandatory world visual and simulation brief for Codex | [#15](https://github.com/i-strannik-i/eternal-galaxy/pull/15) | расходится, база `acf216a7` | 480 / 3 / 3 | 1 из 3 | Отдельные изменения сохранены в ветке. Перед переносом нужен предметный обзор. |
| [docs/world-development-1.0](https://github.com/i-strannik-i/eternal-galaxy/tree/docs/world-development-1.0) | `7fc0f8975e` · 2026-12-08 | Add New Eden visual development vertical slice specification | — | расходится, база `5f9635a4` | 529 / 14 / 14 | 0 из 14 | Отдельные изменения сохранены в ветке. Перед переносом нужен предметный обзор. |
| [integration/new-eden-consolidation](https://github.com/i-strannik-i/eternal-galaxy/tree/integration/new-eden-consolidation) | `7d233a7e3b` · 2026-12-08 | Интеграция Новой Эдем: смены Льва, экономика и фоновый тик | [#28](https://github.com/i-strannik-i/eternal-galaxy/pull/28) | достижима, база `7d233a7e` | 343 / 0 / 0 | 0 из 0 | История предшествующей разработки. Наличие текущего runtime проверяется отдельно. |

## Устаревшие или заменённые ветки

| Ветка | SHA и дата | Назначение | Связанные PR | Связь с интеграцией | Инт. / ветка / патчи | Общие пути | Актуальность и риск |
| --- | --- | --- | --- | --- | --- | --- | --- |
| [codex/alpha-download-links](https://github.com/i-strannik-i/eternal-galaxy/tree/codex/alpha-download-links) | `959eb64a7d` · 2026-12-07 | Show alpha download links on the repository homepage | [#3](https://github.com/i-strannik-i/eternal-galaxy/pull/3) | эквивалентные патчи, база `654f7a0b` | 559 / 1 / 0 | 1 из 1 | Прежний указатель на релиз. |
| [codex/alpha2-download-links](https://github.com/i-strannik-i/eternal-galaxy/tree/codex/alpha2-download-links) | `7d5a2f463e` · 2026-12-07 | Link the Alpha 2 Android and Windows builds | [#7](https://github.com/i-strannik-i/eternal-galaxy/pull/7) | эквивалентные патчи, база `ff1089b7` | 555 / 1 / 0 | 1 из 1 | Прежний указатель на релиз. |
| [codex/alpha3-download-links](https://github.com/i-strannik-i/eternal-galaxy/tree/codex/alpha3-download-links) | `9ac64de3d1` · 2026-12-07 | Point testers to the Alpha 3 Android and Windows builds | [#8](https://github.com/i-strannik-i/eternal-galaxy/pull/8) | эквивалентные патчи, база `6e5b390b` | 554 / 1 / 0 | 1 из 1 | Прежний указатель на релиз. |
| [codex/alpha4-download-links](https://github.com/i-strannik-i/eternal-galaxy/tree/codex/alpha4-download-links) | `837b68213d` · 2026-12-07 | Show the Alpha 4 joystick and Eskin indicators | [#9](https://github.com/i-strannik-i/eternal-galaxy/pull/9) | эквивалентные патчи, база `36d35e4e` | 553 / 1 / 0 | 1 из 1 | Прежний указатель на релиз. |
| [codex/alpha5-download-links](https://github.com/i-strannik-i/eternal-galaxy/tree/codex/alpha5-download-links) | `1f0a0d3be3` · 2026-12-07 | Show the four-digit Wi-Fi pairing and Alpha 5 downloads | [#10](https://github.com/i-strannik-i/eternal-galaxy/pull/10) | эквивалентные патчи, база `67e54698` | 552 / 1 / 0 | 1 из 1 | Прежний указатель на релиз. |
| [codex/alpha6-download-links](https://github.com/i-strannik-i/eternal-galaxy/tree/codex/alpha6-download-links) | `931119e520` · 2026-12-07 | Show the tested BlueStacks pairing and Alpha 6 downloads | [#11](https://github.com/i-strannik-i/eternal-galaxy/pull/11) | эквивалентные патчи, база `75aa6e5f` | 551 / 1 / 0 | 1 из 1 | Прежний указатель на релиз. |
| [codex/alpha7-download-links](https://github.com/i-strannik-i/eternal-galaxy/tree/codex/alpha7-download-links) | `54f0a28371` · 2026-12-07 | Show the Alpha 7 chat and movable map controls | [#12](https://github.com/i-strannik-i/eternal-galaxy/pull/12) | эквивалентные патчи, база `689c72df` | 550 / 1 / 0 | 1 из 1 | Прежний указатель на релиз. |
| [codex/android-5019-download-links](https://github.com/i-strannik-i/eternal-galaxy/tree/codex/android-5019-download-links) | `d001b4b4a7` · 2026-12-08 | Обновить ссылки на APK Альфа 5,019 в main | [#17](https://github.com/i-strannik-i/eternal-galaxy/pull/17) | эквивалентные патчи, база `f1c71150` | 526 / 1 / 0 | 3 из 3 | Прежний указатель на релиз. |
| [docs/client-server-security-update-1.0](https://github.com/i-strannik-i/eternal-galaxy/tree/docs/client-server-security-update-1.0) | `d4938b7fc3` · 2026-12-08 | SUPERSEDED — previous security architecture draft (see PR #33) | [#31](https://github.com/i-strannik-i/eternal-galaxy/pull/31) | расходится, база `7d233a7e` | 343 / 3 / 3 | 2 из 3 | Заменено политикой Alpha/Beta из #33/#38/#39. |
| [feature/account-auth-1.0](https://github.com/i-strannik-i/eternal-galaxy/tree/feature/account-auth-1.0) | `b77f3306e1` · 2026-12-08 | SUPERSEDED — password authentication (do not merge) | [#32](https://github.com/i-strannik-i/eternal-galaxy/pull/32) | расходится, база `7d233a7e` | 343 / 11 / 11 | 3 из 5 | Заменено политикой Alpha/Beta из #33/#38/#39. |
| [feature/new-eden-physical-logistics](https://github.com/i-strannik-i/eternal-galaxy/tree/feature/new-eden-physical-logistics) | `5ed2fbd21d` · 2026-12-08 | Integration: New Eden physical logistics 1.0 | [#29](https://github.com/i-strannik-i/eternal-galaxy/pull/29), [#37](https://github.com/i-strannik-i/eternal-galaxy/pull/37) | расходится, база `7d233a7e` | 343 / 64 / 62 | 12 из 15 | Первая реализация логистики. Для интеграции использован #40. Тестовый merge #37 выявил конфликты. |

## Пробное объединение расходящихся веток

Проверены 21 расходящаяся ветка через `git merge-tree --write-tree` на зафиксированных SHA. В 19 случаях выявлены конфликты. Head 25 веток достижим из интеграционного снимка. Ветка #42 является его прямым потомком с тремя дополнительными коммитами.

| Ветка | Результат пробного merge |
| --- | --- |
| `codex/alpha-download-links` | 1 конфликт по сообщениям Git |
| `codex/alpha-readme-status` | 1 конфликт по сообщениям Git |
| `codex/alpha2-download-links` | 1 конфликт по сообщениям Git |
| `codex/alpha3-download-links` | 1 конфликт по сообщениям Git |
| `codex/alpha4-download-links` | 1 конфликт по сообщениям Git |
| `codex/alpha5-download-links` | 1 конфликт по сообщениям Git |
| `codex/alpha6-download-links` | 1 конфликт по сообщениям Git |
| `codex/alpha7-download-links` | 1 конфликт по сообщениям Git |
| `codex/android-5019-download-links` | 2 конфликта по сообщениям Git |
| `codex/docs-reorganization` | 8 конфликтов по сообщениям Git |
| `codex/new-eden-planet-atlas` | 11 конфликтов по сообщениям Git |
| `codex/project-docs-index` | 1 конфликт по сообщениям Git |
| `codex/readme-stage-updates` | 1 конфликт по сообщениям Git |
| `codex/world-visual-simulation-brief` | 1 конфликт по сообщениям Git |
| `docs/auth-alpha-nickname-beta-yandex` | 4 конфликта по сообщениям Git |
| `docs/client-server-security-update-1.0` | 2 конфликта по сообщениям Git |
| `docs/corporate-system-1.0` | 2 конфликта по сообщениям Git |
| `docs/world-development-1.0` | Чистый |
| `feature/account-auth-1.0` | 1 конфликт по сообщениям Git |
| `feature/corporate-registry-mvp` | Чистый |
| `feature/new-eden-physical-logistics` | 6 конфликтов по сообщениям Git |

## Открытые PR

| PR | Статус | Цель | Head и интеграция | CI на head SHA | Оставшаяся работа |
| --- | --- | --- | --- | --- | --- |
| [#1](https://github.com/i-strannik-i/eternal-galaxy/pull/1) Каркас Unity и прототип первого полёта | Draft | main | `b2144aa745` · head достижим | Нет доступного Actions на head SHA | Исторический срез. Проверить остаточное назначение PR и доступность runtime. |
| [#2](https://github.com/i-strannik-i/eternal-galaxy/pull/2) Районы, NPC и экономика Новой Эдем | Draft | codex/restart-visual-foundation | `acf216a762` · head достижим | Нет доступного Actions на head SHA | Исторический срез. Проверить остаточное назначение PR и доступность runtime. |
| [#14](https://github.com/i-strannik-i/eternal-galaxy/pull/14) Орбитальный атлас Новой Эдем и маршруты долины | Draft | codex/new-eden-economy | `eab684ac0b` · 2 вне истории / 2 уникальных патчей | Нет доступного Actions на head SHA | Проверить отдельные изменения перед возможным переносом. |
| [#15](https://github.com/i-strannik-i/eternal-galaxy/pull/15) Add mandatory world visual and simulation brief for Codex | Открыт | codex/new-eden-economy | `cff79a6b6f` · 3 вне истории / 3 уникальных патчей | Нет доступного Actions на head SHA | Проверить отдельные изменения перед возможным переносом. |
| [#16](https://github.com/i-strannik-i/eternal-galaxy/pull/16) New Eden P0 — riverbanks and native vegetation | Draft | codex/new-eden-economy | `d35cb29056` · head достижим | Нет доступного Actions на head SHA | Исторический срез. Проверить остаточное назначение PR и доступность runtime. |
| [#18](https://github.com/i-strannik-i/eternal-galaxy/pull/18) New Eden P1 — resident duty routines | Draft | codex/new-eden-p0-visual-pass | `86eaa2e86b` · head достижим | Нет доступного Actions на head SHA | Исторический срез. Проверить остаточное назначение PR и доступность runtime. |
| [#19](https://github.com/i-strannik-i/eternal-galaxy/pull/19) New Eden P1 — autonomous NPC workshop production | Draft | codex/new-eden-p1-resident-routines | `2acc9e865c` · head достижим | Нет доступного Actions на head SHA | Исторический срез. Проверить остаточное назначение PR и доступность runtime. |
| [#20](https://github.com/i-strannik-i/eternal-galaxy/pull/20) New Eden P1 — workshop staffing gate and capacity safety | Draft | codex/new-eden-p1-autonomous-workshop | `026c21ca3b` · head достижим | Нет доступного Actions на head SHA | Исторический срез. Проверить остаточное назначение PR и доступность runtime. |
| [#21](https://github.com/i-strannik-i/eternal-galaxy/pull/21) New Eden P1 — assign Lev as workshop lead | Draft | codex/new-eden-p1-workshop-staffing | `ea5c3ad4fe` · head достижим | Нет доступного Actions на head SHA | Исторический срез. Проверить остаточное назначение PR и доступность runtime. |
| [#22](https://github.com/i-strannik-i/eternal-galaxy/pull/22) P1: add UTC shifts for Lev's workshop | Draft | codex/new-eden-p1-lev-workshop-role | `36329bddda` · head достижим | Нет доступного Actions на head SHA | Исторический срез. Проверить остаточное назначение PR и доступность runtime. |
| [#23](https://github.com/i-strannik-i/eternal-galaxy/pull/23) P1: synchronize Lev's Unity behavior with server workshop shifts | Draft | codex/new-eden-p1-lev-utc-shifts | `2267130e06` · head достижим | Нет доступного Actions на head SHA | Исторический срез. Проверить остаточное назначение PR и доступность runtime. |
| [#24](https://github.com/i-strannik-i/eternal-galaxy/pull/24) New Eden P1 — staffed workshop shifts and production tasks | Draft | codex/new-eden-p1-autonomous-workshop | `579cf99b2f` · head достижим | Нет доступного Actions на head SHA | Исторический срез. Проверить остаточное назначение PR и доступность runtime. |
| [#25](https://github.com/i-strannik-i/eternal-galaxy/pull/25) New Eden P1 — bind workshop operator to resident Lev | Draft | codex/new-eden-p1-workshop-shifts | `098526c850` · head достижим | Нет доступного Actions на head SHA | Исторический срез. Проверить остаточное назначение PR и доступность runtime. |
| [#26](https://github.com/i-strannik-i/eternal-galaxy/pull/26) New Eden — finish the playable economy MVP | Draft | codex/new-eden-p1-workshop-employee | `c3b9474a91` · head достижим | [New Eden economy validation · success](https://github.com/i-strannik-i/eternal-galaxy/actions/runs/48070737336) | Исторический срез. Проверить остаточное назначение PR и доступность runtime. |
| [#27](https://github.com/i-strannik-i/eternal-galaxy/pull/27) New Eden — run colony simulation independently of player requests | Draft | codex/new-eden-economy-mvp-finish | `5e258a35e0` · head достижим | [New Eden economy validation · success](https://github.com/i-strannik-i/eternal-galaxy/actions/runs/48074040873) | Исторический срез. Проверить остаточное назначение PR и доступность runtime. |
| [#28](https://github.com/i-strannik-i/eternal-galaxy/pull/28) Интеграция Новой Эдем: смены Льва, экономика и фоновый тик | Draft | main | `7d233a7e3b` · head достижим | [New Eden economy validation · failure](https://github.com/i-strannik-i/eternal-galaxy/actions/runs/48091583659) | Исторический срез. Проверить остаточное назначение PR и доступность runtime. |
| [#29](https://github.com/i-strannik-i/eternal-galaxy/pull/29) New Eden: Physical Logistics 1.0 — quarry extraction and cargo batches | Draft | integration/new-eden-consolidation | `5ed2fbd21d` · 64 вне истории / 62 уникальных патчей | [New Eden economy validation · success](https://github.com/i-strannik-i/eternal-galaxy/actions/runs/48150250531) | История исходной логистики. Сверить остатки с #40, прямой merge не использовать. |
| [#30](https://github.com/i-strannik-i/eternal-galaxy/pull/30) Docs: Corporate System 1.0 | Draft | integration/new-eden-consolidation | `1bf6fbe7ea` · 3 вне истории / 2 уникальных патчей | [New Eden economy validation · success](https://github.com/i-strannik-i/eternal-galaxy/actions/runs/48135435919) | Спецификации уже внесены #39. Сверить отличия перед любым переносом. |
| [#31](https://github.com/i-strannik-i/eternal-galaxy/pull/31) SUPERSEDED — previous security architecture draft (see PR #33) | Draft | integration/new-eden-consolidation | `d4938b7fc3` · 3 вне истории / 3 уникальных патчей | [New Eden economy validation · success](https://github.com/i-strannik-i/eternal-galaxy/actions/runs/48152615032) | Заменён действующей политикой Alpha/Beta. История сохранена. |
| [#32](https://github.com/i-strannik-i/eternal-galaxy/pull/32) SUPERSEDED — password authentication (do not merge) | Draft | integration/new-eden-consolidation | `b77f3306e1` · 11 вне истории / 11 уникальных патчей | [New Eden economy validation · failure](https://github.com/i-strannik-i/eternal-galaxy/actions/runs/48153297054) | Заменён действующей политикой Alpha/Beta. История сохранена. |
| [#33](https://github.com/i-strannik-i/eternal-galaxy/pull/33) AUTHENTICATION ALPHA/BETA — nickname in Alpha, Yandex ID in Beta | Draft | integration/new-eden-consolidation | `d688c4840f` · 4 вне истории / 3 уникальных патчей | [New Eden economy validation · success](https://github.com/i-strannik-i/eternal-galaxy/actions/runs/48252164360) | Спецификации уже внесены #39. Сверить отличия перед любым переносом. |
| [#34](https://github.com/i-strannik-i/eternal-galaxy/pull/34) AUTH STAGE GATING — nickname-only Alpha, Yandex ID Beta | Draft | integration/new-eden-consolidation | `4f7bdcbce9` · head достижим | [New Eden economy validation · failure](https://github.com/i-strannik-i/eternal-galaxy/actions/runs/48514694603) | История включена. Сверить цели с действующим решением перед закрытием. |
| [#35](https://github.com/i-strannik-i/eternal-galaxy/pull/35) NEW EDEN 1.0 — government, cities and Helios logistics | Draft | integration/new-eden-consolidation | `f21be9a479` · head достижим | [New Eden economy validation · success](https://github.com/i-strannik-i/eternal-galaxy/actions/runs/48349506288) | История включена. Сверить цели с действующим решением перед закрытием. |
| [#36](https://github.com/i-strannik-i/eternal-galaxy/pull/36) ETERNAL GALAXY — unified integration candidate (New Eden foundation) | Draft | main | `72b21da858` · head достижим | [Сервер Linux/Windows · success](https://github.com/i-strannik-i/eternal-galaxy/actions/runs/48520827085) | Сохранить Draft. Проверки и остаток работ приведены в аудите интеграции. |
| [#37](https://github.com/i-strannik-i/eternal-galaxy/pull/37) Integration: New Eden physical logistics 1.0 | Draft | integration/eternal-galaxy-unified-review | `5ed2fbd21d` · 64 вне истории / 62 уникальных патчей | [New Eden economy validation · success](https://github.com/i-strannik-i/eternal-galaxy/actions/runs/48150250531) | История исходной логистики. Сверить остатки с #40, прямой merge не использовать. |
| [#41](https://github.com/i-strannik-i/eternal-galaxy/pull/41) Corporate Registry 0.1 — server-side organization registration | Открыт | integration/eternal-galaxy-unified-review | `ae56e1b632` · 9 вне истории / 9 уникальных патчей | [New Eden economy validation · success](https://github.com/i-strannik-i/eternal-galaxy/actions/runs/48518072718) | Оставить открытым. Ревью реестра и повторные тесты на обновлённой базе. |
| [#42](https://github.com/i-strannik-i/eternal-galaxy/pull/42) Unity Validation & Scene Repair 1.0 | Draft | integration/eternal-galaxy-unified-review | `5ce72878e7` · 3 вне истории / 3 уникальных патча | [Windows](https://github.com/i-strannik-i/eternal-galaxy/actions/runs/48529958399), [Android](https://github.com/i-strannik-i/eternal-galaxy/actions/runs/48529958457), [топология](https://github.com/i-strannik-i/eternal-galaxy/actions/runs/48529969578), [сервер](https://github.com/i-strannik-i/eternal-galaxy/actions/runs/48529969503) · success | Ревью восстановления FlightPrototype, импортёра и CI. |

## Завершённые PR

| PR | Статус | Цель | Head и интеграция | CI на head SHA | Оставшаяся работа |
| --- | --- | --- | --- | --- | --- |
| [#3](https://github.com/i-strannik-i/eternal-galaxy/pull/3) Show alpha download links on the repository homepage | Merged | main | `959eb64a7d` · merge `f3f70d84` достижим | Нет доступного Actions на head SHA | Сохранить как запись истории. |
| [#4](https://github.com/i-strannik-i/eternal-galaxy/pull/4) Show project documentation and alpha status in README | Merged | main | `e29d5112a6` · merge `77516c33` достижим | Нет доступного Actions на head SHA | Сохранить как запись истории. |
| [#5](https://github.com/i-strannik-i/eternal-galaxy/pull/5) Document what works in the alpha and what comes next | Merged | main | `9b6a9cb0ed` · merge `d3887bd4` достижим | Нет доступного Actions на head SHA | Сохранить как запись истории. |
| [#6](https://github.com/i-strannik-i/eternal-galaxy/pull/6) Keep the README current after each development stage | Merged | main | `01aaec532d` · merge `ff1089b7` достижим | Нет доступного Actions на head SHA | Сохранить как запись истории. |
| [#7](https://github.com/i-strannik-i/eternal-galaxy/pull/7) Link the Alpha 2 Android and Windows builds | Merged | main | `7d5a2f463e` · merge `6e5b390b` достижим | Нет доступного Actions на head SHA | Сохранить как запись истории. |
| [#8](https://github.com/i-strannik-i/eternal-galaxy/pull/8) Point testers to the Alpha 3 Android and Windows builds | Merged | main | `9ac64de3d1` · merge `36d35e4e` достижим | Нет доступного Actions на head SHA | Сохранить как запись истории. |
| [#9](https://github.com/i-strannik-i/eternal-galaxy/pull/9) Show the Alpha 4 joystick and Eskin indicators | Merged | main | `837b68213d` · merge `67e54698` достижим | Нет доступного Actions на head SHA | Сохранить как запись истории. |
| [#10](https://github.com/i-strannik-i/eternal-galaxy/pull/10) Show the four-digit Wi-Fi pairing and Alpha 5 downloads | Merged | main | `1f0a0d3be3` · merge `75aa6e5f` достижим | Нет доступного Actions на head SHA | Сохранить как запись истории. |
| [#11](https://github.com/i-strannik-i/eternal-galaxy/pull/11) Show the tested BlueStacks pairing and Alpha 6 downloads | Merged | main | `931119e520` · merge `689c72df` достижим | Нет доступного Actions на head SHA | Сохранить как запись истории. |
| [#12](https://github.com/i-strannik-i/eternal-galaxy/pull/12) Show the Alpha 7 chat and movable map controls | Merged | main | `54f0a28371` · merge `4fbd1755` достижим | Нет доступного Actions на head SHA | Сохранить как запись истории. |
| [#13](https://github.com/i-strannik-i/eternal-galaxy/pull/13) Organize project documentation and add Codex guidance | Merged | codex/new-eden-economy | `ddb789dec3` · merge `b1fdddd6` достижим | Нет доступного Actions на head SHA | Сохранить как запись истории. |
| [#17](https://github.com/i-strannik-i/eternal-galaxy/pull/17) Обновить ссылки на APK Альфа 5,019 в main | Merged | main | `d001b4b4a7` · merge `c688fccb` достижим | Нет доступного Actions на head SHA | Сохранить как запись истории. |
| [#38](https://github.com/i-strannik-i/eternal-galaxy/pull/38) Integration: Alpha/Beta auth stage gating | Merged | integration/eternal-galaxy-unified-review | `4f7bdcbce9` · merge `2cbc5b13` достижим | [New Eden economy validation · failure](https://github.com/i-strannik-i/eternal-galaxy/actions/runs/48514694603) | Сохранить как запись истории. |
| [#39](https://github.com/i-strannik-i/eternal-galaxy/pull/39) Integration: Corporate System and Alpha/Beta auth specifications | Merged | integration/eternal-galaxy-unified-review | `26327ac0bf` · merge `235faa6c` достижим | [New Eden economy validation · failure](https://github.com/i-strannik-i/eternal-galaxy/actions/runs/48514743561) | Сохранить как запись истории. |
| [#40](https://github.com/i-strannik-i/eternal-galaxy/pull/40) Integration: New Eden Physical Logistics 1.0 (reconciled) | Merged | integration/eternal-galaxy-unified-review | `9a7ca68155` · merge `0dc216ef` достижим | [New Eden economy validation · success](https://github.com/i-strannik-i/eternal-galaxy/actions/runs/48515897127) | Сохранить как запись истории. |

## PR, требующие дополнительной проверки

| PR | Что проверить |
| --- | --- |
| #14, #15 | Уникальные патчи атласа и визуального брифа, их применимость после перезапуска клиента. |
| #28 | Последний видимый run на head завершился ошибкой. Успешный прогон раннего SHA остаётся историческим. |
| #29, #37 | Исходная ветка расходится с интеграцией. Пробный merge #37 на `72b21da` показал шесть конфликтов, включая modify/delete в `PlanetStart.Settlement.cs`. Использовать текущий срез #40 для сопоставления оставшихся изменений. |
| #30, #33 | Сопоставить ранние редакции с каноническими спецификациями #39. |
| #34, #38, #39 | Старые неуспешные проверки не перенесены на интеграционную базу. На её SHA серверный CI прошёл. |
| #36 | Повторить проверки собранного кандидата и проверить Unity runtime до решения о merge. |
| #41 | `CorporateSystem.cs`, API и тесты отсутствуют в интеграции. Тестовый merge на исходном снимке чистый. Оставить PR открытым. |
| #42 | Оставить Draft до ревью. FlightPrototype, импортёр и Unity CI проверены в отдельной ветке. |

## Дополнение к реестру — 10 декабря 2026, после PR #42

Состояние GitHub перепроверено после слияния #42. Исторические таблицы выше отражают прежний снимок и не должны трактоваться как текущий merge-статус.

| PR / ветка | Текущее состояние | Интеграционный commit | Комментарий |
| --- | --- | --- | --- |
| #41 Corporate Registry 0.1 | CLOSED / MERGED | `afd6bb7fc3c6f22037b43dcff9a3892b7e4779b8` | Вошёл в `integration/eternal-galaxy-unified-review`. |
| #43 Unity Scene Repair 1.1 | CLOSED / MERGED | `5e8f8e6a31d22a9ec14189e9598a6a2a97d5dc6c` | Вошёл в integration; восстановление FlightPrototype и исходного GUID. |
| #42 Unity Validation & Scene Repair 1.0 | CLOSED / MERGED | `f11305d44ce92bd4b7d6997d2a08ef5a668eec08` | Вошли уникальные изменения validation/importer/CI. |
| #36 Unified Integration Candidate | OPEN / DRAFT | head `f11305d44ce92bd4b7d6997d2a08ef5a668eec08` | Остаётся кандидатом integration → main; не сливать без отдельного разрешения. |

Текущая интеграционная ветка: `f11305d44ce92bd4b7d6997d2a08ef5a668eec08`. Сравнение с `main`: ahead 547, behind 0. Ветка #42 сохраняется как историческая исходная ветка; удаление веток не выполнялось.



## Актуальный реестр GitHub — 11 декабря 2026

Снимок: **53 branches / 46 PRs**. До очистки: 27 open, 19 merged. Интеграционная ветка `integration/eternal-galaxy-unified-review` на `ff07d1163e730aed5fa6a1865742b7ffec0f8877`; `main` на `c688fccb56e6476d94784d0bd896ff5b001ebf0f`. Integration ahead 559 / behind 0. PR #36 — OPEN/Draft, его head совпадает с текущей integration. `main` не изменялся.

### Новые результаты

| PR | Состояние на 11 декабря | Решение аудита |
| --- | --- | --- |
| #45 New Eden World Integration & Android Build 1.0 | CLOSED / MERGED; merge SHA `61d5e9a4f5f114cb9311d25dd1fef528cc48a579` | Принят в integration. PR CI на точном head прошёл четыре workflow; автоматические push runs на merge SHA завершились failure примерно за 3 секунды без шагов/логов, поэтому CI merge SHA не подтверждён. |
| #46 New Eden Mobile Controls & Alpha Build 1.0 | OPEN / Draft; head `f3361a3347f50a28923033045b87fbbe297f54ae` | Не сливать. 93 ahead / 23 behind относительно integration HEAD `6ef006e`; 21 файл, +1,443 / −81; `mergeable=false`, `dirty`. Четыре workflow failure до назначения runner (runner_id=0, steps=[]). Включает мобильный ввод, но также погоду/ветер, флору, wildlife, shaders и Android build. |
| #29 и #37 Physical Logistics | OPEN; один и тот же head `5ed2fbd21d10f5bc0b0b64fadb8c31cee5f41924` | Дубликаты старого исходного PR. #40 уже выборочно перенёс серверную реализацию; старый Unity settlement identity файл намеренно отложен. Не сливать повторно. |
| #30 Corporate System docs | OPEN, старая ветка | Документ выборочно перенесён через #39; повторное слияние не требуется. |
| #33 Authentication Alpha/Beta docs | OPEN, старая ветка | Спецификация выборочно перенесена через #39; повторное слияние не требуется. |
| #34 Auth stage gating | OPEN, старая ветка | Код выборочно перенесён через #38; повторное слияние не требуется. |
| #31 / #32 | OPEN, titles помечены SUPERSEDED | Не сливать; закрыть как устаревшие после регистрации этого аудита. |
| #28 | OPEN, прежняя integration → main | Head уже предок текущей integration. Текущий интеграционный кандидат — #36; #28 не переносить в main. |
| #35 и #1/#2/#16/#18–27 | OPEN, исторические stacked PR | Сравнение показывает, что их commit heads уже находятся позади текущей integration; новых commit-вершин для повторного merge нет. |
| #14 / #15 | CLOSED, NOT MERGED | Содержательный аудит завершён 11.12.2026. #14 закрыт из-за неподтверждённой геометрии атласа/координат и устаревшей базы; #15 — из-за дублирования канонических документов и конфликта климатических требований. Комментарии оставлены, ветки сохранены. |
| #36 | OPEN / Draft | 581 commits, 306 файлов, +123,868 / −839; 581 ahead / 0 behind на head `6ef006e`. GitHub `mergeable=true`, но `unstable`; 4 workflow failures до назначения runner, review нет. Не сливать без содержательных CI-проверок и отдельного разрешения. |

### Политика очистки

Исторические ветки не удалять. PR, чей head уже содержится в текущей integration, закрывать как superseded/duplicate только после записи точного заменившего PR. PR #29/#37 закрывать с ссылкой на выборочный merge #40; #30/#33 — на #39; #34 — на #38; #31/#32 — как явно superseded. PR #28 и stacked PR закрывать как уже включённые в интеграционную историю, не утверждая, что они были merged в `main`. #14, #15, #36 и #46 оставить открытыми.


## Результат очистки — 11 декабря 2026

Проведена проверка всех 46 PR и 53 веток. После слияния #45 и закрытия устаревших кандидатов текущее распределение: **20 merged / 24 closed unmerged / 2 open**. Ветки не удалялись.

### Открытые PR после завершения аудита

| PR | Состояние | Действие |
| --- | --- | --- |
| #36 | OPEN / Draft | Единый integration → main; CI не стартовал из-за runner provisioning failure. Не переводить в Ready и не сливать до содержательных проверок и отдельного разрешения. |
| #46 | OPEN / Draft | Заблокирован: 93 ahead / 23 behind, 21 файл, `mergeable=false`; CI jobs завершились до назначения runner. Не сливать и не ребейзить. |

### Закрытые как устаревшие/уже представленные

- #1, #2, #16, #18–28, #35 — их commit heads уже находятся позади текущей integration; самостоятельного нового commit delta для повторного merge нет.
- #29 и #37 — одинаковая исходная ветка/head; серверная логистика выборочно перенесена через #40. Старый Unity settlement identity файл был явно отложен в #40, поэтому эти PR не должны использоваться как полный пакет.
- #30 и #33 — спецификации выборочно перенесены через #39.
- #34 — stage gating выборочно перенесён через #38.
- #31 и #32 — ранее явно помечены SUPERSEDED; закрыты без переноса.

Закрытие старых PR не удаляет их ветки и не означает merge в `main`. Исторические изменения доступны в Git. Все решения о merge в рамках очистки ограничены текущей integration; `main` остался на `c688fccb56e6476d94784d0bd896ff5b001ebf0f`.

Снимок исходников до финальных документационных обновлений: `ff07d1163e730aed5fa6a1865742b7ffec0f8877` (565 ahead / 0 behind относительно main). Последующие коммиты этого аудита меняют только STATUS и аудиторские документы. Планетарная ветка `feature/new-eden-planetary-world-1-1`: актуально 21 ahead / 17 behind, 11 изменённых файлов; не трогалась.


Промежуточный снимок после первичного обновления аудита: `7784c1c4289d39e8f11822de6288a59335e96ad8` (568 ahead / 0 behind относительно main). Последующие коммиты этого прохода меняли только STATUS и аудиторские документы; кодовые исходники, сцены и ресурсы не менялись.


## Дополнение: завершённое ревью PR #14 и #15 — 11 декабря 2026

- PR #14 и #15 содержательно проверены и закрыты **без merge**. Оба были направлены в устаревшую базу `codex/new-eden-economy`, а не в integration; каждый имел общий предок с integration на `acf216a` и отставал на 530 коммитов.
- #14: 18 файлов, включая изменения старого PlanetStart, шейдеров, атласа и стартовой долины. Отклонён как пакет из-за неподтверждённой геометрии материков/координат и необходимости повторной адаптации и runtime-проверок.
- #15: 3 документационных файла. Не перенесён: новый общий brief дублирует существующие канонические источники, самоназначает статус APPROVED и содержит погодные требования, конфликтующие с упрощённой климатической моделью.
- Комментарии с основаниями закрытия опубликованы в PR #14 и #15. Ветки сохранены.
- После закрытия #14/#15 открыты только PR #36 (Draft → main) и PR #46 (Draft, blocked). `main` не менялся; PR #36 не слит; PR #46 не обновлялся и не слит; GitHub Actions вручную не запускались.
- Интеграционный HEAD до этих документационных обновлений: `7373f8a8796e916124ff7561cfd50bfb7d47299f`. Содержимое исходников не менялось при этом аудите.

## Финальная сверка после закрытия #14/#15 — 11 декабря 2026

- Integration HEAD: `6f2cd0096efc7794656a530316e92ea9b1b17d7d`; сравнение с `main`: 578 ahead / 0 behind. `main` остаётся `c688fccb56e6476d94784d0bd896ff5b001ebf0f`.
- PR inventory: 46 всего; 20 merged, 24 closed unmerged, 2 open (#36 и #46). Ветки: 53; ветки #14/#15 не удалялись.
- PR #36 открыт Draft → main, его head совпадает с текущей integration HEAD; merge не выполнялся.
- PR #46 открыт Draft → integration, head `f3361a3347f50a28923033045b87fbbe297f54ae`; compare 93 ahead / 20 behind, 21 файл, GitHub `mergeable=false`. Блокировка сохраняется.
- `feature/new-eden-planetary-world-1-1`: 21 ahead / 20 behind, 11 файлов; не ребейзилась и не сливалась.
- Изменения в этом проходе — только три аудиторских/статусных документа. GitHub Actions вручную не запускались.
## Финальная проверка PR #36 и #46 — 11 декабря 2026

### Текущий снимок на момент проверки
- Integration HEAD до этого документационного коммита: `fed55a0b44fa541452887c51de8fc379dfae1afe`; `main`: `c688fccb56e6476d94784d0bd896ff5b001ebf0f`; compare: 582 ahead / 0 behind.
- PR inventory: 46 всего; 20 merged / 24 closed unmerged / 2 open (#36 и #46); 53 ветки.
- #14/#15 закрыты без merge после содержательного аудита; их ветки сохранены.

### PR #36
- OPEN / Draft → `main`; head совпадает с integration на контрольном SHA `6ef006ee273644fb6b1d11a30c5d3c085b32b2b8`, далее автоматически следует integration.
- 581 commits, 306 changed files, +123,868 / −839; 581 ahead / 0 behind на контрольном head.
- GitHub `mergeable=true`, `mergeable_state=unstable`; review submissions и inline review threads отсутствуют.
- Все четыре workflow failed до запуска runner. Пять jobs имеют `runner_id=0`, пустой `runner_name`, `runner_group_id=0`, `steps=[]`; завершение за 1–2 секунды. Job logs вернули 404 BlobNotFound. Это общий pre-runner failure, а не содержательный результат тестирования.
- Решение: оставить Draft, не переводить в Ready и не сливать до восстановления CI и содержательных проверок; требуется отдельное явное разрешение владельца.

### PR #46
- OPEN / Draft; head `f3361a3347f50a28923033045b87fbbe297f54ae`; на контрольном integration SHA `6ef006e` — 93 ahead / 23 behind, 21 changed file, +1,443 / −81; `mergeable=false`, `dirty`.
- Четыре workflow failed до назначения runner; все jobs `runner_id=0`, пустой runner, `steps=[]`, logs недоступны. На PR #36 наблюдается та же ошибка provisioning.
- Помимо мобильного управления PR меняет погоду/сезоны/ветер, флору, shaders, wildlife и Android build. Погодные изменения требуют сверки с упрощённой климатической моделью; Android build частично дублирует уже слитый #45.
- Решение: оставить Draft и заблокированным; не сливать и не ребейзить. При отдельном согласовании выделить мобильный ввод в самостоятельный patch на актуальной базе.

### Ограничения этого прохода
- GitHub Actions вручную не запускались, rerun не запрашивались.
- `main` не менялся; PR #36 не слит; PR #46 не обновлялся.
- Код, сцены, ресурсы и workflow не менялись. Изменялись только аудиторские документы и комментарии PR.
- Планетарная ветка `feature/new-eden-planetary-world-1-1` не тронута; на контрольном снимке `7373f8a` была 21 ahead / 17 behind.
## Контрольная сверка ref-ов — 11 декабря 2026

Точные значения GitHub Compare API на контрольном HEAD `12e77b96ec4e7ecee2c7333ac2f986c46c75ebfd` (до следующего документационного коммита):
- integration → main: 584 ahead / 0 behind;
- PR #46 head `f3361a3347f50a28923033045b87fbbe297f54ae` относительно integration: 93 ahead / 26 behind, 21 файл;
- `feature/new-eden-planetary-world-1-1` относительно integration: 21 ahead / 26 behind, 11 файлов.

Предыдущие контрольные снимки:
- `6f2cd0096efc7794656a530316e92ea9b1b17d7d`: integration 578/0; PR #46 93/20; planetary feature 21/20.
- `6ef006ee273644fb6b1d11a30c5d3c085b32b2b8`: integration 581/0; PR #46 93/23; planetary feature 21/23.
- `fed55a0b44fa541452887c51de8fc379dfae1afe`: integration 582/0; PR #46 93/24.

Разница в behind count отражает продвижение integration только документальными коммитами. Ни PR #46, ни planetary feature branch не обновлялись. `main` не менялся.