# Meridian Resource Ledger 0.1 — отчёт Release-проверки

- Задание — [Issue #47](https://github.com/i-strannik-i/eternal-galaxy/issues/47).
- База — `feature/resource-ledger-meridian-logistics-write-path-0-1`, `3e535e6963ae7e64b0fc6fb0fb0add257b87c766`. Исходный кодовый SHA `2bfaad04faf524bc1e359f71d8e61a512a2ea96d` является предком базы. Между этими SHA менялись четыре документа.
- Проверочная ветка — `test/resource-ledger-meridian-logistics-validation-0-1`. Итоговый проверенный код и тесты — `f8e795b9ecdd03105e30d2e0b86174e1673e1253`. Отчёт и обновления статуса оформлены следующим коммитом.
- **VERIFIED** — локальная Release-сборка и точечный набор Meridian/Resource Ledger на синтетических сохранениях.
- **NOT VERIFIED** — полный серверный набор, production migration и приёмка реальных сохранений. Три теста вне Meridian/Resource Ledger остаются красными.

## Среда и команды

Windows 11 Pro x64, ОС `10.0.26300`, RID `win-x64`, .NET SDK `10.0.405`, MSBuild `18.9.25+13555f31c`, хост `10.0.16`. Установлены `Microsoft.NETCore.App`, `Microsoft.AspNetCore.App` и `Microsoft.WindowsDesktop.App` версии `10.0.16`. `dotnet --list-sdks` показала только `10.0.405`. В PATH текущего процесса использована имеющаяся локальная установка `%TEMP%/eg-dotnet10`. `dotnet --info` и `dotnet --list-sdks` завершились с кодом 0.

```powershell
dotnet --info
dotnet --list-sdks
dotnet restore Server/EternalGalaxy.Server.csproj
dotnet build Server/EternalGalaxy.Server.csproj --configuration Release --no-restore
dotnet test Server.Tests/EternalGalaxy.Server.Tests.csproj --configuration Release
dotnet test Server.Tests/EternalGalaxy.Server.Tests.csproj --configuration Release --filter 'FullyQualifiedName~Meridian|FullyQualifiedName~ResourceLedger'
```

| Проверка | База | Итоговый код |
|---|---|---|
| Server restore | exit 0 | exit 0 |
| Server Release build | exit 0, 0 предупреждений, 0 ошибок | exit 0, 0 предупреждений, 0 ошибок |
| Все Server.Tests | exit 1, 125 passed / 8 failed / 0 skipped, всего 133 | exit 1, 137 passed / 3 failed / 0 skipped, всего 140 |
| Точечные Meridian/Resource Ledger | — | exit 0, 84 passed / 0 failed / 0 skipped |

Полные выводы `environment.txt`, `baseline-{restore,build,test}.txt` и `final-{restore,build,test,focused}.txt` с кодами завершения сохранены локально в `%TEMP%/eg-issue47-validation`.

## Доказательства по логистике

- Сквозной тест записывает мигрированную синтетическую фикстуру в отдельный JSON и работает через реальный [AccountStore](../../Server/AccountStore.cs) с повторным открытием файла. Исходные остатки: 8 ед. на складе мастерской, 5 ед. на станции. Outbound 4 ед. снижает первый остаток до 4, двигает партию по существующим узлам и повышает склад станции до 9 только после NPC UNLOAD. Inbound 3 ед. снижает склад станции до 6, проходит NPC LOAD и обратные узлы. Склад мастерской остаётся равным 4 до прибытия и становится равным 7. Итог — 13 ед. суммарно, нулевой остаток партии на всех узлах, оба статуса `DELIVERED`, инварианты Ledger соблюдены. Snapshot показывает те же остатки и статусы. [Интеграционный тест](../../Server.Tests/MeridianLedgerAccountStoreTests.cs)
- Повторы outbound и inbound `RequestId` возвращают тот же shipment, в том числе после перезапуска и доставки. Изменённое количество с тем же ID получает `idempotency-conflict`. Повторный и более старый тик после перезапуска не меняют ревизию Ledger и не продвигают маршрут или NPC LOAD.
- При ожидании ёмкости станции груз остаётся на `MERIDIAN_CARGO_TERMINAL` до освобождения места и NPC UNLOAD. При ожидании ёмкости Новой Эдем партия остаётся на терминальном адресе мастерской под владельцем груза, а не в складском остатке. Проверены освобождение места и единственное зачисление. Отдельная мигрированная партия `ARRIVED` возобновляет разгрузку обычным NPC-порядком.
- Миграция переносит остатки складов и активные партии в их текущие узлы. Доставленные партии обоих направлений уже включены в конечный склад и повторно не начисляются. Отрицательные тесты отклоняют несогласованные статус, направление и номер участка до записи.
- Detached commit отклоняет регресс участка и статуса. В тесте отката первый перенос успевает примениться к кандидату, затем вторая партия без остатка останавливает транзакцию. Исходный Ledger сохраняет прежнюю ссылку, ревизию и балансы. [Тесты адаптера](../../Server.Tests/ResourceLedgerLegacyAdapterTests.cs)

## Изменения

| Файл | Изменение |
|---|---|
| [Server/AccountStore.cs](../../Server/AccountStore.cs) | Повтор уже учтённого резерва возвращает существующий shipment без повторной записи snapshot |
| [Server/MeridianOperations.cs](../../Server/MeridianOperations.cs) | Переиспользование существующих маршрутов, сохранение последнего продвинувшего груз тика, обработка восстановленного терминального состояния `ARRIVED` |
| [Server/ResourceLedgerLegacyAdapter.cs](../../Server/ResourceLedgerLegacyAdapter.cs) | Валидация состояния и идентичности партии, отсутствие повторного расхода, защита от обхода NPC UNLOAD и регресса с сохранением штатного возврата UNLOAD в ожидание вместимости |
| [Server/ResourceLedgerMigration.cs](../../Server/ResourceLedgerMigration.cs) | Общая проверка маршрутного состояния, отказ на дублирующихся ID партии или запроса до миграции |
| [Server.Tests/MeridianLedgerAccountStoreTests.cs](../../Server.Tests/MeridianLedgerAccountStoreTests.cs) | Outbound/inbound, повторы, запись и перезапуск, NPC-заказы, баланс и snapshot |
| [Server.Tests/ResourceLedgerLegacyAdapterTests.cs](../../Server.Tests/ResourceLedgerLegacyAdapterTests.cs) | Негативные проверки, восстановление `ARRIVED`, история доставок обоих направлений и явные стартовые остатки тестовых фикстур |
| [Server.Tests/ResourceLedgerMigrationTests.cs](../../Server.Tests/ResourceLedgerMigrationTests.cs) | Явное обнуление посторонних стартовых запасов тестового района |
| [PROJECT_DEVELOPMENT_STATE.md](../PROJECT_MANAGEMENT/PROJECT_DEVELOPMENT_STATE.md), [STATUS.md](../STATUS.md) | Фактические результаты и оставшиеся блокеры |

Пять исходных падений Ledger были вызваны тем, что тесты ожидали нулевые сторонние запасы при стандартных 12 Ore и 6 Alloy района. Это давало, например, 30 вместо 12, 21 вместо 3 и две записи там, где фикстура ожидала одну. Тестовые фикстуры теперь задают исходные значения явно. Игровые стартовые запасы сохранены.

## Оставшиеся ошибки полного набора

| Тест и строка | Результат на базе и в итоговом прогоне |
|---|---|
| [NewEdenEconomyTests.AccountStore_PersistsCitizenAndSharedDistrictAcrossRestart](../../Server.Tests/NewEdenEconomyTests.cs#L118) | `Assert.Null`, получено `state-changed` |
| [NewEdenEconomyTests.WorldTicker_AdvancesWorkshopWithoutPlayerApiRequest](../../Server.Tests/NewEdenEconomyTests.cs#L207) | Ожидалось `0`, получено `1` |
| [NewEdenApiIntegrationTests.HttpApi_CompletesPermitMiningRefiningAndMarketCycle](../../Server.Tests/NewEdenApiIntegrationTests.cs#L102) | HTTP `409 Conflict` вместо `200 OK`. Проверка ответа в [PostOrder](../../Server.Tests/NewEdenApiIntegrationTests.cs#L307) |

Эти три ошибки воспроизвелись до исправлений Meridian. Их диагностика требует отдельной проверки экономики и HTTP. [ROADMAP](../01_PRODUCT/ROADMAP.md) и исходная feature-ветка сохраняют прежнее содержание.

## Ограничения

Миграция выполнена только в тестовых фикстурах. Startup hook отсутствует, backup/restore реального сохранения и runtime migration остаются открытыми. Складские значения в тестах принадлежат фикстурам. Узлы маршрута, логические этапы LOAD/UNLOAD, производственные параметры и ветки `main`/`integration` остаются прежними. Unity и Android вне проверки. Производство «Керна» остаётся BLOCKED. PR, merge и ручные запуски GitHub Actions отсутствуют.
