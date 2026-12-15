# Resource Ledger — завершение write-path логистики Новой Эдем 0.1

**Дата:** 14 декабря 2026  
**Ветка:** `feature/resource-ledger-logistics-write-path-0-1`  
**База:** `feature/resource-ledger-compat-adapter-0-1`  
**Base SHA:** `80a93c61a8ee22e4da62ab575b1a8e3b02e678a3`  
**Статус:** PARTIAL / SOURCE IMPLEMENTED — сквозной ledger write-path от добычи до входа мастерской внесён; сборка и тесты не запускались. Этот документ фиксирует следующий узкий вертикальный срез. Он не включает включение миграции и не объявляет логистику переведённой на Ledger.

## 1. Цель этапа

Завершить единый ledger-backed жизненный цикл уже существующих партий руды Новой Эдем: добыча в карьерный буфер, резервирование партии, назначение перевозчика, загрузка, транзит, приёмка на склад и перевод на вход мастерской.

Не переписывать New Eden economy, не менять игровые объёмы/скорости/расписание NPC, не добавлять новые виды грузов и не включать миграцию сохранений. Использовать текущие `ResourceLedger`, `ResourceLedgerMigration`, `ResourceLedgerLegacyAdapter`, `NewEdenLogistics` и существующий AccountStore lock.

## 2. Существующая модель и подтверждённые границы

- Ledger хранит баланс по ItemId + OwnerType + OwnerId + LocationId, с Quantity/Reserved/Unit.
- Миграция переносит legacy cargo batches в `LEGACY_ORE_MIX` с сохранением владельца и локации:
  - READY_FOR_PICKUP → `NEW_EDEN_CARGO_READY`
  - ASSIGNED_TO_CARRIER → `NEW_EDEN_CARGO_ASSIGNED`
  - LOADED → `NEW_EDEN_CARGO_CARRIER`
  - IN_TRANSIT → `NEW_EDEN_CARGO_TRANSIT`
  - DELIVERED → `NEW_EDEN_CARGO_DELIVERY`
  - ACCEPTED не начисляется повторно: он уже представлен в warehouse/workshop balances.
- Для партии, созданной персонажем, миграция использует OwnerType `CHARACTER` и OwnerId CharacterId; для системной партии — OwnerType `SYSTEM`, OwnerId `NEW_EDEN_LOGISTICS`.
- Quarry buffer и workshop warehouse принадлежат OwnerType `LOGISTICS`, OwnerId `NEW_EDEN_LOGISTICS`.
- Текущий adapter умеет только читать ledger-проекции QuarryBuffer/Warehouse и коммитить их числовые дельты. Он не перемещает баланс партии вместе с её статусом.
- `NewEdenLogistics.AdvanceTransport` сейчас меняет legacy-поля и статусы; `ReserveCargo` уменьшает legacy QuarryBuffer и создаёт batch. Поэтому нельзя считать write path завершённым.
- Миграция остаётся выключенной; никакой startup hook в рамках этого этапа не добавлять.

## 3. Требуемая реализация

### 3.1 Транзакционная граница

Все изменения выполняются под существующим AccountStore lock на detached copy `ResourceLedgerState`. Если любая операция не проходит, исходный Ledger, cargo batch, QuarryBuffer, Warehouse и WorkshopInput остаются неизменными. Только после проверки инвариантов candidate заменяет основной Ledger и соответствующий игровой snapshot сохраняется одной записью AccountStore.

Не использовать случайные RequestId при повторяемых внутренних переходах. Для внутренних операций партии применять стабильный детерминированный RequestId, зависящий от BatchId + конкретного transition/revision, чтобы повтор одного и того же перехода был идемпотентен, а конфликтующий payload отклонялся.

### 3.2 Добыча

При активной миграции:
- добытая единица уменьшается из `EdenDistrict.Quarry`;
- одновременно кредитуется `LEGACY_ORE_MIX` в `LOGISTICS / NEW_EDEN_LOGISTICS / NEW_EDEN_QUARRY_BUFFER`;
- ограничение QuarryBufferCapacity остаётся действующим;
- старое поле `QuarryBufferOre` — только временная проекция для текущего игрового кода, не второй источник истины.

До миграции сохраняется существующее legacy-поведение без изменения.

### 3.3 Создание партии / резервирование

- Проверить RequestId, Character ownership, количество и доступный баланс QuarryBuffer.
- Атомарно списать количество из QuarryBuffer и зачислить то же количество в ledger-локацию `NEW_EDEN_CARGO_READY` под владельцем партии, соответствующим миграционной схеме.
- Создать batch с `LedgerManaged=true`.
- Повтор запроса возвращает ту же партию без повторного списания/зачисления.
- При конфликтующем payload вернуть idempotency-conflict.
- При ошибке Ledger партия не создаётся.

