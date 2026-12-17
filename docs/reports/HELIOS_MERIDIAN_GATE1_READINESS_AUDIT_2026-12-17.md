# Gate 1 — Helios / Meridian readiness audit (Issue #52)

**Дата аудита:** 17.12.2026  
**Репозиторий:** `i-strannik-i/eternal-galaxy`  
**Управляющая документация:** `docs/gate0-baseline-reconciliation-2026-12-17` @ `459b48a00693b91f2a4578c6812582a8ea81b55b`  
**Audit branch:** `audit/helios-meridian-gate1-readiness-2026-12-17` — создана непосредственно от указанного SHA.  
**Issue:** #52 — Helios/Triad v4.1 + Meridian.  
**Назначение:** AG-02 Helios & Space — предметная модель/орбитальная система; AG-18 Backend & Network — сервер, docking lifecycle, persistence/API. Независимая проверка выводов — AG-08; runtime execution — AG-07/AG-20 после предоставления локальной среды. Это назначение ролей, а не утверждение, что запущены отдельные автономные процессы.

## 1. Итог

**Gate 1: OPEN — NOT VERIFIED. Release/fresh-server acceptance на одном выбранном и точном кодовом SHA не доказан.**

В управляющей документации Gate 1 уже обозначен OPEN. В текущем аудите подтверждено наличие серверной реализации и unit-test сценариев для ключевой логики, но они не были исполнены здесь. Исторический Release result 228/228 и BlueStacks test относятся к другим SHA и не могут быть перенесены на текущий baseline. Новая реализация EGO autonomous docking по EG-030 уже появилась в отдельной ветке, но её Unity build, .NET regression test и Android runtime не выполнены.

**Никакой код не менялся.** Отчёт — единственное содержательное изменение этой audit branch. GitHub Actions не запускались; PR/merge не создавались; Issues не закрывались; production migration и пользовательские сохранения не затрагивались.

## 2. Baseline и происхождение доказательств

### 2.1 Точная база аудита

- Управляющая ветка: `docs/gate0-baseline-reconciliation-2026-12-17`.
- Её проверенный HEAD: `459b48a00693b91f2a4578c6812582a8ea81b55b` (получен сравнением branch с самой собой через GitHub compare).
- Audit branch создана от этого SHA, не от `main` и не от старой audit branch.
- Ранее существующая `audit/helios-meridian-gate1-acceptance-2026-12-17` имеет другой HEAD `b8f7f8a9e9cf3acd897f1c9ee69c6ff86b76aa1e` и отличается от управляющей ветки: 15 commits ahead / 69 behind, merge-base `6f481e816b7b85e06ef461e63255fcf9eda041d6`. Её отчёт не принимался как текущий baseline; он содержит более ранний EGO source finding.
- Кодовые кандидаты остаются разными линиями. Issue #62 Stage C `f70913fcad16a657ed310ecd37ebb348038f9f75` и EGO autonomy `78b40115cf81009b865bc8dab7011276927c3f9e` — divergent siblings, merge-base `72ad7b71da2bf45a42a9c1ecfc850f38ff53881d` (23 commits EGO ahead, 30 behind Stage C). Поэтому EGO feature branch нельзя объявлять частью Stage C или управляющей ветки без отдельной интеграционной сверки.
- Серверный Helios/Meridian код присутствует на управляющем SHA, но сам факт его наличия не доказывает build/runtime.

### 2.2 Точные source blobs, прочитанные на управляющей ветке

