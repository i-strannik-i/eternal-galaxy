# ETERNAL GALAXY — reconciliation of current gates 0.2.20

**Date:** 2026-12-15  
**Base:** `integration/flight-module-candidate-2026-12-15` @ `6f481e816b7b85e06ef461e63255fcf9eda041d6`  
**Working branch:** `docs/current-gates-0-2-20-2026-12-15`  
**Scope:** reconcile the current ROADMAP and project state against the latest integrated candidate and its evidence. Documentation only; no code, runtime configuration, user saves, Actions, main, or integration branch changed.

## Executive status

The Flight Test 0.2.20 candidate combines the flight line with module-production recovery. Its report records 226/226 server tests, 24/24 topology tests, Unity Play Mode offline and local-server scenarios, and a Windows x64 build. The ARM64 APK was built and signature/manifest checked. This is a strong integration candidate, **not a release acceptance**.

The current critical path is no longer the merge conflict resolution itself. It is to prove that the integrated server starts as a working Helios/Meridian system with an explicit, validated operational configuration, then prove the first Kern is produced from actual New Eden resources, and only then validate a real cargo route. Visual acceptance of the whole planet remains a separate required gate.

## Evidence and exact boundaries

| Area | Evidence on current candidate | Status / missing proof |
|---|---|---|
| Flight + module integration | PR #55 head `6f481e816b7b85e06ef461e63255fcf9eda041d6`; integration report says eight conflicts resolved and Server/Server.Tests content matches the flight source snapshot. | **INTEGRATED CANDIDATE.** Keep PR #55 Draft until all runtime and mobile gates pass. |
| Server tests | 226 passed, 0 failed, 0 skipped in Release, reported on the integrated candidate. | **PASS REPORTED.** No new execution performed by this documentation change. |
| Topology | 24/24 tests; DEM and masks compared with control data. | **PASS REPORTED** for the data candidate only; this does not approve unapproved geography or planetary visual quality. |
| Unity | Offline and local-server Play Mode scenarios reported PASS; local server was loopback/Development. | **PASS REPORTED** for those scenarios. It is not proof of persistent remote multiplayer operation. |
| Android | ARM64 APK 0.2.20, version code 23, package `com.eternalgalaxy.neweden.flighttest`, signature v2; SHA-256 `D19E03BCF2A084167C715277D61D58D101B92CAA587365DF805CA14BC64C6B1A`. | **BUILD VERIFIED, DEVICE INSTALL NOT VERIFIED.** ADB update attempt failed with a closed connection; BlueStacks remained on 0.2.19. |
| GitHub Actions | Four candidate workflows were created, but GitHub rejected runs before jobs started due to billing/spending-limit state. | **BLOCKED BEFORE EXECUTION.** Do not describe this as code/test failure or as a green CI run. Owner must restore Actions billing/limits before CI evidence exists. |
| Helios / Meridian | Candidate includes ephemeris, UTC snapshot, class-zone catalog, dynamic virtual berths, and tests. Existing bootstrap intentionally has empty named-berth and warehouse defaults. | **SOURCE + TESTS REPORTED; FRESH-SERVER OPERATIONAL ACCEPTANCE OPEN.** Dynamic virtual berths avoid inventing a berth count. Warehouse capacity and NPC fleet provisioning still require explicit approved runtime configuration; cargo must not silently bypass capacity. See Issue #52. |
| New Eden industry / first Kern | Typed deposits, extraction, refining/alloy recipes and component production code/tests are present in the candidate. | **NOT ACCEPTED AS A REAL PRODUCTION CHAIN.** No evidence yet that the production site is configured with canonical deposits and addresses and that a Kern was actually built from resources extracted in-world. Synthetic direct credits do not satisfy this gate. See Issue #51. |
| Planet visual fidelity | 0.2.3 report confirms 13 settlement flyovers and procedural local terrain. The report itself says source DEM is 1 degree and local terrain/buildings/waterways are procedural; visual bible acceptance remains open. | **PARTIAL.** Do not mark the whole planet complete. The planet must match the approved visual bible across representative regions, not only the 13 flyover anchors. |

## Ordered work — do not skip dependencies

### Gate A — operational Helios / Meridian server (Issue #52)

