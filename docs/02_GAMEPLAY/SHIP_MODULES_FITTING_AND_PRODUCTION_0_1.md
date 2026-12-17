# Корабельные модули, чертежи и fitting 0.1

**Статус:** VERIFIED локально на серверной ветке 0.2. Балансные значения стартовые. [Release-проверка](../reports/MODULE_PRODUCTION_RELEASE_VALIDATION_0_2_REPORT.md).

**База:** `feature/ship-production-blueprint-market-0-1`, HEAD `fcbbf89dd9c2ecdd1cfee0d858e66948e1c156e8`.

## 1. Границы и совместимость с принятыми решениями

- Сохраняются все 18 canonical ship class IDs и пять групп слотов: `WEAPON`, `MEDIUM`, `SMALL`, `ENGINEERING_RIG`, `COMBAT_RIG`.
- Новые корпуса и новые ship class IDs не вводятся.
- `TRANSPORTER` — один универсальный корпус для обычных товаров, руды и газа. Различия задаются сменными грузовыми модулями/секциями, а не отдельными классами кораблей.
- Текущий каталог содержит только один базовый hull blueprint `BP_TRANSPORTER_GENERAL` для `TRANSPORTER`. Старые `BP_TRANSPORTER_ORE` и `BP_TRANSPORTER_GAS` поддерживаются только как compatibility aliases для уже сохранённых экземпляров: они используют универсальный BOM, не выдаются заново и не выставляются как новые NPC offers. Новые грузовые конфигурации собираются и меняются через fitting с `MODULE_CARGO_GOODS_M`, `MODULE_CARGO_ORE_M` или `MODULE_CARGO_GAS_M`.
- Дроны и истребители не занимают пять fitting-групп: они хранятся в отдельных ангарах.
- Производство, склад, чертежи, установка и снятие используют существующий AccountStore и Resource Ledger. Второй склад или второй рынок не создаётся.
- Unity остаётся последним этапом.

## 2. Реестр модулей

Реестр `ShipModuleCatalog` содержит 34 изделия. Все модули — отдельные предметы `MODULE_*`, категория Ledger `Module`, единица `EA`. Дроны и истребители также являются отдельными предметами, но для них применяется HCU ангара, а не fitting-слоты.

