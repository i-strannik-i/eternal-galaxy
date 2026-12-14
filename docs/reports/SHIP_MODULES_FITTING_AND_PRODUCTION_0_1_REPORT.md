# Отчёт: корабельные модули, чертежи, fitting и ангары 0.1

## Ветка и база

- Feature branch: `feature/ship-modules-fitting-production-0-1`.
- Base branch: `feature/ship-production-blueprint-market-0-1`.
- Base SHA: `fcbbf89dd9c2ecdd1cfee0d858e66948e1c156e8`.
- Все изменения изолированы в feature branch.
- PR не создан; merge/rebase не выполнялись; `main` и `integration` не изменялись.

## Что реализовано в исходниках

### Каталог и чертежи

- 34 runtime item definitions для модулей, дронов и истребителей.
- 19 component blueprint definitions: 16 рецептов переиспользованы из существующего `ShipProductionCatalog`, добавлены 3 типизированных компонента.
- 34 module/apparatus blueprint definitions.
- Всего 53 производственных blueprint definitions.
- Каждый blueprint производит один предмет за один заказ.
- Новые рецепты используют канонические типизированные `ALLOY_*`, `METAL_*`, `MAT_*` и `COMP_*`; каталог при инициализации отвергает неизвестные ItemId.
- Новые рецепты не используют общий `ORE`/`ALLOY` или legacy mix как замену типизированным материалам.

### Производство и рынок

- Component/module manufacturing orders используют существующие Blueprint Registry, NPC offers, player escrow/market и Resource Ledger.
- При создании заказа весь BOM резервируется.
- Отмена до старта освобождает резервы и возвращает тот же экземпляр чертежа.
- Фактический старт атомарно расходует BOM и чертёж.
- Завершение зачисляет один предмет нужной категории/единицы на настроенный delivery location.
- Модульные и компонентные чертежи проходят ту же проверку офферов и trusted grants, что и корабельные.

### Fitting

- Добавлены slot profiles для всех 18 canonical ship class IDs с утверждёнными количествами пяти групп и max-size.
- Установка проверяет владельца, DOCKED/OPERATIONAL, группу, размер, роль корпуса, PWR/CPU/THR и пиковую PWR.
- Установка списывает один модуль из Ledger на `MeridianLogistics.StationCargoTerminal`.
- Снятие возвращает тот же ItemId на тот же складской адрес.
- RequestId/fingerprint защищают от повторного списания или возврата.
- `TRANSPORTER` остаётся одним универсальным корпусом. Товарная, рудная и газовая секции — сменные модули, не отдельные class IDs.

### Ангары

- Добавлены отдельные предметы добывающего/боевого дрона и лёгкого/тяжёлого истребителя.
- Реализованы загрузка/выгрузка через склад «Меридиана».
- Проверяются наличие подходящего ангара, HCU и складской остаток.
- DC/FC бюджеты отображаются в профиле, но развёртывание, управление, обслуживание и боевые потери ещё не реализованы.

## Тесты

Добавлен `Server.Tests/ShipModuleFittingProductionTests.cs` с 9 тестами:
- покрытие всех 18 hull profiles и точное совпадение slot counts;
- целостность 34 модулей и 53 blueprint definitions;
- typed BOM references и проверка известных материалов/компонентов;
- сквозная цепочка typed material → component → module;
- производство модуля через резерв, старт, расход чертежа и выпуск;
- возврат чертежа и резервов при отмене до старта;
- escrow и передача модульного чертежа между персонажами;
- установка/снятие и сохранность количества в Ledger;
- загрузка/выгрузка аппаратов и HCU capacity.

**Важно: сборка и тесты этой ветки не запускались.** Добавление тестового исходника не является результатом PASS. Результаты 187/187 из базовой ветки Issue #50 не распространяются на новые изменения.

## Конфигурация для реального запуска

- Требуется явно настроить production site `MERIDIAN`: `InputLocationId`, `DeliveryLocationId`, `EquipmentOperational`, `ConcurrentOrders`, `TickSeconds`, `WorkTicks` и staffed shifts.
- Для прямого использования произведённых модулей при fitting `DeliveryLocationId` должен быть `MeridianLogistics.StationCargoTerminal`; другой адрес потребует существующей логистической доставки.
- NPC offers, цены, stock, сроки и реальные объёмы грузовых секций по умолчанию не добавлялись.
- Production migration остаётся DISABLED; живые сохранения не менялись.
- Unity/EGO UI и planner не изменялись.
- GitHub Actions не запускались.

## Открытые следующие проверки

1. Выполнить локальный Release restore/build на этой ветке.
2. Запустить полный `Server.Tests` и исправить все ошибки.
3. Проверить сквозную цепочку на синтетических данных: typed material → component → module → fitting/hangar.
4. Проверить production site и delivery address «Меридиана».
5. Отдельно спроектировать deploy/return, DC/FC, обслуживание и потери дронов/истребителей.
6. Только после серверной приёмки переходить к EGO/Unity UI.