1. Start a fresh isolated server from the integrated candidate with a clean test store and the canonical Helios v4.1 data.
2. Verify authoritative world clock and authenticated read-only system snapshot against the same epoch.
3. Exercise all 18 ship classes through the four functional zones. Berths remain virtual slots: no geometry, dimensions, physical entrance or mass contribution for Meridian.
4. Verify dynamic slot allocation/release, 1,000 active-ship ceiling, waiting behavior for request 1,001, cancellation, undocking, persistence and restart.
5. Apply an explicit, versioned Meridian warehouse configuration only where the project data supplies approved capacities. If no approved capacity exists, preserve safe wait-on-capacity behavior and report the exact missing decision; do not invent a number or lose cargo.
6. Verify NPC fleet provisioning only from an explicit manifest of existing NPC identities and canonical ship classes. Empty manifest must not create free ships.
7. Publish the exact configuration, startup logs, test-store snapshot checks, command transcript, commit SHA and remaining limitations in a separate branch/report. Keep production migration disabled.

**Exit condition:** fresh-server test proves a working Helios/Meridian service, with docking state and cargo preserved over restart. Issue #52 remains open until this is demonstrated.

### Gate B — first Kern produced on New Eden (Issue #51)

Only after Gate A:

1. Reconcile the minimum deposit set with the approved physical map and existing resource catalogue.
2. Configure finite deposits, extraction sites, production addresses, equipment, staffing/shifts and storage using explicit ItemIds and units.
3. Trace every BOM input from an actual deposit through extraction, refining, alloy production and component manufacture using the one Resource Ledger.
4. Buy/use the existing consumable blueprint and build order. Do not inject components directly, convert legacy ORE/ALLOY into typed materials, or create a parallel inventory.
5. Register exactly one produced `INDUSTRIAL_KERN` in the existing ship registry. Verify zero leftover reservations, idempotency, shortage/cancellation/restart and ownership.
6. Publish SHA, Release build, full tests and a ledger trace with before/after balances.

**Exit condition:** the first Kern exists because the planet produced it from mined and processed resources, not because a test helper credited components.

### Gate C — real cargo logistics

Only after a produced Kern exists:

- Use that produced ship as the carrier.
- Move one identified typed batch from the planetary source through the existing route/NPC LOAD/UNLOAD workflow to Meridian.
- Reconcile the same batch ID and quantity at source, ship, station and destination after retries, capacity waits and restart.
- Do not use a test-created ship or test-created cargo as evidence of the player production loop.

### Gate D — New Eden visual acceptance

Keep this independent from server gates, but do not claim planet completion until it passes:

- Review the full approved visual bible and physical map before changing geography.
- Perform a continuous overview flight and representative low-altitude flights across all four continents, including mountain, river/wetland, coast and dry/climate-transition regions, city and settlement approaches.
- Compare screenshots against the documented biome, terrain, water, vegetation, atmosphere, seasonal and settlement requirements.
- Replace repetitive placeholder terrain and procedural-only waterways where they conflict with the approved documents.
- Record each route, coordinates, camera altitude, device/build, frame rate and before/after images. Android performance must be measured on a physical ARM64 device.

## Release / merge policy

- PR #55 remains Draft; PR #54 remains an audit record. Neither status is a release approval.
- Do not merge to `main` or change the protected integration line without the owner's separate approval.
- Do not enable production migration or touch real user saves.
- Do not spend Actions budget while the billing gate is blocked.
- A successful local test suite is evidence for its exact SHA and environment only; it is not proof of Android device acceptance or live multi-user operation.

## Current next action

Execute Gate A on the integrated candidate. Do not return to visual polish, cargo delivery, or new ship classes ahead of the station/system acceptance and the first produced Kern.

## Documentation discrepancy found and corrected in this branch

The Meridian bootstrap implementation validates four zones, including `CARGO_INDUSTRIAL`, while the prior bootstrap configuration document listed only three. The document has been corrected to list all four. The same document now explicitly states that `Meridian:Warehouse:OreCapacity` is legacy ORE capacity only; it is not a typed PU/GU/EA warehouse-volume catalog and cannot be treated as complete station cargo capacity. This is a documentation correction, not a runtime code change.


---

## Повторный аудит и зафиксированный план исполнения · 15.12.2026

**Контрольная база аудита:** `integration/flight-module-candidate-2026-12-15` @ `6f481e816b7b85e06ef461e63255fcf9eda041d6`.  
**Документационная ветка:** `docs/current-gates-0-2-20-2026-12-15`.  
**PR документации:** #56, Draft, не слит.  
**Кандидат к интеграции:** PR #55, Draft, не слит.