| ItemId | Группа | Размер | PWR | CPU | THR | Пиковая PWR | Назначение |
|---|---|---:|---:|---:|---:|---:|---|
| `MODULE_ENGINE_S` | SMALL | S | 8 | 3 | 5 | 12 | Маневровый двигатель |
| `MODULE_ENGINE_M` | SMALL | M | 14 | 5 | 9 | 18 | Двигатель среднего корпуса |
| `MODULE_ENGINE_L` | SMALL | L | 24 | 8 | 15 | 30 | Главный двигатель |
| `MODULE_WEAPON_S` | WEAPON | S | 10 | 4 | 8 | 14 | Универсальное орудие |
| `MODULE_WEAPON_M` | WEAPON | M | 18 | 7 | 14 | 25 | Универсальное орудие |
| `MODULE_WEAPON_L` | WEAPON | L | 30 | 11 | 23 | 42 | Тяжёлое орудие |
| `MODULE_SHIELD_S` | MEDIUM | S | 8 | 3 | 6 | 12 | Генератор щита |
| `MODULE_SHIELD_M` | MEDIUM | M | 16 | 6 | 12 | 24 | Генератор щита |
| `MODULE_ARMOR_S` | MEDIUM | S | 1 | 1 | 1 | 1 | Усиленная бронеплита |
| `MODULE_ARMOR_M` | MEDIUM | M | 2 | 2 | 1 | 2 | Усиленная бронеплита |
| `MODULE_REPAIR_S` | MEDIUM | S | 6 | 4 | 5 | 10 | Ремонтный комплекс |
| `MODULE_REPAIR_M` | MEDIUM | M | 12 | 7 | 10 | 20 | Ремонтный комплекс |
| `MODULE_SCANNER_S` | MEDIUM | S | 4 | 5 | 3 | 8 | Поисковый сканер |
| `MODULE_SCANNER_M` | MEDIUM | M | 8 | 9 | 5 | 14 | Поисковый сканер |
| `MODULE_MINING_LASER_S` | WEAPON | S | 9 | 4 | 7 | 13 | Буровой лазер |
| `MODULE_MINING_LASER_M` | WEAPON | M | 15 | 6 | 12 | 22 | Усиленный буровой лазер |
| `MODULE_GAS_EXTRACTOR_S` | WEAPON | S | 7 | 4 | 6 | 10 | Газовый экстрактор |
| `MODULE_GAS_EXTRACTOR_M` | WEAPON | M | 13 | 7 | 11 | 20 | Газовый экстрактор |
| `MODULE_CARGO_S` | SMALL | S | 1 | 2 | 1 | 1 | Универсальная грузовая секция |
| `MODULE_CARGO_M` | MEDIUM | M | 2 | 3 | 2 | 2 | Универсальная грузовая секция |
| `MODULE_CARGO_L` | MEDIUM | L | 3 | 4 | 3 | 3 | Универсальная грузовая секция |
| `MODULE_CARGO_GOODS_M` | MEDIUM | M | 2 | 3 | 2 | 2 | Секция обычных товаров |
| `MODULE_CARGO_ORE_M` | MEDIUM | M | 1 | 2 | 1 | 1 | Рудный контейнер |
| `MODULE_CARGO_GAS_M` | MEDIUM | M | 2 | 3 | 3 | 4 | Герметичный газовый резервуар |
| `MODULE_POWER_CORE_S` | ENGINEERING_RIG | S | 0 | 2 | 3 | 0 | Вспомогательное энергоядро; +10 PWR бюджета |
| `MODULE_POWER_CORE_M` | ENGINEERING_RIG | M | 0 | 5 | 6 | 0 | Вспомогательное энергоядро; +20 PWR бюджета |
| `MODULE_MINING_RIG_S` | ENGINEERING_RIG | S | 2 | 3 | 4 | 4 | Инженерный буровой такелаж |
| `MODULE_MINING_RIG_M` | ENGINEERING_RIG | M | 3 | 5 | 8 | 6 | Инженерный буровой такелаж |
| `MODULE_COMBAT_RIG_S` | COMBAT_RIG | S | 2 | 3 | 4 | 4 | Боевой такелаж |
| `MODULE_COMBAT_RIG_M` | COMBAT_RIG | M | 4 | 6 | 9 | 8 | Боевой такелаж |
| `MODULE_MINING_DRONE_S` | Drone Hangar | S | 2 | 2 | 2 | 2 | Добывающий дрон, 1 HCU |
| `MODULE_COMBAT_DRONE_S` | Drone Hangar | S | 3 | 3 | 3 | 4 | Боевой дрон, 1 HCU |
| `MODULE_FIGHTER_LIGHT` | Fighter Hangar | S | 0 | 0 | 0 | 0 | Лёгкий истребитель, 10 HCU |
| `MODULE_FIGHTER_HEAVY` | Fighter Hangar | M | 0 | 0 | 0 | 0 | Тяжёлый истребитель, 20 HCU |

PWR/CPU/THR — внутренние игровые единицы, не физические MW, FLOPS или температура. Модуль меньшего размера допускается в больший слот при `supports_subsize=true`; он занимает весь слот. Итоговая совместимость проверяется сервером.

## 3. Компоненты и точные производственные чертежи

### 3.1 Существующие компоненты

Для 16 существующих компонентных позиций переиспользуются без переименования рецепты и ItemId из `ShipProductionCatalog` и [Mining & Industry Ship Blueprint BOM 0.2](MINING_INDUSTRY_SHIP_BLUEPRINT_BOM_0_2.md):

- `COMP_HULL_FRAME`
- `COMP_ARMOR_PANEL`
- `COMP_THRUSTER`
- `COMP_POWER_CORE`
- `COMP_AVIONICS`
- `COMP_CARGO_BAY`
- `COMP_ORE_HOLD`
- `COMP_PRESSURE_TANK`
- `COMP_GAS_PROCESSOR`
- `COMP_DRILL_RIG`
- `COMP_MINING_HEAD`
- `COMP_SENSOR_ARRAY`
- `COMP_LAB_MODULE`
- `COMP_SERVICE_TOOLING`
- `COMP_COMMS_ARRAY`
- `COMP_CARGO_HANDLING`

Их производственные входы остаются теми же: типизированные `ALLOY_*`, `METAL_*`, `MAT_*` в PU и вложенные компоненты в EA. Рецепты не дублируются в новом каталоге.

### 3.2 Три новых компонента