| Файл | Blob SHA | Что подтверждает статический просмотр |
|---|---|---|
| `Server/Data/helios_triad_v4_1.json` | `d344419bab3f9c002f88c87cd47e3986323cc33f` | Канонические данные Triad v4.1, массы/орбиты/станция |
| `Server/HeliosSystemEphemeris.cs` | `3f1867c757d5267ac03e599afc5fd20db2415e02` | Иерархическая Kepler ephemeris, barycentric frames, massless station snapshot |
| `Server/MeridianDocking.cs` | `f741b1af7812e5139eda4b53fdd4185fb12e65e5` | Server-authoritative logical docking, virtual slots, 1,000 cap |
| `Server/MeridianShipClassCatalog.cs` | `d1c3ce1df8902c668214f5307dc6c72231c5662f` | 18 class profiles and four zone mappings |
| `Server/MeridianBootstrap.cs` | `6101762b623b2792a84931841f3b00ca8ef38622` | Bootstrap options/validation; defaults are empty |
| `Server/MeridianNpcFleetBootstrap.cs` | `c6a43812af3eedecb51a5c5e387dd02dd18f5c9b` | Explicit NPC fleet manifest; preflight before provisioning |
| `Server/Program.cs` | `9411c8259bef4e29f3efc83fd59c0216d51507cd` | Startup initialization, ticker registration, authenticated system endpoint |
| `Server.Tests/HeliosSystemEphemerisTests.cs` | `7392f98a090794f68bea52d6d8040f4557e1459c` | Ephemeris test cases |
| `Server.Tests/MeridianDockingTests.cs` | `bdd71c2167131c40c71b982117d82386d941fcd0` | Class coverage, slot lifecycle, persistence, 1,000/1,001 test |
| `Server.Tests/EternalGalaxy.Server.Tests.csproj` | `4118b0a1f994e237fe431fb64a03a567b440f22e` | Full test project targets .NET 10 |

Эти SHA — blob SHA файлов, не commit SHA и не результаты выполнения тестов.

## 3. Проверка требований

### 3.1 18 классов / 4 функциональные зоны — SOURCE

В `MeridianShipClassCatalog` определено 18 классов. Статическое распределение:

| Зона | Классы | Количество |
|---|---|---:|
| SMALL_MEDIUM | SHUTTLE, FIGHTER, INTERCEPTOR, CORVETTE, FRIGATE, DESTROYER, EXPLORER, SCIENCE, ENGINEERING | 9 |
| LARGE | CRUISER, HEAVY_CRUISER, BATTLESHIP | 3 |
| HEAVY | KBT, CARRIER, DREADNOUGHT | 3 |
| CARGO_INDUSTRIAL | TRANSPORTER, MINER, INDUSTRIAL | 3 |
| **Итого** |  | **18** |

Единый грузовой корпус остаётся `TRANSPORTER`; рудная/газовая специализация не требует отдельных корпусов. Текущая проверка касается только docking class/zone mapping.

Тест `AllEighteenShipClassesCanUseDynamicSlotsWithoutAConfiguredManifest` перебирает все ID каталога, создаёт логический виртуальный слот и сверяет назначенную зону. Это **тестовый сценарий в исходнике**, не выполненный результат.

**Статус:** SOURCE PRESENT; TESTED NOT RUN HERE; RUNTIME NOT VERIFIED.

### 3.2 Meridian mass=0 / virtual docks — SOURCE

- В `HeliosSystemEphemeris` станция возвращается отдельным `HeliosStationSnapshot`, а не массивом массивных тел.
- Тест `MeridianIsMasslessAndGeosynchronousWithElysium` проверяет ID MERIDIAN, массу 0, `GravitationallyIntegrated=false`, радиус около 47,476 km, период около 26.6667 h и отсутствие станции в массиве массивных тел.
- `MeridianDocking` явно описывает причалы как логические reservations без физической геометрии. Динамический virtual slot создаётся при отсутствии свободного совместимого named berth.
- Отмена QUEUED/RESERVED и завершение DEPARTING освобождают dynamic berth; это предусмотрено кодом и unit tests.

Не добавлять физические размеры/коллизии/геометрию подхода, swept-volume или классовые квоты в рамках этого gate.

**Статус:** SOURCE PRESENT; TEST CASES PRESENT; CURRENT RELEASE/RUNTIME NOT VERIFIED.

### 3.3 Berth lifecycle — SOURCE + TEST CASES

В исходнике виден lifecycle:
- request → QUEUED/RESERVED;
- BeginApproach → APPROACHING;
- CompleteDocking → DOCKED;
- BeginDeparture → DEPARTING;
- CompleteDeparture → DEPARTED и освобождение слота;
- Cancel разрешён для QUEUED/RESERVED и освобождает reservation;
- повтор того же RequestId возвращает существующую заявку; конфликтующий payload отклоняется;
- второй активный order для того же ShipId отклоняется.

