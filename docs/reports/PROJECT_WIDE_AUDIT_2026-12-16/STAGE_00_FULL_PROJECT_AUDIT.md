# Stage 00 — самостоятельный аудит доступной базы ETERNAL GALAXY

**Статус:** PARTIAL — структурный и выборочный статический аудит выполнен; полный локальный build/test/runtime аудит заблокирован отсутствием checkout и исполняемой среды в текущем сеансе.  
**Дата:** 16.12.2026  
**Рабочая ветка:** `audit/self-project-wide-review-2026-12-16`  
**Базовый SHA:** `d94ff6c1e920c374325f18ad0934cdab3e101f5e`  
**Связанная задача:** [Issue #65](https://github.com/i-strannik-i/eternal-galaxy/issues/65)

## 1. Выбор базовой линии

Для этого аудита выбрана ветка `codex/eskin-market` на SHA `d94ff6c1e920c374325f18ad0934cdab3e101f5e`.

Основания:

- В её ROADMAP уже отражены результаты Issue #62: производство «Керна», оба серверных грузовых направления, двухклиентная проверка стартового района, подтверждение Android владельцем и отложенная растительность/карта.
- Ветка содержит рабочий EGO market и соответствующий отчёт.
- Сравнение с коммитом Stage 06 Issue #62 (`f70913fcad16a657ed310ecd37ebb348038f9f75`) показывает, что Stage 06 является предком выбранной базы; выбранная база включает ещё 11 последующих коммитов.
- PR #64 использует этот SHA как base. Это дополнительное подтверждение, что линия используется для текущей документационной/дизайнерской работы.

**Не использовать автоматически `main` как базу разработки.** На момент сверки `main` = `40139fc2144462af50671a15a4e2a36e7f596aad`; сравнение с выбранной линией показывает сильно разошедшуюся историю (общий предок `c688fccb56e6476d94784d0bd896ff5b001ebf0f`, 1215 коммитов в сторону выбранной базы и 3 коммита в сторону main). Перед интеграцией необходима отдельная контролируемая reconciliation-процедура.

### Проверенные ветки и PR

| Объект | База / HEAD | Вывод |
|---|---|---|
| `codex/eskin-market` | HEAD `d94ff6c` | Выбрана как рабочая база аудита |
| Issue #62 Stage 06 | `f70913f` | Входит в ancestry выбранной базы |
| PR #55 Flight integration | HEAD `72ad7b7`, base `bf1e8c9` | Исторический интеграционный кандидат; выбранная база на 41 коммит впереди. Не использовать как актуальную основу |
| PR #56 ROADMAP/gate | HEAD `fb30333`, base `6f481e8` | Документационная ветка старого integration candidate; сверять выборочно, не считать актуальным статусом |
| PR #57 universal TRANSPORTER | HEAD `f9c21dd`, base `6f481e8` | Ветка расходится с текущей базой. Её изменение уже присутствует в выбранной базе: один `TRANSPORTER_GENERAL`, cargo specialization — модулями, legacy IDs разрешаются только для сохранённых экземпляров. PR не переносить вслепую |
| PR #59 Helios navigation / planetary visuals | HEAD `c11c60a`, base `d13ff7b` | Дивергентная ветка с 90 изменёнными файлами, включая растительность и карту. Пользователь отложил растительность/карту; не интегрировать без отдельного решения |
| PR #63 combat reference | Документация и изображения | Это референс будущей сцены, не реализация боя |
| PR #64 planetary mining UI reference | Документация и пользовательские изображения | Это UI-референс, не реализованный игровой экран добычи |
| Issue #65 | Открыта | Задача на аудит и устранение подтверждённых Alpha RC блокеров |

Полный список веток содержит многочисленные экспериментальные и исторические линии. Наличие ветки не является доказательством интеграции её содержимого. PR #55–#59 нельзя объединять одной операцией: у них разные основания, зависимости и степень актуальности.

## 2. Объём фактического просмотра

На выбранном SHA дерево GitHub содержит 958 entries (дерево не помечено truncated), включая:

- 23 файла тестов в `Server.Tests`;
- 79 C#-скриптов в `Assets/Scripts`;
- серверные проекты `Server` и `Server.Tests`;
- Unity assets/scenes, Art, Packages, ProjectSettings;
- документацию, решения, task map и отчёты Alpha RC.

Проверены обязательные правила `AGENTS.md`, `docs/INDEX.md`, `docs/STATUS.md`, `DECISIONS.md`, ROADMAP, PROJECT_DEVELOPMENT_STATE, task map, EGO hierarchy, production/BOM спецификации, отчёты Issue #62, серверные endpoint/catalog/ledger/logistics/ephemeris/replication файлы и связанные тесты.

Это выборочный статический аудит ключевых файлов и структуры репозитория, а не утверждение, что все 958 entries прочитаны построчно.

## 3. Матрица подсистем

Статусы разделены: SOURCE = наличие реализации; TESTS = наличие/результат тестов; RUNTIME = фактический запуск; OWNER = подтверждение владельца.

| Подсистема | Исходники и тесты | Проверенное состояние | Итог |
|---|---|---|---|
| Unity client / стартовая сцена | `Assets/Scripts/PlanetStart.*`, 79 C# scripts; исторические Unity/BlueStacks отчёты | Есть наземная сцена, HUD, EGO, полётные и орбитальные компоненты. В выбранной среде Unity не запускалась | SOURCE IMPLEMENTED; исторические runtime доказательства есть; текущая база UNITY NOT RE-RUN |
| EGO / market | `PlanetStart.EskinMarket.cs`, `ArrivalServer.Market.cs`, `EskinMarketEndpoints.cs`, `EskinMarketTests.cs` | Экран рынка реализует категории, покупку/продажу/ордера и сохранение pending RequestId в PlayerPrefs. Отчёт рынка указывает Windows Player acceptance; Android market acceptance осталась открытой из-за сбоя ADB/установки | IMPLEMENTED; SERVER TESTS VERIFIED по отчёту; ANDROID MARKET NOT TESTED |
| Чертежи и производство | `ShipProductionEndpoints.cs`, `ShipProductionCatalog.cs`, `AccountStore.ShipProduction.cs`, `ShipProductionTests.cs` | Серверные API каталога, offers, listings, purchase, preview, orders, cancel, module orders существуют. Тесты проходят через store/API и доверенную регистрацию. Полноценный пользовательский экран заказа/очереди верфи в EGO не подтверждён | SERVER SOURCE + TESTS; PLAYER UI PARTIAL / NOT VERIFIED |
| New Eden industry | `NewEdenIndustry.cs`, `NewEdenKernProfile.cs`, `AccountStore.NewEdenIndustry.cs`; `NewEdenIndustryTests.cs` | Issue #62 сообщает о производстве одного `INDUSTRIAL_KERN` из 14 конечных залежей на изолированном профиле; 227/227 Server.Tests | SERVER VERIFIED для указанного профиля; не доказывает UI-путь игрока |
| Resource Ledger / cargo | `ResourceLedger.cs`, `AccountStore.KernCargo.cs`, `AccountStore.MeridianTypedCargo.cs`, `NewEdenLogistics.cs`; Ledger/logistics tests | Issue #62 подтверждает batch, реальный ShipId/hold, оба направления, capacity wait, restart и idempotency; 228/228 Server.Tests | SERVER VERIFIED; UNITY CARGO ROUTE NOT TESTED |
| TRANSPORTER | `ShipProductionCatalog.cs`, `ShipModuleCatalog.cs`, `ShipProductionTests.cs` | В выбранной базе ровно один текущий корпус `TRANSPORTER_GENERAL`; товары/руда/газ — заменяемые модули. Legacy `BP_TRANSPORTER_ORE/GAS` разрешаются для ранее сохранённых экземпляров | SOURCE IMPLEMENTED; не переносить повторно устаревший PR #57 |
| Helios / Triad | `HeliosSystemEphemeris.cs`, `Server/Data/helios_triad_v4_1.json`, `HeliosSystemEphemerisTests.cs` | Иерархическая Kepler ephemeris валидирует единицы, периоды и параметры; massive bodies отделены от station tracers. Решение EG-024 сохраняет нулевую массу Meridian | SOURCE + TESTS; runtime evidence есть в прежних отчётах, текущий повтор не выполнен |
| Meridian docking / station | `MeridianDocking.cs`, `MeridianOperations.cs`, `MeridianShipRegistryTests.cs`, `MeridianDockingTests.cs` | Серверный жизненный цикл очереди/слота/стыковки/отстыковки существует. В Stage 01 ранее отмечались UI-дефекты EGO; их текущее воспроизведение на выбранном SHA не выполнено | SERVER IMPLEMENTED/TESTED; CLIENT ACCEPTANCE PARTIAL |
| Multiplayer | `Server/WorldReplication.cs`, `Assets/Scripts/PlanetStart.WorldReplication.cs`, `NewEdenApiIntegrationTests.cs` | Stage #62 подтверждает два Windows-клиента, движение аватаров, отображение дискретного статуса корабля и reconnect в стартовом районе. Код сервера хранит peers в памяти; ship snapshot берёт статус из ship registry, а X/Z задаёт координатами аватара. Unity показывает удалённый корабль как текстовую метку | AVATAR REPLICATION VERIFIED; SHIP PHYSICAL REPLICATION NOT IMPLEMENTED/NOT VERIFIED |
| Authentication / sessions | `Program.cs`, `AccountStore.cs`, `ArrivalServer.cs`, auth docs/tests | Сессии и проверка владельца персонажа используются endpoint-ами. Stage #62 проверил два независимых аккаунта и reconnect. Полный security review всех API/границ доступа не выполнен | SOURCE + SELECTED TESTS; FULL SECURITY AUDIT NOT TESTED |
| Population / cities / NPC | `PopulationAccounting.cs`, `PopulationLedger.cs`, city/settlement scripts and docs | Есть модель учёта населения и поселений. В наборе 23 серверных тестов отдельный тестовый файл Population не найден. Полный симуляционный runtime 1000 NPC не подтверждён | SOURCE PARTIAL; 1000-NPC RUNTIME NOT TESTED |
| Quests / rewards | `SettlementQuests.cs`, settlement scripts, New Eden API tests | Существуют игровые задания. На выбранной базе не установлено независимое доказательство полного серверного сохранения этапов и однократной выдачи наград после перезапуска | NOT VERIFIED; требуется отдельный persistence trace |
| Corporate / social | `CorporateSystem.cs`, `CorporateRegistryImplementation` docs | Есть серверный реестр организаций. Документация явно ограничивает текущую реализацию реестром и членством; кошелёк и корпоративное управление не входят в доказанный MVP. EG-011 остаётся PARTIAL | SOURCE PARTIAL |
| Combat / damage / wreck / insurance | В дереве выбранной базы нет выделенных путей/классов с именами combat, wreck, salvage, insurance; PR #63 — документационный референс | Нет доказательства готовой боевой сцены, модели повреждений, поля обломков, спасения или страхового цикла | NOT IMPLEMENTED / NOT VERIFIED; вне текущего минимального Alpha RC, но большой продуктовый пробел |
| Hot Update | EG-012 PARTIAL; `AndroidUpdates.cs` относится к проверке/получению версии клиента | Не найдено доказательства обновления игрового контента/кода без остановки мира и rollback работающего мира | NOT IMPLEMENTED / NOT VERIFIED |
| Persistence / backup | AccountStore JSON storage, restart tests, Stage #62 cargo receipts, operations report | Для производства/груза есть проверенные restart/idempotency сценарии. Полный аудит всех сущностей, backup/restore и аварийного восстановления не проведён | PARTIAL |
| Build / release | Server csproj, Unity project settings, release/acceptance reports | В отчётах есть локальные Release build и Unity/Windows/BlueStacks evidence. В этом сеансе нет локального checkout, .NET SDK или Unity Editor; новые команды сборки не выполнялись | HISTORICAL BUILD VERIFIED; CURRENT RE-RUN BLOCKED |

## 4. Подтверждённые технические замечания

### 4.1. Репликация кораблей пока не равна синхронизации корабельной физики

В `Server/WorldReplication.cs` сущность корабля формируется из `ListMeridianShips`: передаются ID, владелец, location/status/presence и pilot name. Координаты X/Z в этом snapshot берутся из текущего аватара пилота. В `PlanetStart.WorldReplication.cs` удалённый корабль представлен label, позиция которого также берётся из X/Z snapshot. Это подтверждает статус корабля рядом с аватаром, но не репликацию физического движения отдельной корабельной сущности.

Это согласуется с отчётом Stage #62: проверены движение аватаров и дискретный статус рейса; физические координаты кораблей, полётная репликация и нагрузка оставлены открытыми.

**Приоритет P1:** отдельная серверно-авторитетная ship entity с собственными координатами/ориентацией/скоростью и клиентским отображением, если это входит в утверждённый Alpha scope. Не подменять её данными персонажа.

### 4.2. Серверное производство есть, полноценный путь игрока не доказан

`ShipProductionEndpoints.cs` содержит API каталога, чертежей, NPC offers, player listings, preview, orders, cancel и module production. В `ShipProductionTests.cs` есть тесты покупки, резервирования, отмены, производства и регистрации через `RegisterBuildFromTrustedSystem`.

Это не доказывает, что игрок может пройти весь цикл в UI. В EGO hierarchy раздел «Имущество → Чертежи и заказы верфи» описан, но статус документа PARTIAL. Реализованный экран рынка позволяет работать с лотами чертежей, однако отдельный экран заказа/очереди производства не подтверждён просмотренным клиентским кодом/отчётами.

Дополнительная проверка клиентских файлов на выбранном SHA: `PlanetStart.EskinMarket.cs` (547 строк) содержит обращения к чертежам только в контексте рынка — вкладка, покупка NPC/лота и выставление экземпляра. В `ArrivalServer.cs` (757 строк) и `PlanetStart.cs` (735 строк) не найдено ссылок на `ship-production`, `BuildOrder` или производственную очередь. Это статический поиск по тексту файлов, не runtime-проверка; он усиливает вывод, что пользовательский production UI отсутствует в этой базе.

**Приоритет P1:** проверить и завершить UI-путь игрока: получить/купить чертёж → владеть экземпляром → выбрать верфь → увидеть BOM/shortfalls/стоимость/время → заказать → отслеживать очередь → получить зарегистрированный ShipId. Сначала Kern, без изменения BOM.

### 4.3. Собственный грузовой рейс сервером подтверждён, Unity рейс — нет

Issue #62 подтверждает два направления и сохранение batch/ShipId/hold. Отчёт Stage 03 прямо помечен SERVER VERIFIED / UNITY NOT TESTED. Это существенный прогресс, но нельзя переносить серверный PASS на Unity gameplay.

**Приоритет P1:** связать существующий серверный ShipId с отображаемым/управляемым Unity «Керном», загрузкой/трюмом, навигацией, docking и UNLOAD. Не повторять серверный Ledger тест без причины.

### 4.4. Два поколения логистики требуют явной границы

В репозитории присутствует прежняя локальная ORE-цепочка `NewEdenLogistics.cs` с собственным `EdenCargoBatch` и warehouse counters, а также новый типизированный `ResourceLedger`/Kern cargo path. Это может быть оправдано разными этапами игрового цикла, но граница владения ресурсами должна быть явно документирована и покрыта тестом: один физический ресурс не должен одновременно учитываться в двух независимых источниках истины.

**Приоритет P1/P2:** аудитировать переход quarry/workshop → typed Ledger, определить authoritative owner каждого склада/партии и проверить отсутствие двойного учёта. Не объединять системы вслепую.

### 4.5. Документация статуса не синхронизирована

В выбранной базе ROADMAP и PROJECT_DEVELOPMENT_STATE отражают Issue #62 и подтверждение Android владельцем. Однако `docs/STATUS.md` сверху содержит свежую заметку о рынке, а далее в качестве актуального статуса всё ещё описывает интеграционный кандидат 0.2.20, прежние тесты и старые блокировки. Исторические записи полезны, но текущая точка входа должна явно отделять текущий статус от истории.

**Приоритет P2:** добавлен актуальный блок статуса в `docs/STATUS.md` в этой ветке; старые записи сохранены как история.

### 4.6. Модели кораблей

«Керн» связан с `BP_INDUSTRIAL_KERN`. R-07 имеет визуальные варианты, но production class/BOM не утверждены и не зарегистрированы. Нельзя выдавать R-07 за доступный к производству. Это отдельное решение/спецификация, не блокер сквозного теста Kern.

## 5. P0 / P1 / P2

### P0 — подтверждённых аварийных дефектов в просмотренном объёме не установлено

Это не означает, что P0 отсутствуют во всём проекте: полный runtime/security audit не выполнен.

### P1 — блокируют доказанную игровую Alpha RC

1. Нет подтверждённого полного UI-пути игрока от получения чертежа до заказа и получения «Керна».
2. Нет подтверждённого Unity runtime cargo рейса произведённого «Керна» с реальным серверным трюмом и batch.
3. Нет репликации самостоятельной физической сущности корабля между клиентами; текущий snapshot передаёт статус и координаты аватара.
4. Не закрыта независимая проверка quest/reward persistence и восстановления полного профиля после перезапуска.
5. Не закрыта текущая клиентская приёмка Helios/Meridian EGO UI на выбранной базе.

### P2 — важные системные пробелы, не включать автоматически в ближайший релиз

1. Полная симуляция 1000 NPC и её нагрузочное/персистентное поведение не подтверждены.
2. Граница старой ORE-логистики и typed Resource Ledger требует документированной сверки.
3. Hot Update/rollback работающего мира не подтверждён и по решению EG-012 остаётся PARTIAL.
4. Боевая система, повреждения, обломки, salvage и страхование не подтверждены кодом выбранной базы; PR #63 только задаёт визуальный референс.
5. Корпоративное управление/кошелёк, полные контракты, межигровая переписка и прочие незавершённые функции EGO остаются за пределами доказанного MVP.
6. R-07 не разрешён к производству; требуется утверждённый class/dimensions/BOM.

## 6. Что не запускалось в этом аудите

Текущий инструментальный доступ позволяет читать GitHub и публиковать изменения в ветку, но не предоставляет checkout проекта, Unity Editor или .NET SDK. Поэтому я не запускал и не заявляю:

- `dotnet restore`, `dotnet build`, `dotnet test`;
- Unity Editor, Play Mode, Windows Player или Android build;
- fresh-server smoke или повторный API/runtime тест;
- GitHub Actions / workflows.

Исторические результаты Issue #62 и отчёта EGO market процитированы как опубликованные результаты с их точными границами, а не как мои новые прогоны.

Скриншоты runtime не приложены: в этом сеансе не запускалась игра и не создавались новые игровые кадры. Концепт-арт и документационные референсы не использованы как доказательство runtime.

## 7. Итоговый gate

**Alpha RC остаётся NO-GO для заявления о полной готовности проекта.**

Серверные основы производства, Ledger, двусторонней cargo логистики, Meridian и стартовой репликации имеют существенные проверенные результаты. Но игроку ещё не доказан единый путь от получения чертежа до самостоятельного производства и использования собственного корабля в Unity; корабельная физическая репликация также не доказана.

### Следующий порядок

1. Stage 01: закрыть/проверить EGO UI для чертежей и производства Kern. Начать с проверки текущего клиентского кода; менять только недостающие экраны/связки.
2. Stage 02: Unity runtime на уже выпущенном сервером ShipId и существующем cargo batch.
3. Stage 03: самостоятельная репликация ship entity, если она включена в Alpha acceptance.
4. Stage 04: проверить существующие дефекты EGO/Meridian UI на актуальной базе и исправлять только воспроизводимые.
5. Stage 05–06: persistence/operations и финальная GO/NO-GO матрица.

Не повторять физическую Android-приёмку, не начинать растительность/карту Новой Эдем, не включать migration, не менять main/integration и не сливать PR без отдельного разрешения.