| Product ItemId | Чертёж | Рецепт на 1 EA |
|---|---|---|
| `COMP_WEAPON_ASSEMBLY` | `BP_COMP_WEAPON_ASSEMBLY` v0.1 | 4 PU `ALLOY_HIGH_STRENGTH_STEEL` + 2 PU `METAL_TUNGSTEN` + 1 PU `METAL_COPPER` |
| `COMP_SHIELD_EMITTER` | `BP_COMP_SHIELD_EMITTER` v0.1 | 3 PU `METAL_COPPER` + 2 PU `METAL_RARE_EARTH` + 1 PU `ALLOY_NICKEL_SUPER` |
| `COMP_REPAIR_ASSEMBLY` | `BP_COMP_REPAIR_ASSEMBLY` v0.1 | 4 PU `ALLOY_ALUMINUM_LIGHT` + 2 PU `ALLOY_STRUCTURAL_STEEL` + 1 EA `COMP_AVIONICS` |

Все три ItemId зарегистрированы в кодовом каталоге производственных чертежей. Они не подменяют старые агрегированные `ORE`/`ALLOY` и не используют `LEGACY_ORE_MIX`/`LEGACY_ALLOY_MIX`.

### 3.3 Чертежи модулей

Все чертежи ниже имеют версию `0.1`, производят 1 EA и расходуются при фактическом старте заказа. Входы — готовые компоненты из предыдущего раздела и BOM 0.2.