В тестовом файле присутствуют проверки idempotent retry, dynamic slot allocation, cancellation release, departure release, invalid transitions, duplicate active ship, AccountStore restart и сохранение RequestId/order linkage.

**Ограничение:** наличие этих тестов в source не равно успешному выполнению полного набора. Свежий API-сценарий с журналами сервера не выполнен в этом аудите.

### 3.4 Лимит 1,000 / запрос 1,001 — SOURCE + TEST CASE

`MeridianDocking.MaximumSimultaneousShips = 1000`. Тест `StationWideOneThousandShipCeilingQueuesFurtherDockingRequests` формирует 1,000 активных DOCKED orders и ожидает, что дополнительный запрос получит QUEUED, а active count останется 1,000.

**Не подтверждено:** фактическая нагрузочная/runtime проверка 1,000 одновременных кораблей на свежем сервере. Тест в исходнике не запускался в текущей среде.

### 3.5 Ephemeris / UTC / EGO system snapshot — SOURCE

- `Program.cs` загружает `HeliosSystemEphemeris`, создаёт `HeliosSystemState`, делает первичный Refresh по UTC, регистрирует существующий `NewEdenWorldTicker`.
- `GET /system/helios` требует авторизованный bearer session; endpoint отдаёт текущий system snapshot. Параметр geometry добавляет orbit guides.
- В тестах есть epoch snapshot, массивные тела/трассеры/пояса, barycentric pair consistency, общий период A/B и AB–C, Selena-II period 34.44 суток, Aegis Hill radius, конечные координаты на 3,000 лет и massless/geosynchronous Meridian.
- Реализация использует детерминированную иерархическую Kepler ephemeris. Отдельная 3,000-летняя N-body численная проверка из исторического implementation report не является per-frame runtime симуляцией и не заменяет запуск текущего сервера.

**Не подтверждено:** свежий HTTP ответ `GET /system/helios`, его согласованность с текущим world clock и фактическое обновление после старта процесса на точном проверенном Release build.

### 3.6 Fresh-server bootstrap — SOURCE / CONFIGURATION GAP

- `Program.cs` вызывает `InitializeMeridian`, `InitializeMeridianTypedCargo`, `MeridianNpcFleetBootstrap.Apply`, инициализацию acquisition navigation и ship production.
- `MeridianBootstrapOptions` по умолчанию содержит пустой список Berths; Warehouse.OreCapacity nullable.
- Комментарий в `MeridianBootstrap.cs` явно фиксирует: пустые defaults не создают named berth slots и не назначают складскую capacity до передачи утверждённых значений.
- `MeridianNpcFleetBootstrapOptions.Vessels` по умолчанию пуст. Код валидирует весь manifest до первой записи; пустой manifest не должен создавать NPC/корабли из воздуха.
- Динамические виртуальные слоты не зависят от наличия named berth manifest, поэтому отсутствие manifest само по себе не блокирует логическую docking request.
- На проверенной управляющей ветке не обнаружен подтверждённый deployment config с утверждёнными именованными причалами, OreCapacity или NPC vessel manifest. Эти значения нельзя выдумывать.

**Блокер acceptance:** нужен согласованный fresh-server profile и его точная фиксация. Если OreCapacity не утверждена — проверить безопасное ожидание/отказ без потери или двойного зачисления груза, но не назначать произвольное число. Не создавать второй склад, Ledger, реестр кораблей или маршрутную систему.

### 3.7 EGO autonomous docking EG-030 — SOURCE IMPLEMENTED IN SEPARATE BRANCH / NOT IN BASELINE

Найдено новое исполнение в `feature/ego-meridian-autonomous-docking-0-1` @ `78b40115cf81009b865bc8dab7011276927c3f9e`:
- `Assets/Scripts/PlanetStart.MeridianAutonomy.cs` добавляет observer, запускаемый из `PlanetStart.Update()` независимо от открытого окна EGO;
- poll server overview каждые 8 секунд;
- обнаружение принадлежащих персонажу operational ships в точном `MERIDIAN_APPROACH`;
- создание docking request без действия игрока;
- per-character/per-ship RequestId сохраняется в PlayerPrefs до API call и повторно используется после timeout/connection loss/restart;
- клиент сопровождает серверные состояния, ручная кнопка «Запросить слот» удалена;
- ручная отстыковка игроком остаётся; suppression предотвращает немедленную повторную стыковку до выхода из approach zone;
- response parsing hardened для ambiguous/malformed success.

