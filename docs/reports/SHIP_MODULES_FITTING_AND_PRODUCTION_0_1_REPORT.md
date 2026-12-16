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

Добавлен `Server.Tests/ShipModuleFittingProductionTests.cs` с 10 тестами:
- покрытие всех 18 hull profiles и точное совпадение slot counts;
- целостность 34 модулей и 53 blueprint definitions;
- typed BOM references и проверка известных материалов/компонентов;
- сквозная цепочка typed material → component → module;
- производство модуля через резерв, старт, расход чертежа и выпуск;
- восстановление выдачи результата после конфликта Resource Ledger без повторного расхода входов;
- возврат чертежа и резервов при отмене до старта;
- escrow и передача модульного чертежа между персонажами;
- установка/снятие и сохранность количества в Ledger;
- загрузка/выгрузка аппаратов и HCU capacity.

На исходной feature-ветке тесты были добавлены как исходники. На последующей ветке 0.2 серверная компиляция и тестирование подтверждены. Целевой набор прошёл 38/38, полный Debug и повторный Release прошли 206/206 каждый. [Release-проверка 0.2](MODULE_PRODUCTION_RELEASE_VALIDATION_0_2_REPORT.md).

## Конфигурация для реального запуска

- Требуется явно настроить production site `MERIDIAN`: `InputLocationId`, `DeliveryLocationId`, `EquipmentOperational`, `ConcurrentOrders`, `TickSeconds`, `WorkTicks` и staffed shifts.
- Для прямого использования произведённых модулей при fitting `DeliveryLocationId` должен быть `MeridianLogistics.StationCargoTerminal`; другой адрес потребует существующей логистической доставки.
- NPC offers, цены, stock, сроки и реальные объёмы грузовых секций по умолчанию не добавлялись.
- Production migration остаётся DISABLED; живые сохранения не менялись.
- Unity/EGO UI и planner не изменялись.
- GitHub Actions не запускались.

## Проверки и дальнейшие этапы

1. В 0.2 выполнены Release restore/build и полный `Server.Tests`. Тесты проверили цепочки typed material → component → module и module → fitting, а также загрузку и выгрузку ангара.
2. Для игрового запуска требуется настроить production site и delivery address «Меридиана» на тестовом окружении.
3. Deploy/return, DC/FC, обслуживание и потери дронов/истребителей остаются отдельным этапом. EGO/Unity UI выполняется позднее.



## Последующая корректировка выдачи результата

После исходной реализации ошибка финального Ledger CREDIT переводила уже оплаченный материалами заказ в терминальный `FAILED`. В ветке `fix/module-production-output-recovery-0-1` добавлено состояние `OUTPUT_PENDING` для идемпотентной выдачи. В 0.2 также проверены повторный отказ, освобождение слота, старое FAILED-сохранение и неизменность расхода входов при повторной выдаче. [История исправления](MODULE_PRODUCTION_OUTPUT_RECOVERY_0_1_REPORT.md) · [регрессии 0.2](MODULE_PRODUCTION_TESTS_0_2_REPORT.md).