### 1. Проверка реального состояния веток и задач

- PR #55 объединяет flight + module-production в кандидате 0.2.20. Он остаётся Draft. Заявленные в его отчёте 226/226 серверных тестов, 24/24 topology tests, Unity Play Mode и Windows build относятся к точному SHA кандидата; повторный запуск в рамках этого аудита не выполнялся.
- APK 0.2.20 собран и проверен по ABI/package/version/signature/SHA-256, но установка и запуск этой версии в BlueStacks не подтверждены: предыдущая ADB-попытка оборвалась, эмулятор оставался на 0.2.19.
- GitHub Actions отклонены до старта из-за billing/spending limit. Это не PASS и не FAIL тестов: jobs не выполнялись.
- Ветка `codex/helios-meridian-fresh-server-acceptance-0-2-20` существует, но compare с базой показывает **0 commits ahead / 0 behind**. Следовательно, задача Gate A в этой ветке фактически ещё не исполнена: нет нового Release build, свежего сервера, логов или отчёта. Нельзя считать её начатой только потому, что ветка и инструкция созданы.
- Issues #52 и #51 остаются открытыми. Issue #52 — единственная следующая исполняемая задача. Issue #51 не начинать до успешного Gate A.

### 2. Подтверждённое и неподтверждённое

| Подсистема | Что есть в кандидате | Фактический статус |
|---|---|---|
| Helios/Triad v4.1 | Канонический JSON, серверная эфемерида, UTC/J0.0, authenticated read-only snapshot, отдельная N-body проверка из отчёта реализации | Код включён в кандидат; отчёт интеграции заявляет тесты. Fresh-server acceptance не доказан |
| Meridian docking | 18 классов, 4 функциональные зоны, динамические виртуальные слоты, лимит 1 000, без физической геометрии | Код и тестовые сценарии включены; эксплуатационный fresh-server прогон не выполнен |
| Meridian bootstrap | Конфигурационный механизм для именованных виртуальных причалов и legacy ORE capacity | На свежем хранилище конфигурация пустая; реальные approved berth manifest/warehouse values отсутствуют |
| Typed cargo warehouse | В коде есть typed cargo/Ledger workflow | Полного ItemId → volume_m3_per_unit каталога и утверждённых вместимостей склада нет. `OreCapacity` относится только к legacy ORE |
| NPC fleet | Поддержка явной конфигурации/manifest | Утверждённого manifest нет. Пустая конфигурация не должна создавать NPC или корабли |
| New Eden industry / Kern | Кодовые механизмы typed deposits/extraction/refining/components и blueprint production присутствуют частями | Нет доказательства утверждённой геологической конфигурации и фактического выпуска первого Kern из ресурсов планеты |
| Cargo run | Существуют legacy и typed workflow/test сценарии | Нет принятого рейса на одном идентифицированном batch, перевезённом на реально произведённом Kern |
| New Eden visual | DEM, 13 settlement anchors, отдельные проработанные локальные зоны и Unity сцены | Частичная визуальная реализация. Полный облёт и соответствие всей планеты визуальной документации не приняты. Повторяющийся placeholder terrain — блокер, если расходится с утверждённой природой/биомами |
| Android | APK 0.2.20 собран | На эмуляторе подтверждена не эта версия; физическое ARM64 устройство не принято |

### 3. Найденная документационная ошибка

В integration-кандидате `MERIDIAN_SERVER_BOOTSTRAP_CONFIGURATION_0_1.md` перечислял только три зоны, хотя реализация и каталог используют четыре: `SMALL_MEDIUM`, `LARGE`, `HEAVY`, `CARGO_INDUSTRIAL`. Также описание `OreCapacity` могло ошибочно читаться как общая вместимость склада. Исправление внесено в эту документационную ветку PR #56: перечислены все четыре зоны и прямо указано, что `OreCapacity` — только legacy ORE, не typed PU/GU/EA warehouse catalog. Пока PR #56 не слит, это исправление не находится в integration-кандидате.

### 4. Канонический план исполнения

Работы идут строго по зависимостям. Никаких параллельных изменений main/integration и никаких выдуманных игровых чисел.

#### Этап A — рабочая система Helios + Meridian (сейчас, Issue #52)