Ветка содержит regression test `EgoOverviewReturnsAllOwnedShipsAndOnlyTheirActiveDockingOrders`, но отчёт явно говорит: **новый .NET test NOT RUN; Unity compilation NOT RUN; APK/BlueStacks NOT RUN**.

Ветка EGO не является частью управляющего baseline 459b и расходится с Stage C. Это candidate overlay, а не принятый интегрированный результат. Предыдущий BlueStacks report 16.12 зафиксировал отсутствие кнопки ручного запроса в старом клиенте; этот старый runtime defect не опровергает новый source update, но и не подтверждает его работоспособность.

**Статус EG-030:** SOURCE IMPLEMENTED on separate candidate; TESTED NOT RUN; RUNTIME NOT VERIFIED; integration into selected baseline pending.

### 3.8 Restart / persistence — TEST CASES, NOT FRESH-SERVER PROOF

Unit tests создают временный AccountStore, резервируют slot, создают новый AccountStore на том же файле и сверяют active count, berth/order linkage, ShipId state и idempotent retry. Есть отдельный тест dynamic virtual berth persistence across restart.

Это покрывает намерение и тестовый код. Не найден свежий протокол, где текущий Release server остановлен и снова запущен с тем же изолированным storage, после чего через HTTP проверено отсутствие потери/дублирования состояния. Такой runtime restart acceptance остаётся открытым.

## 4. Разделение доказательств: SOURCE / TESTED / RUNTIME / NOT VERIFIED

| Область | SOURCE | TESTED evidence | RUNTIME evidence | Итог сейчас |
|---|---|---|---|---|
| 18 classes / 4 zones | Да, 18 профилей и 4 зоны | Unit test написан, не запущен здесь | Нет свежей 18-class matrix | NOT VERIFIED |
| Meridian mass=0 / ephemeris | Да | Ephemeris tests написаны, не запущены здесь | Нет свежего endpoint snapshot на текущем Release | NOT VERIFIED |
| Virtual berth allocate/release | Да | Unit tests написаны, не запущены здесь | Есть исторический docking API smoke, но не полный lifecycle на текущем SHA | PARTIAL / NOT VERIFIED |
| 1,000 / 1,001 | Да, cap=1000 | Unit test написан, не запущен здесь | Нет нагрузочного runtime run | NOT VERIFIED |
| AccountStore restart | Да | Restart tests написаны, не запущены здесь | Нет fresh-server restart receipt на текущем SHA | NOT VERIFIED |
| Fresh-server bootstrap | Да, startup hooks/options | Нет полного executed bootstrap report на текущем SHA | Нет | NOT VERIFIED |
| EG-030 EGO autonomous request | Да, отдельная feature branch | 9 static source checks reported; new .NET regression test NOT RUN | Нет Unity/Android E2E | NOT VERIFIED |
| Release build / full Server.Tests | Проект и test csproj присутствуют | Исторические 228/228 относятся к другому SHA | Нет результата для baseline 459b | NOT VERIFIED |

### Исторические runtime/test evidence — не переносить на текущий SHA

1. Отчёт BlueStacks 16.12 указывает серверный Release 228/228 на SDK 10.0.405 и серверный код SHA `c3cd8576675dba553135745b9ccbc84c067e812a`; Unity client SHA `e26baeaddaad402088b37c0c2ac1476cb5f3356d`; APK 0.2.20, versionCode 23. Это конкретный исторический результат, не текущий baseline.
2. В том же отчёте BlueStacks подтвердил login, landing, orbital view, cargo delivery и client restart persistence. EGO docking action не прошёл: в `MERIDIAN_APPROACH` активной заявки нет, кнопки запроса нет.
3. На отдельном контрольном Kern в том прогоне серверный HTTPS API прошёл docking request → DOCKED → undocking → MERIDIAN_APPROACH. Это подтверждает тот API сценарий на том тестовом сервере, но не EGO autonomous workflow.
4. Новый EGO branch report dated 17.12 сообщает 9/9 static source checks, но новый regression test не запускался и runtime acceptance не проводился.

