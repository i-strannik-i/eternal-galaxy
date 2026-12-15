# Серверное производство кораблей и рынок чертежей · Issue #50

- Дата 14 декабря 2026 года.
- Рабочая ветка `feature/ship-production-blueprint-market-0-1`.
- База `origin/docs/resource-ledger-gate-roadmap-sync-0-2` · `b7e41b7605cc2f24ade7592fffa190c1d6025c14`.
- Итоговый SHA проверенного кода и тестов `ae4043049deb4300408535e230655abfb1d4dd28`. Серверная реализация находится в коммите `f43cfab2c2db99da0f124d0fd3fde70667a54f1c`. Финальный HEAD публикации указан в итоговом комментарии Issue #50.
- [Issue #50](https://github.com/i-strannik-i/eternal-galaxy/issues/50) · [Серверная спецификация](../02_GAMEPLAY/SHIP_PRODUCTION_AND_BLUEPRINT_MARKET_0_1.md).

## Аудит базовой ветки и контрактов

Сравнили фактические remote heads, ROADMAP, STATUS, PROJECT_DEVELOPMENT_STATE и DECISIONS. Исходный локальный checkout был на integration `72b21da`. Актуальный remote `main` имел SHA `f8669af1fd81ae91f4a0236c918a31b2ae2f5480`. Серверную основу подтвердила ветка `b7e41b7` с кодом и отчётом миграционного gate Issue #49. Её история содержит `99643664332ec4759d6105d868b2f9e1ad76f146` с приёмкой gate и `b6cb9a6616576dc5b3eaada7d196daa55854801d` с follow-up «Керна». Основной checkout и существующие ветки сохранили свои коммиты. [Миграционный gate](RESOURCE_LEDGER_BACKUP_RESTORE_MIGRATION_GATE_0_1_REPORT.md) · [Follow-up «Керна»](KERN_FOLLOWUP_0_1_REPORT.md).

| Область | Вывод аудита |
|---|---|
| Общий Ledger и миграция | AccountStore уже содержит общий Ledger и переключает legacy-проекции через migration version. Нынешняя версия сохранения может оставаться 0. Типизированные входы выдаются заказу через тот же Ledger независимо от состояния legacy migration. [Ресурсный каталог](../02_GAMEPLAY/MINING_AND_INDUSTRY_RESOURCE_CATALOG_1_0.md) · [Спецификация миграции](../02_GAMEPLAY/MINING_INDUSTRY_PROCESSING_AND_LEGACY_MIGRATION_1_0.md) |
| Meridian logistics | Серверный маршрут идёт по существующим route legs. NPC LOAD/UNLOAD фиксируют переходы того же баланса партии. Сценарии outbound/inbound, capacity wait, повтор и перезапуск покрыты существующими тестами. [Release-проверка логистики](RESOURCE_LEDGER_MERIDIAN_VALIDATION_0_1_REPORT.md) |
| Корабли | Реестр хранится в `MeridianShips`. Проверки trusted registration вынесены в общую функцию изменения текущего снимка. Готовый вариант получает существующий класс каталога и связь с заказом. [Реестр](../02_GAMEPLAY/MERIDIAN_SHIP_REGISTRY_0_1.md) · [Продажа готовых кораблей и навигация](../02_GAMEPLAY/MERIDIAN_SHIPYARD_AND_NAVIGATION_0_1.md) |
| BOM и списание | Сверка Markdown с серверным каталогом подтвердила 12 базовых комплектов со специализациями «Меридиана», 16 позиций «Керна» на 76 EA и 16 компонентных рецептов. Расхождений ID, количеств и единиц в этих позициях нет. Таблица BOM со старым предложением о списании в конце приведена в соответствие с Issue #50 и утверждённым списанием в `IN_PROGRESS`. [BOM и рецепты](../02_GAMEPLAY/MINING_INDUSTRY_SHIP_BLUEPRINT_BOM_0_2.md) · [Каталог кораблей](../02_GAMEPLAY/TRANSPORT_AND_MINING_SHIP_CATALOG_0_1.md) · [Расходуемые чертежи](CONSUMABLE_SHIP_BLUEPRINTS_0_2_REPORT.md) |
| Площадки и «Керн» | Новая Эдем производит `BP_INDUSTRIAL_KERN` v1. «Меридиан» производит 12 вариантов BOM версии `0.2`. Использованы существующие ID и параметры «Керна». Проверено наличие подготовленных Blender, GLB и изображений в базовой ветке. [Спецификация «Керна»](../02_GAMEPLAY/INDUSTRIAL_KERN_1_0.md) · [Отчёт моделирования](INDUSTRIAL_KERN_1_0_REPORT.md) |
| Валюта и юрлица | Фактический платёжный контракт верфи использует `EdenCitizen.Credits`. API рынка принимает целое количество этих же Credits. GC из прежней редакции спецификации не участвует в расчёте. Организационные чертёж и материалы проверяются по роли `owner`. Платёж идёт через персонажей сделки. При завершении организационного заказа текущий реестр выдаёт корабль персонажу-инициатору, а заказ сохраняет связь с организацией. |

## Проверенные производственные BOM

Сверены классы, количества общего корпуса и специализации по каждой строке BOM 0.2. Все входы заказов соответствуют точным `COMP_*` из 16 рецептов и расходуются в EA. Вложенные `COMP_*` раскрываются по зарегистрированным рецептам. Листовые `ALLOY_*`, `METAL_*` и `MAT_*` сопоставлены с ресурсными ID и учитываются в PU. Газы описаны в GU и не входят в корневые BOM. Для `METAL_RARE_EARTH` использован агрегированный товарный ID из примечания BOM и ресурсного каталога. Сверка не выявила расхождений в ID, единицах и количествах используемых позиций.

| BlueprintId | Версия | Класс | Площадка | Всего EA |
|---|---|---|---|---:|
| `BP_TRANSPORTER_GENERAL` | 0.2 | TRANSPORTER | «Меридиан» | 41 |
| `BP_TRANSPORTER_ORE` | 0.2 | TRANSPORTER | «Меридиан» | 42 |
| `BP_TRANSPORTER_GAS` | 0.2 | TRANSPORTER | «Меридиан» | 41 |
| `BP_INDUSTRIAL_HEAVY_CARGO` | 0.2 | INDUSTRIAL | «Меридиан» | 77 |
| `BP_KBT_BULK_CARRIER` | 0.2 | KBT | «Меридиан» | 154 |
| `BP_FRIGATE_PROSPECTOR` | 0.2 | FRIGATE | «Меридиан» | 24 |
| `BP_MINER_STANDARD` | 0.2 | MINER | «Меридиан» | 35 |
| `BP_INDUSTRIAL_MINING_BARGE` | 0.2 | INDUSTRIAL | «Меридиан» | 85 |
| `BP_INDUSTRIAL_GAS_EXTRACTOR` | 0.2 | INDUSTRIAL | «Меридиан» | 75 |
| `BP_EXPLORER_GEOLOGIST` | 0.2 | EXPLORER | «Меридиан» | 36 |
| `BP_ENGINEERING_SERVICE` | 0.2 | ENGINEERING | «Меридиан» | 48 |
| `BP_KBT_FLEET_SUPPORT` | 0.2 | KBT | «Меридиан» | 134 |
| `BP_INDUSTRIAL_KERN` | 1 | INDUSTRIAL | Новая Эдем | 76 |

## Подтверждённое состояние

| Уровень | Подтверждение |
|---|---|
| SOURCE IMPLEMENTED | HTTP API рынка и заказов. NPC-предложения с явным запасом и опциональным пополнением. Escrow и передача того же ID. Доверенный выпуск с provenance и дедупликацией событий. Конфигурируемые площадки, полный резерв Ledger, расход при старте, сохранённый прогресс, отмена и восстановление после ошибки. |
| BUILD VERIFIED | Release restore и сборка сервера и тестового проекта прошли с 0 предупреждений и 0 ошибок. |
| TESTS VERIFIED | 19 новых тестов. Целевая выборка Meridian, Ledger и производства 130/130. Полный `Server.Tests` 187/187. |
| RUNTIME VERIFIED | Локальный ASP.NET Core TestServer в среде `Production` проверил авторизацию, каталог, предпросмотр, приём и получение заказа, а также продвижение сохранённого резерва в очередь фоновым работником. Отдельный сценарий закрыл и пересоздал Production TestServer на одном синтетическом сохранении: фоновый работник запустил «Керн», возобновил сборку, завершил её и зарегистрировал единственный корабль. Отдельный тест подтвердил, что Production startup и world ticker оставляют migration version 0 на legacy-фикстуре. |
| NOT TESTED | Эксплуатация на живом сервере, несколько процессов записи в один файл, аварийное отключение питания, реальные сохранения, типизированная доставка по маршрутам, Unity, Android и EGO. |

## Сценарии приёмки

- «Керн». Покупка NPC-чертежа, тестовое пополнение Ledger, отказ при недостаче позиции и проверка другого адреса склада. Затем полный резерв, отмена с возвратом того же ID, повторный заказ, атомарный старт и расход, возобновление после открытия сохранения, READY и регистрация одного `INDUSTRIAL_KERN` на Новой Эдем. Повтор завершения возвращает сохранённый ShipId. Ledger содержит ожидаемый остаток и нулевой резерв после расхода.
- «Меридиан». `BP_TRANSPORTER_GENERAL` проходит проверку площадки, нехватку без частичного резерва, отмену с возвратом того же чертежа, повтор заказа, сборку, перезапуски и регистрацию существующего класса `TRANSPORTER` с отдельным variant ID. Все остальные 11 вариантов проверены на наличие версии, корректность класса, соответствие корневых EA и детерминированное раскрытие 16 рецептов в PU.
- Рынок. Пустая конфигурация, явный запас и пополнение, недостаток Credits, escrow, истечение, снятие листинга, конкурирующая покупка, один экземпляр и сохранение суммы Credits участников. Проверены одинаковый RequestId, изменённый payload и конфликт RequestId между командами.
- Производство. Конкурирующие заявки на один экземпляр и конкурирующие тики старта и регистрации. Проверены ошибочная единица в Ledger, отсутствие подмены legacy-ресурсом, организационный склад, остановка при недоступном оборудовании или смене и возобновление после перезапуска. Проверка UTC-окон исключает начисление тика через нерабочий интервал.
- Сбои. Искусственное исключение после flush и до публикации проверено для оплаты, резерва, расхода и регистрации. Сохранявшиеся байты совпали с предыдущим снимком, повтор сработал один раз. При искусственно нарушенном резерве заказ стал `FAILED`, остальные позиции сохранились. После сверки и восстановления резерва заказ возобновился через доверенную операцию.
- Регрессии. Существующие тесты проверили обе стороны Meridian cargo workflow, NPC LOAD/UNLOAD, терминальное ожидание ёмкости, Ledger, доверенную регистрацию, покупку готовых кораблей и навигацию.

## Локальный Release-прогон

Windows 11 Pro x64, ОС `10.0.26300`. SDK `10.0.404`, MSBuild `18.9.15+2ab285486`, ASP.NET Core и .NET runtime `10.0.15`. Использован локальный SDK `EternalGalaxy/DotNet10`; в командах ниже `dotnet` обозначает этот исполняемый файл.

```powershell
dotnet --info
dotnet restore Server.Tests/EternalGalaxy.Server.Tests.csproj
dotnet build Server/EternalGalaxy.Server.csproj -c Release --no-restore
dotnet build Server.Tests/EternalGalaxy.Server.Tests.csproj -c Release --no-restore
dotnet test Server.Tests/EternalGalaxy.Server.Tests.csproj -c Release --no-build --filter 'FullyQualifiedName~ShipProduction|FullyQualifiedName~Meridian|FullyQualifiedName~ResourceLedger'
dotnet test Server.Tests/EternalGalaxy.Server.Tests.csproj -c Release --no-build --filter 'FullyQualifiedName~ProductionStartupAndWorldTickerLeaveLegacyBalancesUnmigrated'
dotnet test Server.Tests/EternalGalaxy.Server.Tests.csproj -c Release --no-build
```

| Журнал | Exit code | Результат |
|---|---:|---|
| `01-sdk.log` | 0 | SDK, runtime и архитектура подтверждены |
| `02-restore.log` | 0 | Restore обоих проектов успешно |
| `03-server-build.log` | 0 | 0 Warning(s), 0 Error(s) |
| `04-test-build.log` | 0 | 0 Warning(s), 0 Error(s) |
| `05-targeted.log` | 0 | Failed 0, Passed 130, Skipped 0, Total 130 |
| `06-migration-guard.log` | 0 | Failed 0, Passed 1, Skipped 0, Total 1 |
| `07-full.log` | 0 | Failed 0, Passed 187, Skipped 0, Total 187 |

Полные журналы команд находятся в локальном `%TEMP%/eternal-galaxy-issue-50-publication`. GitHub Actions не запускались. Проверки использовали отдельные временные синтетические файлы. Production migration остаётся DISABLED.

## Изменённые файлы

- [AccountStore.Blueprints.cs](../../Server/AccountStore.Blueprints.cs), [ShipProductionState.cs](../../Server/ShipProductionState.cs) — хранение экземпляров, запросов и ответов, NPC-предложения, рынок и доверенная выдача.
- [AccountStore.ShipProduction.cs](../../Server/AccountStore.ShipProduction.cs), [ShipProductionCatalog.cs](../../Server/ShipProductionCatalog.cs) — версии BOM и входы, расчёт дефицита, резерв, очередь, рабочие тики, расход и регистрация.
- [ShipProductionEndpoints.cs](../../Server/ShipProductionEndpoints.cs), [Program.cs](../../Server/Program.cs) — аутентифицированные маршруты, конфигурация и вызов фоновой обработки.
- [AccountStore.cs](../../Server/AccountStore.cs), [MeridianDocking.cs](../../Server/MeridianDocking.cs) — единая публикация снимка, синхронизация по пути файла внутри процесса и производственные поля существующего реестра.
- [ResourceLedger.cs](../../Server/ResourceLedger.cs), [ResourceLedgerLegacyAdapter.cs](../../Server/ResourceLedgerLegacyAdapter.cs), [ResourceLedgerMigration.cs](../../Server/ResourceLedgerMigration.cs) — поддержка GU и общая копия для подготовки Ledger-транзакции.
- [ShipProductionTests.cs](../../Server.Tests/ShipProductionTests.cs) — автоматическая приёмка рынка и производства.
- [ROADMAP](../01_PRODUCT/ROADMAP.md), [STATUS](../STATUS.md), [PROJECT_DEVELOPMENT_STATE](../PROJECT_MANAGEMENT/PROJECT_DEVELOPMENT_STATE.md), [INDEX](../INDEX.md), [спецификация](../02_GAMEPLAY/SHIP_PRODUCTION_AND_BLUEPRINT_MARKET_0_1.md), [BOM](../02_GAMEPLAY/MINING_INDUSTRY_SHIP_BLUEPRINT_BOM_0_2.md) и [«Керн»](../02_GAMEPLAY/INDUSTRIAL_KERN_1_0.md) — контракт и результаты.

## Остаточные ограничения и следующий шаг

- **BLOCKED · типизированное снабжение.** Спецификация «Керна» фиксирует отсутствие конверсии PU/GU/EA в м³. Текущий Meridian workflow переносит legacy-партию Ore. Для серверного запуска типизированного снабжения нужно утвердить свойства партии, допуски погрузки, правила подсчёта объёма и авторитетный источник готовых компонентов. Синтетическая приёмка начисляла компоненты операциями общего Ledger. [Грузовые ограничения «Керна»](../02_GAMEPLAY/INDUSTRIAL_KERN_1_0.md#грузовые-ограничения)
- **UNCONFIGURED · эксплуатационные площадки.** Для первого запуска на отдельном синтетическом окружении нужны согласованные складские адреса и выдача, оборудование и смены, лимит активных заказов, рабочие тики, цены, запас и политика пополнения NPC. Доверенная выдача готова к вызову утверждёнными исследованиями, контрактами, миссиями и экспедициями.
- **Следующий этап.** Зафиксировать конфигурацию одной площадки Новой Эдем для приёмочного окружения и согласовать доставку одной партии готового компонента EA с проверкой реального объёма. После этого проверить поступление партии в тот же Ledger и её расход в заказе «Керна» на синтетическом сохранении.