1. Исполнитель берёт точную базу `6f481e816b7b85e06ef461e63255fcf9eda041d6`; проверяет чистое дерево и фиксирует SDK/OS.
2. Запускает Release build сервера и полный `Server.Tests`. Любые ошибки сначала воспроизводит и исправляет в отдельной ветке, затем повторяет полный набор.
3. Поднимает fresh isolated server с новым тестовым AccountStore и canonical `helios_triad_v4_1.json`; production saves не использовать.
4. На одном snapshot проверяет UTC world clock/J0.0, authenticated `GET /system/helios`, положение звёзд, планет, Selena-II и Meridian; Meridian mass=0.
5. Проверяет все 18 классов и назначение в четырёх зонах. Причалы остаются виртуальными слотами: не добавлять габариты, геометрию, входные коридоры, swept-volume или классовые квоты.
6. Проверяет выделение/освобождение слотов, общий предел 1 000, ожидание 1 001-го, cancel, undock, повторные запросы, persistence и restart без потери/дублирования состояния.
7. Проверяет конфигурацию станции. Не придумывать число причалов, capacity, NPC и состав флота. Пустой NPC manifest не создаёт NPC/корабли. Если typed cargo capacity не задана — cargo безопасно ожидает, batch и Ledger остаются целыми.
8. Проверяет существующий cargo/Ledger workflow на изолированных тестовых партиях: один batch ID, LOAD/UNLOAD, capacity wait, retry, restart, сверка балансов. Это тест механизма, не реальный игровой рейс.
9. Публикует в этой ветке `docs/reports/HELIOS_MERIDIAN_FRESH_SERVER_ACCEPTANCE_0_2_20.md`, точные команды, конфиги, логи, API ответы, тесты, SHA и список блокеров. Обновляет PROJECT_DEVELOPMENT_STATE/STATUS/ROADMAP. Production migration выключена.

**Gate A закрывается только при PASS на одном точном SHA:** Release build + полный Server.Tests + fresh-server runtime + persistence/restart + станционные операции. Наличие unit tests или исходников недостаточно.

#### Этап A2 — typed warehouse и системная логистика

После Gate A, до настоящего грузового рейса:
- зафиксировать ItemId catalog и явный `volume_m3_per_unit` для каждого перевозимого предмета;
- утвердить реальные вместимости складов/грузовых модулей из игровых спецификаций;
- описать route edges и длительности без изменения действующих LOAD/UNLOAD semantics;
- не вводить универсальное преобразование PU/GU/EA в м³ и не менять массу Meridian.

#### Этап B — первый реальный Kern на New Eden (Issue #51)

Только после Gate A:
- сверить BOM существующего `INDUSTRIAL_KERN` с уже утверждённой географией и ресурсным каталогом;
- задать конечные типизированные месторождения и координаты только на основе проектных данных, не изобретать запасы;
- провести добычу → переработку → сплавы → компоненты через единственный Resource Ledger;
- настроить реальную планетарную площадку, адреса, оборудование, смены, персонал и склад;
- купить/израсходовать существующий blueprint и выпустить ровно один Kern;
- доказать трассировку каждого BOM input от залежи до BuildOrderId, нулевые резервы, корректные остатки, idempotency/restart/shortage/cancel;
- не использовать прямые тестовые кредиты COMP_*, legacy ORE/ALLOY как замену typed resources и параллельные склады/реестры.

#### Этап C — настоящий грузовой рейс

Только после появления произведённого Kern и готовности A2:
- использовать именно этот экземпляр Kern;
- перевезти одну идентифицированную typed batch от планетарного источника до Meridian;
- сверить один batch ID/quantity на источнике, в трюме, на станции и у получателя;
- проверить capacity wait, retry и restart без потери/дублирования;
- не подменять рейс синтетическим кораблём или бесплатным грузом.

#### Этап D — полная Новая Эдем и Android-визуальная приёмка

После работ по системной зависимости:
- сначала сверить визуальную библию и физическую карту, затем менять terrain;
- выполнить непрерывный обзорный полёт и низкие маршруты по четырём континентам: горы, долины, реки/болота, побережья, сухие зоны и переходы климата, города и поселения;
- сравнить реальную картинку с документацией; убрать повторяющийся placeholder terrain там, где он не соответствует биомам/ландшафту;
- не принимать 13 якорей/локальные сцены как доказательство готовности всей планеты;
- фиксировать координаты, высоты, маршруты, кадры, FPS, устройство и версию сборки; отдельно проверить физическое ARM64 устройство;
- население всей планеты — утверждённые 1 000 NPC, не возвращаться к старым оценкам.