| BlueprintId | Выход | Рецепт на 1 изделие |
|---|---|---|
| `BP_MODULE_ENGINE_S` | `MODULE_ENGINE_S` | `COMP_THRUSTER` ×1 + `COMP_POWER_CORE` ×1 + `COMP_AVIONICS` ×1 |
| `BP_MODULE_ENGINE_M` | `MODULE_ENGINE_M` | `COMP_THRUSTER` ×2 + `COMP_POWER_CORE` ×2 + `COMP_AVIONICS` ×1 |
| `BP_MODULE_ENGINE_L` | `MODULE_ENGINE_L` | `COMP_THRUSTER` ×4 + `COMP_POWER_CORE` ×3 + `COMP_AVIONICS` ×2 |
| `BP_MODULE_WEAPON_S` | `MODULE_WEAPON_S` | `COMP_WEAPON_ASSEMBLY` ×1 + `COMP_POWER_CORE` ×1 + `COMP_AVIONICS` ×1 |
| `BP_MODULE_WEAPON_M` | `MODULE_WEAPON_M` | `COMP_WEAPON_ASSEMBLY` ×2 + `COMP_POWER_CORE` ×2 + `COMP_AVIONICS` ×1 |
| `BP_MODULE_WEAPON_L` | `MODULE_WEAPON_L` | `COMP_WEAPON_ASSEMBLY` ×4 + `COMP_POWER_CORE` ×3 + `COMP_AVIONICS` ×2 |
| `BP_MODULE_SHIELD_S` | `MODULE_SHIELD_S` | `COMP_SHIELD_EMITTER` ×1 + `COMP_POWER_CORE` ×1 + `COMP_ARMOR_PANEL` ×1 |
| `BP_MODULE_SHIELD_M` | `MODULE_SHIELD_M` | `COMP_SHIELD_EMITTER` ×2 + `COMP_POWER_CORE` ×1 + `COMP_ARMOR_PANEL` ×1 |
| `BP_MODULE_ARMOR_S` | `MODULE_ARMOR_S` | `COMP_ARMOR_PANEL` ×2 + `COMP_HULL_FRAME` ×1 |
| `BP_MODULE_ARMOR_M` | `MODULE_ARMOR_M` | `COMP_ARMOR_PANEL` ×4 + `COMP_HULL_FRAME` ×1 |
| `BP_MODULE_REPAIR_S` | `MODULE_REPAIR_S` | `COMP_REPAIR_ASSEMBLY` ×1 + `COMP_POWER_CORE` ×1 + `COMP_AVIONICS` ×1 |
| `BP_MODULE_REPAIR_M` | `MODULE_REPAIR_M` | `COMP_REPAIR_ASSEMBLY` ×2 + `COMP_POWER_CORE` ×1 + `COMP_AVIONICS` ×1 |
| `BP_MODULE_SCANNER_S` | `MODULE_SCANNER_S` | `COMP_SENSOR_ARRAY` ×1 + `COMP_AVIONICS` ×1 + `COMP_COMMS_ARRAY` ×1 |
| `BP_MODULE_SCANNER_M` | `MODULE_SCANNER_M` | `COMP_SENSOR_ARRAY` ×2 + `COMP_AVIONICS` ×1 + `COMP_COMMS_ARRAY` ×1 |
| `BP_MODULE_MINING_LASER_S` | `MODULE_MINING_LASER_S` | `COMP_DRILL_RIG` ×1 + `COMP_MINING_HEAD` ×1 + `COMP_POWER_CORE` ×1 |
| `BP_MODULE_MINING_LASER_M` | `MODULE_MINING_LASER_M` | `COMP_DRILL_RIG` ×2 + `COMP_MINING_HEAD` ×2 + `COMP_POWER_CORE` ×1 |
| `BP_MODULE_GAS_EXTRACTOR_S` | `MODULE_GAS_EXTRACTOR_S` | `COMP_GAS_PROCESSOR` ×1 + `COMP_PRESSURE_TANK` ×1 + `COMP_SENSOR_ARRAY` ×1 |
| `BP_MODULE_GAS_EXTRACTOR_M` | `MODULE_GAS_EXTRACTOR_M` | `COMP_GAS_PROCESSOR` ×2 + `COMP_PRESSURE_TANK` ×2 + `COMP_SENSOR_ARRAY` ×2 |
| `BP_MODULE_CARGO_S` | `MODULE_CARGO_S` | `COMP_CARGO_BAY` ×1 + `COMP_CARGO_HANDLING` ×1 |
| `BP_MODULE_CARGO_M` | `MODULE_CARGO_M` | `COMP_CARGO_BAY` ×2 + `COMP_CARGO_HANDLING` ×1 |
| `BP_MODULE_CARGO_L` | `MODULE_CARGO_L` | `COMP_CARGO_BAY` ×4 + `COMP_CARGO_HANDLING` ×2 |
| `BP_MODULE_CARGO_GOODS_M` | `MODULE_CARGO_GOODS_M` | `COMP_CARGO_BAY` ×2 + `COMP_CARGO_HANDLING` ×1 |
| `BP_MODULE_CARGO_ORE_M` | `MODULE_CARGO_ORE_M` | `COMP_ORE_HOLD` ×2 + `COMP_CARGO_HANDLING` ×1 |
| `BP_MODULE_CARGO_GAS_M` | `MODULE_CARGO_GAS_M` | `COMP_PRESSURE_TANK` ×2 + `COMP_GAS_PROCESSOR` ×1 + `COMP_CARGO_HANDLING` ×1 |
| `BP_MODULE_POWER_CORE_S` | `MODULE_POWER_CORE_S` | `COMP_POWER_CORE` ×1 + `COMP_AVIONICS` ×1 |
| `BP_MODULE_POWER_CORE_M` | `MODULE_POWER_CORE_M` | `COMP_POWER_CORE` ×2 + `COMP_AVIONICS` ×1 |
| `BP_MODULE_MINING_RIG_S` | `MODULE_MINING_RIG_S` | `COMP_DRILL_RIG` ×1 + `COMP_MINING_HEAD` ×1 |
| `BP_MODULE_MINING_RIG_M` | `MODULE_MINING_RIG_M` | `COMP_DRILL_RIG` ×2 + `COMP_MINING_HEAD` ×1 |
| `BP_MODULE_COMBAT_RIG_S` | `MODULE_COMBAT_RIG_S` | `COMP_WEAPON_ASSEMBLY` ×1 + `COMP_AVIONICS` ×1 |
| `BP_MODULE_COMBAT_RIG_M` | `MODULE_COMBAT_RIG_M` | `COMP_WEAPON_ASSEMBLY` ×1 + `COMP_ARMOR_PANEL` ×1 + `COMP_AVIONICS` ×1 |
| `BP_MODULE_MINING_DRONE_S` | `MODULE_MINING_DRONE_S` | `COMP_SENSOR_ARRAY` ×1 + `COMP_MINING_HEAD` ×1 + `COMP_AVIONICS` ×1 |
| `BP_MODULE_COMBAT_DRONE_S` | `MODULE_COMBAT_DRONE_S` | `COMP_WEAPON_ASSEMBLY` ×1 + `COMP_AVIONICS` ×1 + `COMP_POWER_CORE` ×1 |
| `BP_MODULE_FIGHTER_LIGHT` | `MODULE_FIGHTER_LIGHT` | `COMP_WEAPON_ASSEMBLY` ×1 + `COMP_THRUSTER` ×1 + `COMP_AVIONICS` ×1 |
| `BP_MODULE_FIGHTER_HEAVY` | `MODULE_FIGHTER_HEAVY` | `COMP_WEAPON_ASSEMBLY` ×2 + `COMP_THRUSTER` ×2 + `COMP_AVIONICS` ×1 + `COMP_ARMOR_PANEL` ×1 |

