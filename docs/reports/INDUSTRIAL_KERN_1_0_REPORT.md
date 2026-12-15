# «Керн» — отчёт о проектировании и подготовке производства 1.0

- Дата проверки — 14 декабря 2026 года.
- База — `design/consumable-ship-blueprints-0-2`, `a144765eaed21208491c9c3c5a72d14734e7e9d7`.
- Ветка — `codex/first-industrial-ship`. Коммит модели, спецификации и исправления вызова теста — `f13dfb1e645660608c177f4ca7aa649949fb795e`.
- Профиль — [спецификация «Керна»](../02_GAMEPLAY/INDUSTRIAL_KERN_1_0.md), класс `INDUSTRIAL`, вариант `INDUSTRIAL_KERN`, чертёж `BP_INDUSTRIAL_KERN` v1.
- Итог — модель и проектный рецепт готовы. Запуск производственного заказа и регистрация экземпляра заблокированы состоянием серверной базы.

![«Керн», вид с носа и правого борта](../../Art/Ships/Industrial/Kern/previews/01-bow-starboard.png)

## Проверено

| Проверка | Статус | Результат |
|---|---|---|
| Базовый класс и габариты | VERIFIED | Единственный `INDUSTRIAL` в [справочнике](../02_GAMEPLAY/SHIP_CLASS_DIMENSIONS_0_1.json). Корпус 360 × 180 × 90 м |
| Идентификаторы | VERIFIED | Вариант указан в существующем [каталоге кораблей](../02_GAMEPLAY/TRANSPORT_AND_MINING_SHIP_CATALOG_0_1.md), чертёж единожды определён в [BOM](../02_GAMEPLAY/MINING_INDUSTRY_SHIP_BLUEPRINT_BOM_0_2.md#кандидат-10--керн). Проверено по документам |
| Грузовые объёмы | VERIFIED | Проверена спецификация и арифметика JSON. 100 м³ обычного трюма и отдельные 4 000 м³ промышленного отсека. Штатный набор 2 000 м³ руды + 2 000 м³ подготовленного газа |
| Ссылки BOM | VERIFIED | 16 ComponentId и 76 EA готовых входов. Вложенные рецепты разрешены до проектного каталога переработки. Legacy-позиций среди входов нет |
| Blender и GLB | VERIFIED | Blender 5.2.2 LTS. Исходник открыт повторно, GLB импортирован в пустую сцену. Сошлись группы, треугольники, PBR-материалы и габариты. PNG атласа побайтово совпал с вложенным в GLB |
| Сервер Release | VERIFIED | .NET SDK 10.0.405. `dotnet build Server/EternalGalaxy.Server.csproj -c Release` завершился с кодом 0, 0 предупреждений, 0 ошибок |
| Серверные тесты | FAILED | `dotnet test Server.Tests/EternalGalaxy.Server.Tests.csproj -c Release --logger 'console;verbosity=normal'`. После исправления вызова 106 пройдено, 2 упало, 0 пропущено |
| Покупка и расход конкретного чертежа, материалы, повторы | BLOCKED | Нет типизированного ledger, рынка экземпляров и обработчика заказа |
| Состояние заказа после перезапуска, завершение и выдача | BLOCKED | Реестр существует, но у него нет пути атомарного завершения производственного заказа и записи варианта |
| Unity, Android и EGO в игре | NOT TESTED | Unity-импорт, сцены и интерфейс отложены. Android замеры не выполнялись. Серверных обработчиков астероидной добычи для команд EGO нет |

### Модель

Исходник содержит 171 редактируемый mesh-объект. GLB без студийного света и камер содержит 8 mesh-узлов, 15 примитивов, 8 592 треугольника, 17 234 экспортированные вершины и 4 материала. Один встроенный RGB-атлас 1024 × 512. Размер GLB 635 640 байт. SHA-256 GLB — `8b9b071629145af3cf1e9ac88620d1a6df5ae56fd82ab0313be87f7370154187`.

Границы GLB в порядке XYZ от `[-180, -45, -90]` до `[180, 45, 90]` с точностью 1 мм. Носовая оптика на +X, антенны на +Y, герметичная кассета штатной конфигурации на правом борту +Z. Blender использует +Z вверх и −Y на правый борт; оси преобразованы экспортом glTF. Все восемь узлов имеют общую точку привязки и единичное преобразование в GLB. Визуально проверены рубка, кормовые сопла, бункер и газовые резервуары, нижний бур, захваты, опоры и грузовой люк с четырёх ракурсов. Blender выдал предупреждения об устаревании свойств `Material.use_nodes` и `World.use_nodes` в будущем Blender 6.0 при генерации. Экспорт и повторный импорт завершились успешно.

### Расчёт входов

Рекурсивное раскрытие 76 EA даёт 86 операций изготовления компонентов по 1 EA, если весь комплект изготавливать с нуля. Десять дополнительных EA расходуются внутри других компонентов. Контрольный итог этого сценария — 702 PU подготовленных входов на стадии изготовления компонентов. Заказ верфи резервирует только 76 EA согласно BOM.

| Подготовленный вход | PU | Подготовленный вход | PU |
|---|---:|---|---:|
| `ALLOY_STRUCTURAL_STEEL` | 275 | `ALLOY_HIGH_STRENGTH_STEEL` | 99 |
| `ALLOY_TITANIUM_AERO` | 102 | `ALLOY_NICKEL_SUPER` | 56 |
| `ALLOY_ALUMINUM_LIGHT` | 15 | `MAT_CARBON` | 2 |
| `MAT_SILICON` | 44 | `METAL_COPPER` | 65 |
| `METAL_RARE_EARTH` | 29 | `METAL_TUNGSTEN` | 11 |
| `METAL_COBALT` | 2 | `METAL_PLATINUM` | 2 |

### Серверные ошибки

- Исходный запуск тестов остановился с `CS7036` в [MeridianAcquisitionNavigationTests.cs](../../Server.Tests/MeridianAcquisitionNavigationTests.cs#L161). В тесте вызову `PurchaseMeridianShip` передан существующий фиксированный `Now`, чтобы скомпилировать набор. Производственный код для этого не менялся.
- [NavigationRejectsUnknownRoutesDuplicateActiveOrdersAndNonOwners](../../Server.Tests/MeridianAcquisitionNavigationTests.cs#L175) ожидал `ship-already-in-navigation`, получил `ship-not-in-space`.
- [RegistryContainsStableUniqueIdsAndCanonicalRoles](../../Server.Tests/NewEdenNpcRegistryTests.cs#L13) ожидал 6 позиций, получил 7.
- Остальные тесты, в том числе тесты каталогов классов и существующего реестра кораблей, прошли. Тестов жизненного цикла «Керна» в этом запуске нет.

## Почему заказ не запущен

[StoreData](../../Server/AccountStore.cs#L1106) хранит личные и районные поля `Ore`/`Alloy` и специализированные состояния логистики. В нём отсутствуют Resource Ledger, версия миграции, экземпляры чертежей и заказы верфи. [Доверенная регистрация](../../Server/AccountStore.cs#L250) принимает класс, владельца и локацию и самостоятельно сохраняет снимок. [Покупка готового корабля](../../Server/AccountStore.cs#L495) атомарно проводит покупку за существующий баланс и регистрирует готовый корабль. Она не реализует строительство. Вызов регистрации без принятого заказа выдал бы готовый корабль без подтверждённых входов.

Рассмотрены расхождения документов. Ограничения раннего BOM допускали списание к завершению. Для нового чертежа выбрано утверждённое более позднее правило 0.2: материалы и ровно один экземпляр расходуются при фактическом старте. Правило закреплено в спецификации варианта. Сопоставление обозначения GC с балансом `Credits` остаётся задачей интеграции рынка. Единицы PU/GU не задают физический объём партии. Для серверной приёмки правил погрузки требуются проектные объёмные параметры и совместимость грузов.

Следующий шаг — реализовать общий Resource Ledger и идемпотентную миграцию с резервной копией и сверкой по владельцу и локации согласно [спецификации миграции](../02_GAMEPLAY/MINING_INDUSTRY_PROCESSING_AND_LEGACY_MIGRATION_1_0.md). После этого на тестовом сохранении провести заказ через покупку экземпляра, отказ при неполном наборе, резерв, атомарный старт, повтор запроса, перезапуск, завершение и выдачу ровно одного `ShipId`.

## Файлы

- [kern.blend](../../Art/Ships/Industrial/Kern/kern.blend), [kern.glb](../../Art/Ships/Industrial/Kern/kern.glb), [kern_livery.png](../../Art/Ships/Industrial/Kern/kern_livery.png), [model.json](../../Art/Ships/Industrial/Kern/model.json).
- [01-bow-starboard.png](../../Art/Ships/Industrial/Kern/previews/01-bow-starboard.png), [02-stern-port.png](../../Art/Ships/Industrial/Kern/previews/02-stern-port.png), [03-drill-and-landing.png](../../Art/Ships/Industrial/Kern/previews/03-drill-and-landing.png), [04-dorsal.png](../../Art/Ships/Industrial/Kern/previews/04-dorsal.png).
- [INDUSTRIAL_KERN_1_0.md](../02_GAMEPLAY/INDUSTRIAL_KERN_1_0.md), [MINING_INDUSTRY_SHIP_BLUEPRINT_BOM_0_2.md](../02_GAMEPLAY/MINING_INDUSTRY_SHIP_BLUEPRINT_BOM_0_2.md), [TRANSPORT_AND_MINING_SHIP_CATALOG_0_1.md](../02_GAMEPLAY/TRANSPORT_AND_MINING_SHIP_CATALOG_0_1.md), [INDEX.md](../INDEX.md), [STATUS.md](../STATUS.md).
- [MeridianAcquisitionNavigationTests.cs](../../Server.Tests/MeridianAcquisitionNavigationTests.cs).
- `docs/reports/INDUSTRIAL_KERN_1_0_REPORT.md` — этот отчёт сохранён отдельным коммитом.