### 3.4 Диспетчеризация и перевозка

Статусы и локации должны переходить согласованно:
- READY_FOR_PICKUP → ASSIGNED_TO_CARRIER: READY → ASSIGNED
- ASSIGNED_TO_CARRIER → LOADED: ASSIGNED → CARRIER
- LOADED → IN_TRANSIT: CARRIER → TRANSIT
- IN_TRANSIT → DELIVERED: TRANSIT → DELIVERY

Для каждого перехода количество в партии сохраняется; никаких CREDIT без соответствующего списания/TRANSFER. Carrier busy, FIFO, время маршрута, NPC и статусы не меняются.

### 3.5 Приёмка и мастерская

- DELIVERED → ACCEPTED выполняется только при доступной вместимости склада.
- Приёмка атомарно перемещает груз из партии в `LOGISTICS / NEW_EDEN_LOGISTICS / NEW_EDEN_WORKSHOP_WAREHOUSE`.
- При переводе из Warehouse в `WORKSHOP / NEW_EDEN_DISTRICT_01 / NEW_EDEN_WORKSHOP_INPUT` количество одновременно списывается со склада и зачисляется во вход мастерской.
- `TransferredToWorkshop` обновляется в той же транзакции.
- Ограничения WarehouseCapacity и WorkshopInputCapacity остаются действующими.
- Уже принятые legacy batches не начислять повторно.

### 3.6 Обратная совместимость

- До migration version 1 оставить текущую legacy реализацию без изменения результата.
- После migration version 1 все перечисленные записи должны идти через Ledger.
- Legacy integer поля используются только как временные проекции/сериализационный мост и обнуляются до сохранения, как в существующем adapter.
- Не включать migration hook и не объявлять migration safe в этом PR.

## 4. Обязательные тесты

Добавить тесты на:
1. Quarry tick кредитует ledger buffer ровно один раз; повтор world tick не дублирует ресурс.
2. Резервирование партии перемещает точное количество из buffer в batch; повтор RequestId не дублирует.
3. Недостаточный buffer и конфликт RequestId не меняют ни Ledger, ни batch.
4. Все 4 статуса перевозки синхронно меняют location; общее количество ресурса сохраняется.
5. Нехватка вместимости склада оставляет партию в DELIVERED и ledger-локацию неизменной.
6. Приёмка перемещает ресурс в warehouse ровно один раз.
7. Перевод в WorkshopInput атомарен и не превышает лимит.
8. Ошибка на любом шаге не оставляет частичного изменения detached copy.
9. Перезапуск AccountStore сохраняет статусы и ledger balances без повторной выдачи.
10. Legacy-mode до миграции сохраняет прежнее поведение.
11. Migration preflight/apply regression: ACCEPTED партии не начисляются повторно, незавершённые партии продолжают с правильной ledger location.
12. Инварианты Ledger проходят после каждого успешного сценария.

## 5. Не делать в этом этапе

- Не включать ResourceLedgerMigration автоматически при старте.
- Не мигрировать существующие пользовательские сохранения без отдельного проверенного backup/restore процесса.
- Не превращать LEGACY_ORE_MIX в новые ORE_*/METAL_*/ALLOY_* материалы.
- Не добавлять производственные рецепты/верфь/производство «Керна» до готовности этой цепочки.
- Не менять цены, запасы, скорость добычи, расписание NPC или логистические времена.
- Не менять Meridian и Unity.
- Не создавать PR и не выполнять merge без отдельного разрешения.
- Не запускать GitHub Actions вручную.

## 6. Критерии приёмки

- Серверный Release build проходит.
- Все Server.Tests проходят, включая существующие economy/logistics/ledger/migration tests.
- Тесты доказывают сохранение общего количества ресурса и отсутствие повторного начисления.
- Сохранения до migration version 1 продолжают работать по прежнему пути.
- Миграция всё ещё выключена; отдельный отчёт перечисляет оставшиеся write paths и backup/restore requirements.
- Отчёт в ветке содержит commit SHA, команды, реальные результаты тестов и чёткое разделение implemented / compiled / tested.

**Текущий результат:** создана изолированная ветка для следующего этапа. Исходный код пока не изменён; реализация, сборка и тесты не заявляются.


## 7. Фактический прогресс реализации · 14 декабря 2026

### Реализовано в исходниках