Итого каталог содержит 19 чертежей компонентов (16 существующих + 3 новых) и 34 чертежа модулей/аппаратов: 53 отдельных производственных blueprint definitions. Каждый экземпляр чертежа — отдельный расходуемый актив в общем Blueprint Registry.

## 4. Производство компонентов и модулей

- Все новые компонентные и модульные производственные заказы первой версии выполняются на площадке `MERIDIAN`. Склад входов и адрес выдачи задаются существующей конфигурацией `ShipProduction:Sites`; цены, начальные запасы, рабочие смены и производительность не назначаются документом.
- Заказ принимает существующий `BlueprintInstanceId`. Наличие чертежа не создаёт компоненты.
- При создании заказа сервер проверяет владельца чертежа, площадку и весь BOM, затем резервирует каждый вход в Resource Ledger. Категория и единица должны совпасть с рецептом.
- До старта отмена освобождает все резервы и возвращает тот же экземпляр чертежа в `AVAILABLE`.
- При старте атомарно расходуются все зарезервированные входы и чертёж переходит в `CONSUMED`.
- По завершении ровно один готовый предмет зачисляется в Ledger на настроенный адрес выдачи: `Component/EA` или `Module/EA`. Для прямой установки на пристыкованный к «Меридиану» корабль `DeliveryLocationId` площадки должен указывать на `MeridianLogistics.StationCargoTerminal`; если выбран другой адрес, предмет доставляется туда существующей логистикой до установки.
- Рабочий тик засчитывается в действующей смене. При паузе сохраняются завершённые тики, а при возобновлении назначается срок следующего тика. Изменение адресов площадки приостанавливает производственную работу до восстановления условий заказа.
- При ошибке выдачи после последнего тика заказ переходит в `OUTPUT_PENDING` и освобождает производственный слот. Фоновый цикл повторяет CREDIT на сохранённый адрес с тем же Ledger RequestId. Успешная выдача переводит заказ в `COMPLETED`.
- Заказы сохраняются в AccountStore и продвигаются существующим мировым тикером; повторный запрос и повторное событие не должны создавать повторный расход или выпуск.
- Компонентные рецепты не раскрываются автоматически в заказе модуля. Игрок/EGO должны обеспечить наличие готовых компонентов. Их собственные чертежи производят компоненты из типизированных материалов и вложенных компонентов.
- Старые агрегированные `ORE`/`ALLOY` и legacy-позиции не принимаются как замена новым типизированным входам.

## 5. Рынок чертежей

Используется существующий рынок расходуемых чертежей Issue #50:
- NPC-офферы, выдача доверенными системами, escrow, продажа и передача одного экземпляра;
- общий `BlueprintInstanceId`, история provenance и существующий баланс Credits;
- никакой копии чертежа при продаже;
- повторное использование после успешного старта запрещено.

Новые компонентные и модульные BlueprintId включены в тот же валидируемый каталог офферов/выдачи. Не создаётся отдельный рынок модулей или второй кошелёк.

## 6. Fitting и инвентарь

### 6.1 Пять групп слотов

Для всех 18 корпусов реализованы runtime-профили слотов и максимальных размеров, перечисленные в [UNIFIED_SHIP_FITTING_0_1.md](UNIFIED_SHIP_FITTING_0_1.md) и [SHIP_FITTING_LIMITS_AND_HANGARS_0_1.md](SHIP_FITTING_LIMITS_AND_HANGARS_0_1.md).

Слот имеет стабильный идентификатор вида `WEAPON-01`, `MEDIUM-02`, `SMALL-03`, `ENGINEERING_RIG-01` или `COMBAT_RIG-01`. Сервер проверяет:
- существование слота на фактическом `ClassId` корабля;
- совпадение группы и совместимость роли корпуса;
- максимальный размер и `supports_subsize`;
- PWR/CPU/THR и пиковую PWR;
- наличие ровно одного предмета в Resource Ledger на текущем адресе корабля;
- право собственности и состояние корабля.

Установка и снятие доступны только собственнику корабля, когда корабль operational и имеет состояние `DOCKED` на «Меридиане». Установка списывает один модуль из Ledger на `MeridianLogistics.StationCargoTerminal` и сохраняет его в слоте. Снятие возвращает тот же ItemId на этот же складской адрес. Команда имеет RequestId и защищена от повторного списания/зачисления.

### 6.2 Ангары