## 5. Среда аудита и ограничения

В контейнере аудита проверено:
- `command -v dotnet` — SDK/runtime не найден;
- `dotnet --info` — `dotnet: command not found`;
- локального checkout проекта нет;
- GitHub Actions не запускались по прямому запрету.

Следовательно, в этом запуске не выполнялись:
- `dotnet restore`, Release build;
- полный `Server.Tests`;
- запуск свежего сервера и HTTP smoke;
- restart/persistence через живой процесс;
- Unity compile, APK build, BlueStacks/Android E2E.

Статическое чтение исходников и наличие тестов не обозначались как PASS. Никаких code edits не делалось, поскольку единый baseline ещё не выбран.

## 6. Блокеры и условия разблокировки

1. **Единый кодовый baseline не выбран.** Документальная управляющая ветка — 459b...; Stage C — f709...; EGO autonomy — 78b... divergent. До выбора нельзя переносить файлы или исправлять код.
2. **Release/full Server.Tests для текущего единого SHA отсутствуют.** Нужна локальная среда с .NET 10 SDK и точный checkout.
3. **EG-030 не runtime-verified.** Требуются Unity compile и no-input EGO E2E после включения autonomy overlay в выбранный baseline.
4. **Fresh-server configuration evidence отсутствует.** Нужен изолированный профиль, фиксирующий effective bootstrap values. Не изобретать OreCapacity, named berth manifest или NPC fleet.
5. **Restart receipt отсутствует.** Нужен stop/start процесса на одном тестовом storage и повторный HTTP readback.
6. **1,000/1,001 доказан только тестовым кодом.** После запуска unit suite отдельно зафиксировать тестовый результат; если требуется реальный load acceptance, провести его изолированно и записать ресурсы/время/очередь.

## 7. Локальный acceptance runbook — следующий исполнительный этап

Выполнять только после выбора одного кода SHA и отдельной фиксации этого SHA в протоколе. Не включать production saves и не использовать production migration.

### A. Подготовка и build

Из корня точного checkout:

```bash
git rev-parse HEAD
dotnet --info
dotnet restore Server.Tests/EternalGalaxy.Server.Tests.csproj
dotnet build Server/EternalGalaxy.Server.csproj -c Release --no-restore
dotnet build Server.Tests/EternalGalaxy.Server.Tests.csproj -c Release --no-restore
dotnet test Server.Tests/EternalGalaxy.Server.Tests.csproj -c Release --no-build --logger "trx;LogFileName=gate1-server-tests.trx"
```

Сохранить stdout/stderr, exit code, SDK/runtime, OS/architecture, SHA и TRX. Не запускать Actions.

### B. Точечные тестовые доказательства

В TRX проверить отдельные cases:
- `AllEighteenShipClassesCanUseDynamicSlotsWithoutAConfiguredManifest`;
- `StationWideOneThousandShipCeilingQueuesFurtherDockingRequests`;
- `DynamicVirtualBerthIsReleasedAfterDeparture`;
- `CancelledDynamicReservationReleasesItsVirtualSlot`;
- `DynamicVirtualBerthPersistsAcrossAccountStoreRestart`;
- `DockingStateAndReservationSurviveAccountStoreRestart`;
- ephemeris tests for canonical epoch, Selena-II, Aegis Hill radius, barycentric periods, Meridian zero mass/geosynchronous orbit and finite coordinates.

Если тест отсутствует в выбранном baseline, записать как отсутствующее покрытие; не копировать код из divergent branch до решения о baseline.

### C. Fresh-server, только отдельный временный storage

Использовать отдельную временную папку/файл AccountStore. На локальном loopback Development host допустим HTTP, если middleware разрешает loopback Development; никакой внешний интерфейс не публиковать. Пример оболочки:

```bash
tmpdir="$(mktemp -d)"
ASPNETCORE_ENVIRONMENT=Development \
Storage__Path="$tmpdir/players.json" \
Auth__Stage=alpha Auth__Mode=nickname \
dotnet run --project Server/EternalGalaxy.Server.csproj -c Release --no-build --urls http://127.0.0.1:5080
```