- При фоновом тике добытая Романом руда зачисляется в Ledger в буфер карьера; используется стабильный RequestId, основанный на mining tick и объёме добычи.
- Резервирование партии в migrated mode атомарно списывает руду из `LOGISTICS / NEW_EDEN_LOGISTICS / NEW_EDEN_QUARRY_BUFFER` и зачисляет её владельцу партии в `NEW_EDEN_CARGO_READY`.
- Назначение диспетчером, загрузка, транзит и доставка перемещают тот же баланс партии по адресам `ASSIGNED → CARRIER → TRANSIT → DELIVERY`; поддержаны и системные партии, и партии персонажей.
- Приёмка `DELIVERED → ACCEPTED` атомарно списывает груз с владельца партии и зачисляет равное количество в `LOGISTICS / NEW_EDEN_WORKSHOP_WAREHOUSE`.
- Передача в мастерскую списывает складской остаток и зачисляет то же количество в `WORKSHOP / NEW_EDEN_DISTRICT_01 / NEW_EDEN_WORKSHOP_INPUT`. Частичные передачи учитываются по накопительному счётчику партии.
- Все операции применяются к detached-копии Ledger, проверяют инварианты и используют детерминированные RequestId. После успешного commit legacy-поля буфера/склада проецируются из Ledger.
- Legacy-mode до migration version 1 оставлен без изменений; миграция не включалась.
- Добавлены тесты на резервирование/повтор, переходы перевозчика, приёмку/передачу в мастерскую, сохранение общего количества и зачисление добычи без повторного начисления.

### Оставшиеся границы

- Ledger write-path не интегрирован с outbound/inbound логистикой «Меридиана» и последующим маршрутом от мастерской через региональный авиацентр, космопорт, орбитальный терминал к грузовому терминалу станции.
- Нужна проверка полного сценария на работающем сервере после доступности .NET SDK.
- Миграция остаётся выключенной до подтверждения всех связанных write-path и тестов.

### Проверка

- Изменения внесены в `Server/ResourceLedgerLegacyAdapter.cs`, `Server/AccountStore.cs` и `Server.Tests/ResourceLedgerLegacyAdapterTests.cs`.
- `dotnet --info` завершилась сообщением `dotnet: command not found` в доступной среде. Поэтому Release build и Server.Tests **не запускались**.
- GitHub Actions не запускались.
- Миграция не включалась и не запускалась автоматически.
- PR и merge не создавались.

**Статус этапа:** PARTIAL. Этот коммит закрывает только транзакцию резервирования партии после миграции; весь write-path ещё не готов, производство «Керна» по-прежнему заблокировано.


## 8. Следующий участок: outbound-маршрут до «Меридиана» · аудит 14 декабря 2026

### Подтверждено по текущей ветке

- Каноническая дорожная карта находится в `docs/01_PRODUCT/ROADMAP.md`; переходный `docs/ROADMAP.md` прямо запрещает использовать себя как источник требований.
- В `AccountStore.AdvanceWorld` после New Eden transport уже вызывается `MeridianLogistics.Advance(data.MeridianCargo, data.EdenLogistics, now)`.
- `AccountStore.ReserveMeridianCargo` вызывает `MeridianLogistics.ReserveOutbound` или `ReserveInbound` под тем же AccountStore lock и сохраняет shipment в snapshot.
- В проектном обзоре уже описан логический маршрут ORE: `NEW_EDEN_WORKSHOP_WAREHOUSE → NEW_EDEN_REGIONAL_AIR_LOGISTICS_CENTER → NEW_EDEN_MAIN_SPACEPORT → NEW_EDEN_ORBITAL_CARGO_TERMINAL → MERIDIAN_CARGO_TERMINAL`, с обратным маршрутом. Узлы логические; физические координаты, перевозчики, вместимости и времена рейсов не утверждены.
- Текущий Ledger adapter интегрирует только добычу, карьерный буфер, New Eden cargo batch, склад мастерской и workshop input. Вызовы Meridian logistics пока не обёрнуты ledger-транзакциями.
- Миграция по-прежнему выключена. Производство «Керна» не разблокировано.

### Что не сделано в этом аудиторском проходе

Исходники Meridian cargo workflow и его DTO/state не были изменены. В текущем API просмотра файлов не удалось надёжно разрешить путь файла, содержащего реализацию `MeridianLogistics`; найденные вызовы из `AccountStore.cs` недостаточны, чтобы безопасно изменить семантику outbound/inbound shipment без полного чтения этой реализации. Поэтому не добавлялись предположительные статусы, адреса, поля или вместимости и не выполнялись частичные ledger-записи.

### Следующее действие

Перед реализацией получить полный список исходников каталога `Server/` либо открыть файл, в котором объявлен `MeridianLogistics`, и проверить:
1. модель shipment, owner, quantity, source/destination и все статусы;
2. фактический момент списания из New Eden warehouse и зачисления на Meridian warehouse;
3. LOAD/UNLOAD work orders, NPC executor и capacity wait state;
4. reverse/inbound flow и идемпотентность повторных world ticks;
5. сохранение snapshot под AccountStore lock.