- Ангары дронов и истребителей независимы от пяти групп слотов.
- Сервер поддерживает загрузку/выгрузку произведённых предметов с `MeridianLogistics.StationCargoTerminal` в ангар и обратно с проверкой типа ангара и HCU.
- Дроны S занимают 1 HCU. Лёгкий истребитель — 10 HCU, тяжёлый — 20 HCU. Загрузка и выгрузка выполняются через склад `MeridianLogistics.StationCargoTerminal`.
- Хранение в ангаре расходует HCU, но не DC/FC. Бюджеты DC/FC показываются в fitting-профиле и предназначены для будущего развёртывания/управления.
- Развёртывание, возврат из боя, обслуживание, потери и боевое управление дронами/истребителями ещё не реализованы этим срезом.

### 6.3 Транспортник

Грузовые секции `MODULE_CARGO_GOODS_M`, `MODULE_CARGO_ORE_M` и `MODULE_CARGO_GAS_M` — предметы оснащения одного `TRANSPORTER`. Переконфигурация не меняет ClassId и не требует покупки нового корпуса. Фактическая вместимость секций в м³ остаётся привязана к отдельной спецификации грузового отсека; здесь объём не выдумывается. Цель 100 м³ обычного груза и 4 000 м³ промышленной ёмкости сохраняется для конкретного `INDUSTRIAL_KERN`, не переносится автоматически на TRANSPORTER.

## 7. Серверные API

Все операции требуют авторизованного токена персонажа.

| Метод | Путь | Назначение |
|---|---|---|
| GET | `/characters/{id}/ship-production/module-catalog` | Каталог component/module blueprint definitions |
| POST | `/characters/{id}/ship-production/module-orders` | Заказать изготовление компонента или модуля |
| GET | `/characters/{id}/ship-production/module-orders` | Список заказов |
| GET | `/characters/{id}/ship-production/module-orders/{orderId}` | Состояние заказа |
| POST | `/characters/{id}/ship-production/module-orders/{orderId}/cancel` | Отмена до старта |
| GET | `/characters/{id}/ships/{shipId}/fitting` | Слоты, установленные модули, бюджеты и ангары |
| POST | `/characters/{id}/ships/{shipId}/fitting/install` | Установить модуль в слот |
| POST | `/characters/{id}/ships/{shipId}/fitting/remove` | Снять модуль |
| POST | `/characters/{id}/ships/{shipId}/fitting/hangar/load` | Загрузить аппарат в ангар |
| POST | `/characters/{id}/ships/{shipId}/fitting/hangar/unload` | Выгрузить аппарат из ангара |

## 8. Проверки, добавленные в исходники

Новые тесты покрывают:
- наличие fitting-профиля для всех 18 canonical class IDs и согласованное число слотов TRANSPORTER;
- уникальность 34 модулей и 53 blueprint definitions;
- типизированные входы component/module рецептов и ссылочную целостность компонентных ItemId;
- производство модуля через резерв, старт, расход чертежа, завершение и зачисление результата;
- возврат чертежа и материалов при отмене до старта;
- покупку/escrow/передачу модульного чертежа существующим рынком;
- установку/снятие модуля и сохранение количества в Ledger;
- загрузку/выгрузку дронов/истребителей и HCU-лимиты.

**Статус выполнения:** тестовый исходник добавлен, но сборка и выполнение тестов этой ветки не запускались. Никакой результат PASS не заявляется.

## 9. Открытые ограничения

- Нужна локальная Release-сборка и полный `Server.Tests` на этой ветке.
- Нужно проверить сквозной цикл добыча → типизированный материал → компонент → модуль → fitting на реальном конфиге складов.
- Для запуска требуется отдельная конфигурация `MERIDIAN` production site: InputLocationId, DeliveryLocationId, оборудование, смены, ConcurrentOrders, TickSeconds, WorkTicks и NPC-офферы. Никаких цен/запасов по умолчанию не добавлено.
- Реальная миграция пользовательских сохранений не выполняется; `ResourceLedgerMigration` остаётся DISABLED.
- Развёртывание дронов/истребителей, DC/FC runtime, боевые циклы, повреждение/ремонт модулей, EGO planner и Unity UI — последующие этапы.
- PWR/CPU/THR и рецепты являются начальными игровыми параметрами; требуется балансировка после тестов.
- Никаких GitHub Actions не запускалось. `main` и `integration` не изменялись; PR/merge не создавался.


**Отчёт реализации:** [SHIP_MODULES_FITTING_AND_PRODUCTION_0_1_REPORT.md](../reports/SHIP_MODULES_FITTING_AND_PRODUCTION_0_1_REPORT.md).