Ожидаемое: процесс стартует, `/health` отвечает, Helios state и существующий ticker подняты. Получить тестовую alpha session штатным API и запросить authenticated `GET /system/helios`. Зафиксировать epoch/time, body/station IDs, Meridian mass=0 и то, что station не входит в massive bodies. Проверить, что запрос без bearer token отклонён.

### D. Meridian lifecycle на этом сервере

На тестовом аккаунте/персонаже и принадлежащем ему тестовом ShipId:
1. запросить docking с новым стабильным RequestId;
2. повторить тот же запрос и убедиться, что возвращён тот же OrderId;
3. получить RESERVED/QUEUED, затем APPROACHING и DOCKED через существующий authoritative flow;
4. запросить undock, пройти DEPARTING → DEPARTED;
5. убедиться, что динамический berth освобождён;
6. повторить запрос с прежним RequestId и проверить отсутствие новой заявки/дубликата;
7. попытаться создать второй активный order для того же ShipId с иным RequestId — он должен быть отклонён.

Не моделировать геометрию причалов и не создавать альтернативный docking service.

### E. Restart/persistence

1. Оставить один order в RESERVED или DOCKED состоянии.
2. Зафиксировать API snapshot, RequestId, OrderId, ShipId, berthId, active count.
3. Остановить процесс штатно.
4. Запустить тот же Release build с тем же временным `Storage__Path`.
5. Получить overview/docking state и сверить те же IDs/status.
6. Повторить исходный RequestId: не должно возникнуть второй заявки.
7. Завершить undock и проверить освобождение virtual slot.

### F. 1,000 / 1,001 и 18 классов

- Выполнить unit tests в полном TRX.
- Если нужен runtime load test, использовать только изолированный harness и тестовые IDs, заранее задать контролируемые ограничения ресурсов. 1,000 активных кораблей должны быть accepted, следующий запрос — QUEUED, active count не выше 1,000. Не использовать реальные player saves.
- Для всех 18 class IDs зафиксировать ответ сервера и зону; проверить все четыре зоны, особенно TRANSPORTER → CARGO_INDUSTRIAL.

### G. EGO EG-030 runtime — после baseline integration

Только после выбора baseline и безопасной интеграции overlay:
1. Unity compile; build отдельного test APK;
2. войти тестовым персонажем и привести принадлежащий ему operational Kern в `MERIDIAN_APPROACH`;
3. не нажимать docking action и не открывать UI реестра как триггер;
4. подтвердить по server logs, что EGO создал ровно одну заявку;
5. проверить QUEUED/RESERVED/APPROACHING/DOCKED;
6. оборвать сеть/перезапустить клиент во время операции и убедиться, что прежний RequestId используется повторно, дубликат не создаётся;
7. вручную инициировать undock; подтвердить suppression до выхода из approach zone и отсутствие немедленного повторного docking;
8. сохранить APK SHA, Unity version, device/emulator, server SHA, server logs, request/order IDs, видео/скриншоты.

## 8. Решение и следующий шаг

- **Gate 1: OPEN / NOT VERIFIED.**
- **Source implementation:** значительная часть серверной логики есть; тестовые сценарии присутствуют.
- **Historical tested/runtime:** 228/228 и BlueStacks report действительны только для опубликованных исторических SHA и ограниченного сценария.
- **EG-030:** новая клиентская реализация находится в отдельной ветке; не считать интегрированной или проверенной runtime.
- **No code changes** до выбора единого baseline.
- Следующий ответственный шаг: AG-00 координирует выбор единого совместимого code baseline; AG-02 подтверждает модель Helios/классы/зоны/станцию; AG-18 проводит Release/full Server.Tests и fresh-server/restart; AG-08 независимо сверяет receipts; AG-07 проводит Unity/Android EG-030 E2E после интеграции.
- Issue #52 оставить OPEN. Не переходить к следующему gate как к завершённому, пока нет PASS на одном exact SHA.

**Owner constraints retained:** New Eden population = 1,000 NPC across the whole planet; Meridian mass=0 and virtual docks; TRANSPORTER is the universal hull. Eschin UI/UX 1.0, Android Stage 05, and Stage 04 vegetation/map DEFERRED BY USER are outside this task and must not be repeated or reopened.