#### Этап E — Unity интеграция и общий release gate

Unity/Android полная интеграция системы, станции, планетарной логистики, EGO и визуала — после серверных gate A–C и визуальной приёмки D. PR #55 и PR #56 остаются Draft до отдельной проверки. Merge в main/integration — только по отдельному разрешению владельца.

### 5. Немедленное действие и текущая блокировка

**Единственная активная задача сейчас — исполнить Gate A по Issue #52.** Ветка `codex/helios-meridian-fresh-server-acceptance-0-2-20` уже создана от правильной базы, но сейчас идентична базе и не содержит ни одного коммита. Поэтому это не выполненная работа и не начатая реализация. Нужен исполнитель с доступом к .NET 10 SDK и локальному запуску сервера; GitHub connector может зафиксировать изменения и отчёт, но не способен сам запустить .NET процесс или подтвердить fresh-server runtime. До появления отчёта Gate A остаётся OPEN/BLOCKED; Issue #51 и cargo run не начинать.

**Ограничения сохраняются:** не менять main/integration, не запускать GitHub Actions, не трогать production saves, не включать миграцию, не добавлять физическую геометрию станции, не создавать второй Ledger/registry, не придумывать ресурсы, цены, capacity, координаты или длительности.


## Правило исполнения и фиксации работ · 15.12.2026

Постоянное правило проекта, подтверждённое владельцем:

1. **Выполнять всё, что доступно в текущей среде**, не останавливаться на составлении очередного плана. Это включает аудит репозитория и документов, сверку веток/PR/issues, статическую проверку исходников через GitHub, выявление и исправление однозначных ошибок в документации/коде, подготовку отдельных веток и отчётов, обновление ROADMAP и состояния проекта.
2. **Всё, что выполнить невозможно, фиксировать сразу и предметно**: конкретное действие, причина/отсутствующий инструмент или доступ, что именно требуется для снятия блокировки, какой результат остаётся неподтверждённым. Не писать расплывчатое «не могу».
3. **Всё выполненное тоже фиксировать**: файлы/строки, ветка, commit SHA, PR/Issue, точные команды и результаты проверок. Разделять статическую проверку, unit tests, Release build, runtime acceptance, эмулятор и физическое устройство. Не повышать статус проверки без фактического запуска.
4. После каждого этапа обновлять `PROJECT_DEVELOPMENT_STATE.md`, `STATUS.md`, соответствующий отчёт и ROADMAP, если изменились зависимости/статус. В конце ответа кратко сообщать сделанное, заблокированное и следующий конкретный шаг.
5. Не создавать повторные задачи/планы вместо выполнения уже назначенной работы. Если нужный инструмент недоступен, продолжать остальные независимые доступные действия и оставить точную запись блокировки.
6. Сохраняются ограничения владельца: отдельная ветка, без автоматического merge; не менять `main`/`integration` без отдельного разрешения; не запускать платные GitHub Actions; не трогать production saves; не придумывать игровые данные.

### Реестр доступности среды на 15.12.2026

- Доступно: чтение GitHub branches/commits/files/PR/issues; сравнение SHA; создание веток/коммитов и правки Markdown через GitHub connector; статический аудит доступных исходников и документации.
- Недоступно в текущем runtime: `.NET SDK / dotnet` (проверено `command -v dotnet`, команда не найдена); локальный checkout репозитория отсутствует; локальная сеть/запуск проекта не настроены. Следовательно, нельзя честно выполнить здесь C# Release build, Server.Tests, поднять fresh server, проверить HTTP/runtime/persistence/restart или создать APK.
- Не подтверждено этим аудитом: установка APK 0.2.20 в BlueStacks и физическая ARM64 проверка; запуск GitHub Actions (ранее отклонён до старта billing limit).
- Что требуется для снятия блокировки Gate A: исполнительная среда с checkout этой ветки, .NET SDK 10.x, доступом к запуску процесса и локальным HTTP endpoint. Исполнитель должен вернуть команды/логи и commit отчёта в отдельную ветку. После получения результатов аудит и сверку SHA можно выполнить через GitHub connector.


