## Новый путь игрока Новой Эдем → первый собственный корабль · 18 декабря 2026

- Рабочая ветка: `feature/new-eden-player-onboarding-journey-1-0`.
- База: `integration/alpha-rc-integrated` · `cdf83b8e0754960bf63ce63b353a7726208c3d78`.
- Добавлена спецификация `docs/02_GAMEPLAY/NEW_PLAYER_JOURNEY_NEW_EDEN_TO_FIRST_SHIP_1_0.md`; каноническая дорожная карта дополнена PJ-01…PJ-08.
- Решённый порядок: «Первый сигнал» → «Полевые образцы» → Академия ВКС → пять существующих уроков → итоговый разбор/квалификация/сдача «Кадета» → первый оплачиваемый контракт → комплектующие и производство существующего «Керна» → первый самостоятельный рейс → свободная жизнь.
- Утверждены требования к универсальному наземному режиму: посадка `LANDED`, высадка `ON_FOOT`, возвращение `IN_SHIP`, свободный обзор и взаимодействие на разрешённых наземных площадках в онлайне и офлайне.
- **Фактически выполнено в этой ветке:** документация; PJ-01 в Unity-коде (переход от Льва к Академии, автоматическая цель навигации, блокировка обучения до вводной цепочки, диалог/приглашение Таи); серверное хранение прогресса персонажа и аутентифицированные GET/POST API с проверкой монотонной последовательности; интеграционный тест API на переходы, запрет пропуска/отката и восстановление после рестарта.
- **Проверка PJ-01:** тест и сборка не запускались; Unity Editor/Player и Android не запускались. PJ-01 — CODED / VALIDATION PENDING (🟡), не принят.
- **Не выполнено:** PJ-02…PJ-08, серверный прогресс курса ВКС/сертификат, первый контракт, player-facing полный BOM «Керна», первый рейс, универсальный online surface mode и сквозной runtime acceptance.
- Код и существующие ветки `main` / `integration` не менялись. PR/merge не создавались. GitHub Actions не запускались.
- Следующий gate: в среде разработки запустить `dotnet test Server.Tests/EternalGalaxy.Server.Tests.csproj` и сборку сервера, затем открыть Unity-проект и проверить PJ-01 на чистом онлайн-персонаже: сдача образцов → навигация к Академии → разговор с Таей → перезапуск клиента → восстановление этапа. После подтверждения PJ-01 перейти к PJ-02. Повторный аудит UI Эскина не требуется.

## Объединённый Alpha RC 0.2.22 · 17 декабря 2026 года