После этого одним вертикальным срезом подключить ledger transfer к существующим переходам, не меняя маршрут и не придумывая физические параметры. Добавить тесты полного outbound/inbound маршрута, повторов, частичных партий, недостаточной вместимости, rollback и сохранения общего количества ресурса.

**Статус этого следующего участка:** AUDIT PARTIAL / CODE NOT CHANGED. Это не означает, что Meridian logistics отсутствует: её вызовы и проектный маршрут существуют; не завершена именно Ledger-интеграция.


## 9. Meridian cargo Resource Ledger write-path · SOURCE IMPLEMENTED / NOT VERIFIED

На отдельной ветке `feature/resource-ledger-meridian-logistics-write-path-0-1` подключён существующий server-side Meridian cargo workflow к общему Resource Ledger. Маршрут не менялся.

### Реализация

- Перед outbound/inbound резервированием AccountStore формирует legacy-проекции складов из Ledger.
- Outbound reservation атомарно списывает `LOGISTICS / NEW_EDEN_LOGISTICS / NEW_EDEN_WORKSHOP_WAREHOUSE` и создаёт баланс партии владельца-персонажа на `NEW_EDEN_WORKSHOP_WAREHOUSE`.
- Inbound reservation атомарно списывает `STATION / MERIDIAN / MERIDIAN_STATION_ORE_WAREHOUSE` и создаёт баланс партии персонажа на `MERIDIAN_CARGO_TERMINAL`.
- Существующие route legs переносят баланс той же партии по утверждённым узлам:
  - outbound: workshop warehouse → regional air hub → main spaceport → orbital cargo terminal → Meridian cargo terminal;
  - inbound: тот же маршрут в обратном направлении.
- Завершённый NPC UNLOAD переводит outbound shipment balance в склад «Меридиана». Завершённый NPC LOAD разрешает inbound route; доставка на Новую Эдем переводит баланс в склад мастерской только после фактического перехода shipment в `DELIVERED`.
- `ARRIVED_AWAITING_STATION_CAPACITY` и `ARRIVED_AWAITING_PLANET_CAPACITY` сохраняют ресурс на терминальном узле Ledger до возможности приёмки. Новые work orders не выполняются в тот же world tick, как и в исходной логистике.
- Используются detached-копия Ledger, стабильные RequestId от ShipmentId, проверка инвариантов и запрет регресса route leg / terminal status.
- Добавлен `LedgerManaged` для Meridian shipments.
- Migration preflight/apply теперь включает складской остаток станции и активные outbound/inbound shipments. Активные партии мигрируют в текущем узле маршрута; уже доставленные партии не начисляются повторно, так как их ресурс уже находится на конечном складе. Legacy station warehouse очищается после успешной миграции и далее проецируется из Ledger.
- Миграция остаётся выключенной; никакие игровые сохранения не мигрировались.

### Тестовые исходники добавлены

В `Server.Tests/ResourceLedgerLegacyAdapterTests.cs` добавлены тесты:
- миграция складского остатка «Меридиана» и активных партий на текущих узлах маршрута;
- полный outbound + inbound цикл с NPC LOAD/UNLOAD, retry и проверкой общего количества;
- ожидание вместимости станции с сохранением баланса на терминале;
- отклонение backward route-leg перехода без изменения Ledger.

Добавлено пять тестов (включая ожидание вместимости на стороне Новой Эдем). **Эти тесты не запускались.** Наличие тестовых исходников не означает прохождение тестов.

### Границы и проверка

- Проект нацелен на .NET 10; Release build и Server.Tests остаются NOT VERIFIED.
- В текущей среде .NET SDK отсутствует.
- GitHub Actions не запускались.
- Unity и Android не затрагивались.
- Миграция не включалась.
- PR/merge не создавались; main/integration не менялись.
- Перед включением migration нужен отдельный backup/restore и runtime migration acceptance.

**Статус:** SOURCE IMPLEMENTED / NOT VERIFIED. Следующее действие — локальная Release-сборка и полный запуск Server.Tests через Codex. Не разблокировать производство «Керна» до положительных результатов и отдельной проверки миграции.


Проверка через Codex заведена: [Issue #47 — Release build and tests](https://github.com/i-strannik-i/eternal-galaxy/issues/47). Codex работает в отдельной ветке `test/resource-ledger-meridian-logistics-validation-0-1`, основанной на исходном HEAD `2bfaad04faf524bc1e359f71d8e61a512a2ea96d`.