### 6. Доступная статическая проверка исходников и тестов · 15.12.2026

Проведено чтение исходников непосредственно из integration-кандидата (без изменения кода):

| Файл | SHA файла | Результат статического просмотра |
|---|---|---|
| `Server/Program.cs` | `9411c8259bef4e29f3efc83fd59c0216d51507cd` | Подтверждена последовательность bootstrap: Meridian → typed cargo → NPC fleet → acquisition navigation → ship production → New Eden industry → Helios ephemeris. `/system/helios` требует Bearer-аутентификацию. |
| `Server/HeliosSystemEphemeris.cs` | `3f1867c757d5267ac03e599afc5fd20db2415e02` | Подтверждена отдельная модель station snapshot; документация класса говорит, что станции не входят в массив массивных тел. Расчёт — детерминированная иерархическая Kepler ephemeris; N-body заявлен как независимая проверка устойчивости, а не runtime-интегратор. |
| `Server/AccountStore.MeridianTypedCargo.cs` | `818a6d57fb2864d3f5224adfdc3233faf40c5363` | Объём на единицу предмета и обе вместимости склада берутся из явной конфигурации. Неизвестный ItemId/unit или неположительный item volume отклоняется; если заданы items, обе вместимости должны быть положительными. Без конфигурации предмет не резервируется. |
| `Server/AccountStore.NewEdenIndustry.cs` | `c92ce48c39b84aae52e7616a8b2a87cbaba07bea` | Месторождения конечные и конфигурируемые; повторный bootstrap не пополняет исчерпанный запас. Добыча/переработка проводятся через Resource Ledger с проверкой категорий, единиц и инвариантов. |
| `Server.Tests/HeliosSystemEphemerisTests.cs` | `7392f98a090794f68bea52d6d8040f4557e1459c` | В тестах есть barycentric ratios, периоды, massless Meridian, UTC epoch, конечность координат и guides. Эти тесты не заменяют runtime fresh-server/N-body повторную проверку. |
| `Server.Tests/MeridianBootstrapTests.cs` | `d3f7cc143be3579c3e7d9cf35a0159b8e74582f4` | Есть empty-config no-op, persistence/restart/idempotency, additive manifest, защита занятого причала, CARGO_INDUSTRIAL и validation до mutation. |
| `Server.Tests/MeridianDockingTests.cs` | `bdd71c2167131c40c71b982117d82386d941fcd0` | Есть динамические виртуальные причалы, освобождение после departure, persistence/restart и потолок 1 000 с постановкой следующего запроса в очередь. |
| `Server.Tests/MeridianLedgerAccountStoreTests.cs` | `cf7d0bbd4eed07d029bb6b64d4c8917547b756b1` | Просмотренный сценарий покрывает legacy ORE workflow, restart, retry/idempotency и сверку Ledger. Он не подтверждает typed cargo warehouse. |
| `Server.Tests/NewEdenIndustryTests.cs` | `eacf5e62191c2ac33a7ebc02e1de1e9f993d7749` | Тесты используют явно синтетическую геологию для тестирования механики; это не утверждённые игровые месторождения и не доказательство готовности реальной карты ресурсов. |

**Статический результат:** в просмотренном объёме не найдено однозначной ошибки, которую безопасно исправить без изменения утверждённых игровых данных или без запуска регрессионных тестов. Поэтому код не менялся. Это ограниченный просмотр выбранных файлов, не полный code audit и не PASS Gate A.

**Оставшиеся действия, доступные через GitHub connector:** продолжать сверять остальные части docking/typed logistics и контракты API, сопоставлять их с Issue #52/#51, исправлять подтверждённые ошибки документации и готовить узкие code patches только при доказуемой причине и тестовом покрытии. Runtime-проверки остаются заблокированы отсутствием локального .NET SDK/runtime и checkout.


## 7. Дополнительный статический аудит typed cargo и транспортного BOM · 15.12.2026

Проверены фактическая точка вызова в AccountStore.AdvanceWorld, переходы MeridianLogistics.Advance, конфигурационный bootstrap и полный набор C# тестовых файлов на integration SHA 6f481e816b7b85e06ef461e63255fcf9eda041d6.

### 7.1 Подтверждённое подключение механики