- Сборки из исходников «7328204» доступны в [предрелизе](https://github.com/i-strannik-i/eternal-galaxy/releases/tag/v0.2.22-alpha-rc-test). Ветка сведена в [черновике №73](https://github.com/i-strannik-i/eternal-galaxy/pull/73).
- Штатный Windows Player подтвердил вход, покупку, заказ и выдачу «Керна» после восстановления активного заказа. Доставка двух PU закончилась на «Меридиане» с погрузкой и разгрузкой на том же ShipId.
- 241 серверный тест прошёл. Подпись APK проверена. Полный процесс и открытые проверки перечислены в [отчёте с фото](../reports/ALPHA_RC_INTEGRATED_2026-12-17.md).

## Ship model ↔ blueprint registration · 16 December 2026

- Working branch: `codex/ship-model-blueprint-registration-2026-12-16`; base `codex/ship-model-library` at `e1cfad30b8c933bfcee3a4a66d2a85ee3f5e58cc`.
- «Керн» is mapped to the existing `BP_INDUSTRIAL_KERN` v1 / `INDUSTRIAL`; no duplicate blueprint was created.
- «Рубеж R-07» has three visual configurations (ЛУЧ / ИМПУЛЬС / ВЕКТОР) registered in the art model manifest. It is not production-enabled because canonical class, dimensions and complete BOM are not approved/registered.
- Model/blueprint matrix: [SHIP_MODEL_BLUEPRINT_BINDINGS_0_1.md](../02_GAMEPLAY/SHIP_MODEL_BLUEPRINT_BINDINGS_0_1.md). Model library: [Art/Ships](../../Art/Ships/README.md).
- No server production code, recipes, offers, prices, save data or migrations changed. No build/tests or GitHub Actions run. No PR/merge/main/integration changes.
- Next gate: approve R-07 class/dimensions and complete BOM, then add server production definitions and tests. The universal escape capsule remains a separate gameplay asset for all pilotable ships.

# PROJECT DEVELOPMENT STATE — ETERNAL GALAXY

## Эскин и рынок · аудит 16 декабря 2026

Рабочая ветка `codex/eskin-market`. Вкладки оборудования, материалов и чертежей используют серверные каталоги. Обмен оборудования и материалов сохраняет склад и резерв партии, прежние чертежи «Транспортера» передаются как существующие экземпляры, а для нового производства действует универсальный корпус. [Аудит рынка и границы приёмки](../reports/ESKIN_MARKET_AUDIT_2026-12-16.md).

## Alpha RC · задачи №60 и №62 · 17 декабря 2026

Stage 02 по №62 — VERIFIED в Windows QA для покупки чертежа у NPC через клиент рынка Эскина и производственных API. Сервер выпустил и зарегистрировал «Керн» из подготовленных компонентов. Проверка игрокового интерфейса заказа на верфи остаётся открытой.

Stage 03 по №62 — VERIFIED в Windows QA для обоих направлений, автономной стыковки EGO, ручной отстыковки и возврата груза на том же произведённом ShipId.

Stage 06 по №62 — VERIFIED для стартового района и отдельного серверного рейса на карте Гелиоса на двух Windows-клиентах. Для рейса проверены движение модели по серверным координатам, повторное открытие карты и исчезновение контакта после прибытия. Нагрузочный и операционный gate открыты. [Квитанции и кадры кандидата](../reports/ALPHA_RC_123_2026-12-17.md).

Stage 04 — DEFERRED BY USER. Stage 05 — OWNER-CONFIRMED ACCEPTANCE (2026-12-16), без привязки к APK SHA. Ниже сохранён исторический срез задачи №60.

### Исходный срез задачи №60

Базовый аудит PASS на исходном SHA `d5d5360`. Отчёт BlueStacks уже в составе ветки, его поздние клиентские исправления находятся в Draft PR #59. Код типизированной промышленности и Ledger присутствует, эксплуатационная конфигурация месторождений и верфи остаётся открытой. [Сверка этапа 00](../reports/ALPHA_LAUNCH_READINESS_2026-12-16/STAGE_00_BASELINE_AND_RECONCILIATION.md).

Stage 02 — PARTIAL. Из 14 конечных синтетических залежей собран один «Керн». Для игрового прогона подготовлено предложение по секторам добычи, запасу и верфи. [Результаты и предложение](../reports/ALPHA_LAUNCH_READINESS_2026-12-16/STAGE_02_NEW_EDEN_INDUSTRY_AND_FIRST_KERN.md).

Stage 03 — BLOCKED для собственного корабля. Типизированная NPC-логистика прошла двусторонний прогон Ledger. Заявке игрока требуется связка с произведённым кораблём и его грузовым отсеком. [Квитанции и ограничения](../reports/ALPHA_LAUNCH_READINESS_2026-12-16/STAGE_03_FIRST_KERN_ROUTE_AND_CARGO_ACCEPTANCE.md).

Stage 01 — PARTIAL. Гелиос и виртуальные причалы прошли серверную проверку. В BlueStacks выполнен цикл стыковки и освобождения слота, найдены дефекты отображения статуса EGO. [Фото и протокол](../reports/ALPHA_LAUNCH_READINESS_2026-12-16/STAGE_01_HELIOS_MERIDIAN_ACCEPTANCE.md).

Stage 04 — PARTIAL. Изменения №58 перенесены в кандидат. Есть реальные кадры и профиль Windows; приёмка леса в движении и физический Android открыты. [Визуальная приёмка](../reports/ALPHA_LAUNCH_READINESS_2026-12-16/STAGE_04_NEW_EDEN_VISUAL_AND_MAP_ACCEPTANCE.md).

Stage 05 — PARTIAL. Пользователь 16.12.2026 подтвердил, что Android на физическом устройстве работает; прежняя блокировка отсутствием телефона снята. Точное соответствие подтверждения APK SHA/device/scenario/evidence ещё не оформлено; Release `alpha-0.2.20-30` требует отдельной проверки. [Сборка и видео](../reports/ALPHA_LAUNCH_READINESS_2026-12-16/STAGE_05_UNITY_ANDROID_RC_BUILD.md).

Stage 06 — PARTIAL. Есть два независимых HTTP-профиля, проверка владения, лимит входа и восстановление из копии. Синхронизация игровой сцены двух клиентов остаётся блокировкой запуска. [Эксплуатация и доказательства](../reports/ALPHA_LAUNCH_READINESS_2026-12-16/STAGE_06_MULTIPLAYER_SECURITY_OPERATIONS.md).

Stage 07 — NO-GO для публичной альфы. Все восемь отчётов опубликованы, локальный тестовый мир прошёл повторный прогон. Блокировки: реальные месторождения и верфь, грузовой рейс произведённого корабля, визуальная/performance-приёмка Новой Эдем, синхронизация двух игровых клиентов. Физическая работоспособность Android подтверждена пользователем; формальная привязка к текущему Release ещё требуется. [Финальная матрица](../reports/ALPHA_LAUNCH_READINESS_2026-12-16/STAGE_07_ALPHA_RC_FINAL_GO_NO_GO.md).

[Визуальное обновление 0.2.2 и фотоотчёт](../reports/HELIOS_NEW_EDEN_VISUAL_REFRESH_0_2_2.md).

## Рабочая ветка Flight Alpha 0.2.1

`codex/new-eden-visual-system-tour-0-2`. В Unity подключены орбитальный рельеф, эфемерида Гелиоса и реестр «Меридиана» в EGO. Приёмка 0.2 остаётся BLOCKED до региональных маршрутов по четырём материкам, сквозной траектории серверного «Кадета» и сделок на станции. [Текущая матрица](../reports/NEW_EDEN_HELIOS_VISUAL_ACCEPTANCE_0_2.md).

## Текущая рабочая ветка Flight Alpha 0.1

- 15 декабря 2026 года. Ветка `codex/new-eden-meridian-flight-alpha-0-1`.
- Исходный SHA `8078f9ad6a05c19e45081551052a2fb120748f38`. Integration-предок `11f31edb706f27e01f460fdd9008d75b41007b4d`.
- Проверенный SHA Release `1171bcec36ddb0851bbbaecc18d394edabc4a2ed`. .NET 10.0.404: Release build обоих проектов без ошибок и предупреждений, 222/222 тестов, 0 пропущены.
- Гелиос и причалы прошли локальный хост и перезапуски. Сквозная добыча, переработка, «Керн» и логистика в обе стороны проверены на синтетических сохранениях. Типизированный груз использует тот же маршрут и NPC LOAD/UNLOAD.
- Editor и Windows Player собраны. Play Mode подтвердил «Кадет», учебный выход на орбиту и возврат. Камера и экранный джойстик обновлены. Статус APK и эмулятора приведён в [отчёте Android](../reports/ANDROID_FLIGHT_TEST_APK_0_1_REPORT.md).
- Открыто: реальная геология 14 руд «Керна», конфигурация верфи и поимённые объёмы грузов, навигация от поверхности на орбиту и клиентское подтверждение серверной стыковки.
- Следующий этап: согласовать игровую конфигурацию и связать серверную навигацию с управлением «Кадетом» в Unity. [Матрица приёмки](../reports/PROJECT_COMPLETION_AND_NEXT_STEPS_0_1.md) · [ROADMAP](../01_PRODUCT/ROADMAP.md).

## Исторический снимок ветки Helios / Meridian

- Обновлено 14 декабря 2026 года.
- Активная ветка реализации: implementation/helios-meridian-working-system-0-1.
- База: audit/full-project-reconciliation-0-1 · 827b0163c4d359abd119c79381c03f307cba1568.
- База согласования: feature/new-eden-kern-planetary-bootstrap-0-1 · 09417c1e81e9aebdc2127c7bbbd827b2dce9a3de.
- Последняя серверная база производства: feature/ship-production-blueprint-market-0-1 · fcbbf89dd9c2ecdd1cfee0d858e66948e1c156e8.
- В этой ветке изменены серверный код/тесты Meridian, добавлена серверная эфемерида Helios и JSON v4.1. Unity-сцены не менялись.
- N-body расчёт 3 000 лет выполнен отдельно численно; .NET Release build и Server.Tests ещё не запускались. GitHub Actions не запускались.

## Активная задача и критический путь

Issue #50 — серверный lifecycle расходуемых чертежей и заказов корабельного производства — завершена и закрыта после Release-проверки. Issue #51 остаётся открытой: типизированная геология, добыча, переработка и изготовление компонентов Новой Эдем ещё не реализованы.

По EG-023–EG-027 канонические параметры Helios/Triad v4.1 и орбита Meridian уже зафиксированы; независимая N-body проверка выполнена на 3 000 лет. В текущей ветке добавлены серверная эфемерида и динамические виртуальные причалы. Активный gate теперь — Release build/Server.Tests и fresh-server acceptance Meridian/Helios через UTC ticker и авторизованный GET /system/helios; затем подключение чтения snapshot в клиентский EGO. После этого выполняется Issue #51 и производится первый «Керн» на планете. Никакие грузы не планируются к доставке с Meridian на New Eden до появления этого корабля.

[Полный аудит и согласование](../reports/FULL_PROJECT_AUDIT_AND_RECONCILIATION_2026-12-14.md) · [Issue #50 report](../reports/ISSUE_50_SHIP_PRODUCTION_AND_BLUEPRINT_MARKET_REPORT.md) · [Issue #51 audit](../reports/ISSUE_51_KERN_PLANETARY_BOOTSTRAP_AUDIT_REPORT.md).

## Состояние этапов

| Участок | Статус | Примечание |
|---|---|---|
| Quarry production → Ledger buffer | SOURCE IMPLEMENTED / NOT VERIFIED | Идемпотентный credit в NEW_EDEN_QUARRY_BUFFER; это legacy Ore, не конечные типизированные залежи. |
| New Eden legacy cargo batches / workshop receipt | SOURCE IMPLEMENTED / NOT VERIFIED | Существующие legacy-переходы не являются типизированной геологией. |
| Workshop ↔ Meridian outbound/inbound | TESTS VERIFIED LOCALLY | Текущий cargo workflow и route legs работают на тестовых данных; ресурс остаётся legacy ORE. |
| Meridian NPC LOAD / UNLOAD | TESTS VERIFIED LOCALLY | Существующие work orders и Ledger commit привязаны к завершению операции. |
| Resource Ledger / migration gate | TESTS VERIFIED LOCALLY | Backup/restore, preflight/apply и rollback проверены на синтетических копиях; production migration DISABLED. |
| Resource Ledger typed validation | GAP FOR ISSUE #51 | Quantity/Reserved хранятся как decimal; ValidateInvariants не запрещает дробные значения, а глобального ItemId → Category → Unit registry нет. Shipyard проверяет определения локально; typed mining/processing обязаны получить строгую целочисленную и каталожную валидацию. |
| Release build / Server.Tests | VERIFIED LOCALLY at fcbbf89 | 187 passed, 0 failed, 0 skipped; целевая выборка Meridian / Resource Ledger / Ship Production — 130/130. Результат из Issue #50 report, не повторялся в этом аудите. |
| Ship blueprints / ship production | SOURCE IMPLEMENTED / TESTS VERIFIED | 13 каталоговых записей: 12 Meridian-вариантов + Kern на New Eden. Верфь принимает готовые компоненты EA; добыча/переработка/компонентные мастерские не входят в Issue #50. |
| Meridian docking/NPC/EGO/navigation | BASELINE VERIFIED / CURRENT BRANCH UPDATED — TESTS NOT RUN | Четыре зоны и динамические виртуальные слоты до 1 000 добавлены; складская вместимость и route edges не заданы. Fresh-server acceptance pending. |
| Meridian visual station | BLOCKOUT ONLY / UNITY NOT VERIFIED | Отдельная ветка; законченная модель и физическое перемещение кораблей не приняты. |
| Helios/Triad orbital model | DATA FIXED / UTC TICKER + AUTHENTICATED SNAPSHOT WIRED / C# TESTS PENDING | v4.1 JSON и серверная эфемерида подключены к NewEdenWorldTicker и GET /system/helios; Selena-II и Aegis исправлены; общий barycentric relative vector для AB и AB–C. Старый Unity controller не интегрировать. |
| New Eden typed deposits | NOT IMPLEMENTED | Нет утверждённых геологических координат/запасов для 14 руд Kern. |
| Typed mining / processing / alloys / component workshops | NOT IMPLEMENTED | Следующая планетарная промышленная задача Issue #51 после системно-станционного gate. |
| New Eden shipyard live configuration | NOT CONFIGURED | Тестовые адреса не являются production-конфигурацией. |
| Typed cargo PU/GU/EA ↔ m³ | NOT SPECIFIED | Не менять существующие route legs/LOAD/UNLOAD; требуется явный контракт объёмов. |
| Unity / Android | DEFERRED | Финальная интеграция после серверной приёмки соответствующих систем. |

## Следующий шаг

1. Выполнить Release build и целевые/полные Server.Tests на текущей ветке; исправить все ошибки компиляции и тестов.
2. Провести fresh-server acceptance Meridian: все 18 классов, виртуальные слоты, отмена/отстыковка, restart/persistence и глобальный лимит 1 000.
3. Проверить подключённую `HeliosSystemEphemeris` на свежем сервере через UTC ticker и авторизованный GET /system/helios; подключить чтение snapshot в клиентский EGO; проверить позиции всех массивных тел, Selena-II и massless Meridian.
4. Утвердить typed item catalog с `volume_m3_per_unit`, настроить склад и route edges/travel durations без изменения существующих LOAD/UNLOAD semantics.
5. Выполнить Issue #51: геология → добыча → переработка → компоненты → настройка планетарной верфи → первый реальный «Керн».
6. После появления «Керна» подключить его рейс на Meridian и типизированную грузовую логистику.
7. Unity-визуализация станции, кораблей, физического движения и EGO UI — последний этап после серверной приёмки всех этих контуров.

## Ограничения

- Не менять main или integration; не создавать PR/merge без отдельного разрешения.
- Не включать migration hook и не мигрировать пользовательские сохранения.
- Не запускать GitHub Actions вручную.
- Не менять утверждённый маршрут и существующие LOAD/UNLOAD semantics.
- Не придумывать цены, запасы, координаты, вместимости, конверсии или длительности рейсов.
- Не заявлять VERIFIED без реального результата сборки/тестов.


## Состояние после реализации Helios/Meridian 0.1 — 14 декабря 2026

### Сделано в ветке implementation/helios-meridian-working-system-0-1
- Добавлен `Server/Data/helios_triad_v4_1.json`: исправленная полуось Selena-II 470 493,190 км при 34,44 суток; единая конверсия масс; пересчитанные периоды/Hill radii; орбита Meridian.
- Добавлен `Server/HeliosSystemEphemeris.cs`: data-driven barycentric ephemeris, общая относительная орбита AB и AB–C, планеты/луна, кометы и заметные объекты поясов как трассеры, Meridian как massless kinematic station.
- Добавлены `HeliosSystemEphemerisTests.cs`.
- Meridian: четыре зоны, CARGO_INDUSTRIAL для TRANSPORTER/MINER/INDUSTRIAL; виртуальные слоты создаются по запросу, без геометрии, до общего лимита 1 000; слот освобождается при отмене/отстыковке.
- Добавлены/обновлены тесты Meridian для динамических слотов и четвёртой зоны.
- Проведён независимый N-body расчёт десяти массивных тел на 3 000 лет, шаг 0,00025 года; контрольные L4/L5 и Chiron-Prime проверены отдельно.

### Не подтверждено
- .NET Release build, целевые и полные Server.Tests: NOT RUN.
- Свежий сервер, миграция/перезапуск сохранения, 1 000 одновременных стыковок: NOT RUN.
- Эфемерида подключена к UTC NewEdenWorldTicker (15-секундное обновление) и авторизованному GET /system/helios; клиентское чтение в EGO и fresh-server acceptance: NOT DONE.
- Unity runtime integration: NOT DONE, остаётся последним этапом.
- Meridian warehouse capacity, typed cargo volume metadata, route edges/travel durations: NOT CONFIGURED.
- New Eden typed deposits/mining/processing/components and first local Kern: Issue #51, NOT DONE.

### Следующий gate
1. Выполнить Release build и все Server.Tests на этой ветке.
2. Проверить свежий старт Meridian, все 18 классов, динамическое выделение/освобождение слотов, общий предел 1 000 и сохранение состояния после перезапуска.
3. Проверить серверную эфемериду через UTC ticker и авторизованный GET /system/helios на свежем сервере; подключить чтение snapshot в клиентский EGO; проверить орбитальные позиции New Eden, Selena-II и Meridian.
4. Только затем завершать typed warehouse/routes и Issue #51.

Не заявлять READY/VERIFIED до фактического Release build, тестов и fresh-server acceptance.

## Ship modules and fitting 0.1 · исходная реализация

- Исходная feature-ветка: `feature/ship-modules-fitting-production-0-1`.
- Base branch: `feature/ship-production-blueprint-market-0-1`, base SHA: `fcbbf89dd9c2ecdd1cfee0d858e66948e1c156e8`.
- Added runtime catalogs for 34 module/apparatus items, 19 component blueprints and 34 module blueprints (53 total). The 16 pre-existing component recipes are referenced from the existing ship BOM catalog; three new typed component recipes were added.
- Added component/module manufacturing orders, shared blueprint-market acceptance, Ledger reservation/consumption and output credit.
- Added fitting profiles for all 18 canonical classes, install/remove operations and hangar load/unload with HCU checks.
- Added tests in `Server.Tests/ShipModuleFittingProductionTests.cs` for catalog coverage, module production, pre-start cancellation, blueprint market transfer, fitting conservation and hangar capacity. Report: `docs/reports/SHIP_MODULES_FITTING_AND_PRODUCTION_0_1_REPORT.md`.
- Результаты серверной проверки последующей ветки приведены в разделе 0.2 ниже.
- Production migration remains DISABLED. No GitHub Actions, Unity, PR, merge, main or integration changes.

## Module production output recovery 0.1 · исходное исправление

- Исходная ветка исправления: `fix/module-production-output-recovery-0-1`.
- Base: `feature/ship-modules-fitting-production-0-1` at `322947bf040dc604a7b6ff48de3511acd2ec7ae8`.
- Финальная ошибка Ledger CREDIT больше не переводит завершённый заказ в терминальный `FAILED`: заказ сохраняется как `OUTPUT_PENDING` и повторяет только выдачу результата.
- Входные материалы и расходуемый чертёж уже потреблены один раз; retry не возвращается к старту производства. Повторный CREDIT использует тот же детерминированный RequestId.
- Добавлен регрессионный тест конфликта категории, устранения конфликта, повторной выдачи, сохранности входов и отсутствия дубликата. Всего в целевом тестовом файле теперь 10 тестов.
- Исходный отчёт 0.1 зафиксировал статическую проверку. Результаты сборки и тестов 0.2 приведены ниже.
- Production migration остаётся DISABLED. Unity, PR, merge, `main` и `integration` не затронуты.
- Отчёт: [MODULE_PRODUCTION_OUTPUT_RECOVERY_0_1_REPORT.md](../reports/MODULE_PRODUCTION_OUTPUT_RECOVERY_0_1_REPORT.md).

## Производство модулей и fitting 0.2 · VERIFIED локально

- Ветка `codex/module-production-output-recovery-validation-0-2`. Проверенный серверный SHA `dc8d7f21d176eb52b3a0dd9ff3941e9925e51c72`.
- Восстановлены сборка, выпуск после паузы и повторный CREDIT из `OUTPUT_PENDING` и прежнего `FAILED` с подтверждённой завершённой работой. Исправлены проверки площадки, допуска и соответствия чертежа заказу.
- Windows / .NET SDK 10.0.404: 38/38 целевых, 206/206 полный Debug, Release build без предупреждений и ошибок, 206/206 полный Release после сборки. Production migration выключена. Серверные тесты использовали синтетические сохранения.
- Для игрового запуска предстоит проверить согласованную конфигурацию площадки и снабжения на тестовом окружении. [Release-проверка](../reports/MODULE_PRODUCTION_RELEASE_VALIDATION_0_2_REPORT.md) · [исправления](../reports/MODULE_PRODUCTION_FIXES_0_2_REPORT.md).