- Server/Program.cs (9411c8259bef4e29f3efc83fd59c0216d51507cd): Meridian:TypedCargo загружается при старте и передаётся в InitializeMeridianTypedCargo.
- Server/AccountStore.cs: AdvanceWorld вызывает MeridianLogistics.Advance с тремя typed-cargo callbacks — проверка вместимости, перевод партии между узлами и приём в конечном узле. После изменений проверяются инварианты Resource Ledger.
- Server/AccountStore.MeridianTypedCargo.cs (818a6d57fb2864d3f5224adfdc3233faf40c5363): конфигурация ItemId/unit/volume явная; резервирование партии переносит её из CHARACTER balance в SHIPMENT balance; маршрут использует один shipment ID и Ledger transfers.
- Server/MeridianOperations.cs (0fc38473193144ff6337432ddb6164282ca2409d): typed cargo проходит те же четыре логистических перехода и ожидает конечную вместимость перед выгрузкой. Это подтверждает наличие source path, но не runtime correctness.

### 7.2 Уточнение покрытия typed cargo: интеграционный тест найден

Первоначальный вывод об отсутствии typed-cargo теста был неполным. При повторной проверке полного файла Server.Tests/NewEdenIndustryTests.cs (SHA eacf5e62191c2ac33a7ebc02e1de1e9f993d7749) обнаружен сценарий FiniteDepositsProduceOneKernThroughExistingLedgerAndShipRegistry, который действительно проходит typed cargo через AccountStore и Resource Ledger.

Сценарий подтверждает:
- outbound typed shipment с PU-предметом MAT_MINERAL_TAILINGS;
- debit CHARACTER → SHIPMENT и сохранение общего количества;
- прохождение четырёх маршрутизируемых legs;
- ожидание станции при нехватке объёмной вместимости;
- продолжение после открытия нового AccountStore на том же persistence store (restart);
- выгрузку и зачисление в CHARACTER balance на станции;
- inbound typed shipment с LOAD work order и доставкой обратно на New Eden;
- exact retry по тому же RequestId после завершения;
- нулевые остатки SHIPMENT balance и проверку Resource Ledger invariants.

Следовательно, typed cargo не является полностью непроверенным: один end-to-end сценарий уже есть. Предыдущую формулировку «отдельных typed-cargo тестов нет» считать исправленной. MeridianOperationsTests (SHA fe1131008b2f52c4132d9f64684ec27e5321a320) действительно содержит legacy ORE сценарии, но это не весь набор логистических тестов.

Оставшиеся ограничения покрытия:
- typed cargo end-to-end использует один PU предмет; отдельные GU и EA typed shipments не показаны;
- объёмы в тесте прямо объявлены синтетическими fixture values, а не утверждённым игровым volume catalog;
- не показана планетарная capacity-wait ветка (PlanetWarehouseVolumeM3 выставлен с большим запасом);
- не показана конкуренция нескольких владельцев за одну общую вместимость склада и несколько разных item types;
- нет отдельной проверки config rejection для неизвестного ItemId, неправильной Unit, повторного ItemId и неположительных/отсутствующих объёмов;
- отдельного покрытия переполнения decimal volume arithmetic и изменения/удаления item definition при незавершённой перевозке не найдено.

Это уже не блокер «нет typed cargo тестов», а конкретный остаточный тестовый/данный пробел: нужен подтверждённый игровой каталог item volumes и расширение тестов по GU/EA, планетарной вместимости, нескольким предметам/владельцам и ошибочной конфигурации. До этого A2 нельзя считать полностью принятым.

### 7.3 Обнаружено расхождение с утверждённой универсальной транспортной платформой

В Server/ShipProductionCatalog.cs (c2a3f39f142e37fc70a660805ef458260b5df2d3) каталог содержит три отдельных blueprint-варианта одного класса TRANSPORTER: TRANSPORTER_GENERAL, TRANSPORTER_ORE и TRANSPORTER_GAS. Их BOM различается грузовыми компонентами. В Server/ShipModuleCatalog.cs (fc3ba3d39fb5a6d5dff4c355517121778d854f51) уже существуют отдельные модули MODULE_CARGO_GOODS_M, MODULE_CARGO_ORE_M и MODULE_CARGO_GAS_M.

Формально это не три разных ClassId, но это три отдельные производственные спецификации/blueprint для корпуса одного класса с разными cargo BOM. Это расходится с последним утверждённым правилом владельца: один универсальный грузовой корабль, способный перевозить товары, руду и газ; специализация задаётся сменными грузовыми модулями и содержимым, а не отдельными грузовыми вариантами корпуса.

Действие: зафиксировано как требование на корректировку каталога, не изменено автоматически. Нельзя наугад объединить BOM и тем самым придумать состав базового корпуса. При исправлении нужно оставить одну утверждённую базовую спецификацию TRANSPORTER, а товарный/рудный/газовый функционал обеспечивать уже существующими модулями. Требуется сверить текущий BOM и тесты производства/чертежей; отдельных TRANSPORTER_ORE / TRANSPORTER_GAS производственных вариантов в итоговой модели быть не должно.

### 7.4 Что сделано и что остаётся

- Статически подтверждена связка bootstrap → AccountStore world tick → typed cargo route → Resource Ledger callbacks.
- Уточнено покрытие typed cargo: найден существующий end-to-end PU тест в NewEdenIndustryTests (включает обе стороны маршрута, станционную capacity wait, restart и Ledger conservation); исправлен первоначальный ошибочный вывод об отсутствии тестов. Остались пробелы по игровому volume catalog, GU/EA, planet capacity и multi-item/multi-owner.
- Код не изменён: устранение BOM-конфликта требует переноса существующих модульных функций в одну базовую спецификацию без выдумывания состава корпуса; тесты не могут быть запущены в текущем runtime.
- Gate A остаётся OPEN/BLOCKED до Release build, полного Server.Tests и fresh-server acceptance. Typed cargo имеет один подтверждённый исходниками тестовый сценарий, но A2 остаётся OPEN до игрового volume catalog и расширенного покрытия GU/EA, planet capacity, multi-item/multi-owner и config validation.
- Проверка выполнена чтением GitHub tree и файлов на точном integration SHA; C# build/tests/runtime не запускались.


### 7.5 Дополнительная проверка тестов производственных вариантов

В Server.Tests/ShipProductionTests.cs (de2382ca5033c2e08a7d17c32bc5289a0dcd7e07) текущий тестовый сценарий выбирает Freighter как BP_TRANSPORTER_GENERAL v0.2; тест MeridianBuildRequiresItsSiteAndKeepsVariantAcrossRestart проверяет сохранение этого варианта после restart. Отдельных тестовых сценариев для BP_TRANSPORTER_ORE и BP_TRANSPORTER_GAS в этом файле нет. Тест CatalogAllVariantsUseVersionedFinishedUnitsAndExpandNestedRecipes проверяет общий каталог, но не снимает концептуальное расхождение трёх транспортных BOM с универсальной платформой. После корректировки каталога необходимо обновить production tests, blueprint market/ownership и ship registration assertions, а также проверить миграционную совместимость сохранённых экземпляров blueprint/заказов. Build и тесты не запускались.


## 8. Universal transporter blueprint reconciliation · 16.12.2026

Статический аудит каталога производства подтвердил расхождение: три отдельные blueprint definitions одного класса TRANSPORTER (GENERAL/ORE/GAS), хотя отдельные cargo modules уже существуют и совместимы с TRANSPORTER. Подготовлен отдельный code candidate:

- Branch: `fix/universal-transporter-blueprint-2026-12-16`
- Draft PR: `#57` (target: `integration/flight-module-candidate-2026-12-15`)
- Base SHA: `6f481e816b7b85e06ef461e63255fcf9eda041d6`
- Last recorded head SHA at report update: `c3635ad24fb2dd464d8e08dd89cae5988f3e5fcb`

Изменения: один текущий `BP_TRANSPORTER_GENERAL`; goods/ore/gas остаются сменными cargo modules; старые persisted ORE/GAS blueprint instances разрешаются к canonical BOM без новых grant/offer; build order сохраняет legacy blueprint identity, чтобы lifecycle checks работали; добавлены тесты, которые продвигают оба legacy случая до `REGISTERED`. Четыре действующих документа транспортной линейки и BOM синхронизированы; количество текущих Meridian hull blueprint IDs скорректировано с 12 до 10.

Важно: уже существующие in-progress legacy orders не мигрируются автоматически и сохраняют записанный BOM/VariantId. Production saves не изменялись. `dotnet build/test` не запускались, PR #57 Draft, merge не выполнялся. Перед deployment нужно проверить наличие активных legacy orders и согласовать их отдельную обработку, если они существуют.
