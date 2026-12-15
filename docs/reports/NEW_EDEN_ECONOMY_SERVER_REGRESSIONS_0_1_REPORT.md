# Новая Эдем — серверные регрессии экономики 0.1

- Задание — [Issue #48](https://github.com/i-strannik-i/eternal-galaxy/issues/48).
- Исходный HEAD — `b020071706ae267db824b9e10ded455ae5282bd2`. Это актуальный HEAD ветки `test/resource-ledger-meridian-logistics-validation-0-1` на начало работы. Он включает проверенный код Meridian `f8e795b9ecdd03105e30d2e0b86174e1673e1253`.
- Ветка — `fix/new-eden-economy-server-regressions-0-1`. Итоговый SHA проверенного кода — `f8727aea751d2944d4be4a2db09b7979d4cf5b63`. Отчёт и статус опубликованы следующим коммитом.
- **VERIFIED** — Release restore/build, все три сценария Issue #48, полный `Server.Tests` и точечный Meridian/Resource Ledger.

## Среда и проверка

Windows 11 Pro x64, ОС `10.0.26300`, RID `win-x64`. `dotnet --info` и `dotnet --list-sdks` завершились с кодом 0. SDK `10.0.405`, MSBuild `18.9.25+13555f31c`, хост и runtimes `Microsoft.NETCore.App`, `Microsoft.AspNetCore.App` и `Microsoft.WindowsDesktop.App` — `10.0.16`. Использован локальный SDK из `%TEMP%/eg-dotnet10`.

```powershell
dotnet --info
dotnet --list-sdks
dotnet restore Server/EternalGalaxy.Server.csproj
dotnet build Server/EternalGalaxy.Server.csproj --configuration Release --no-restore
dotnet test Server.Tests/EternalGalaxy.Server.Tests.csproj --configuration Release

dotnet test Server.Tests/EternalGalaxy.Server.Tests.csproj --configuration Release --filter 'FullyQualifiedName=EternalGalaxy.Server.Tests.NewEdenEconomyTests.AccountStore_PersistsCitizenAndSharedDistrictAcrossRestart'
dotnet test Server.Tests/EternalGalaxy.Server.Tests.csproj --configuration Release --filter 'FullyQualifiedName=EternalGalaxy.Server.Tests.NewEdenEconomyTests.WorldTicker_AdvancesWorkshopWithoutPlayerApiRequest'
dotnet test Server.Tests/EternalGalaxy.Server.Tests.csproj --configuration Release --filter 'FullyQualifiedName=EternalGalaxy.Server.Tests.NewEdenApiIntegrationTests.HttpApi_CompletesPermitMiningRefiningAndMarketCycle'
dotnet test Server.Tests/EternalGalaxy.Server.Tests.csproj --configuration Release --filter 'FullyQualifiedName~Meridian|FullyQualifiedName~ResourceLedger'
```

На чистой базе сначала выполнены сборка и полный набор. Три точечных запуска на базе использовали те же полные фильтры с `--no-build` поверх уже собранного тестового проекта. После исправления выполнены restore, build, три точечных сценария, Meridian/Resource Ledger и полный набор в таком порядке. Полные исходные и итоговые журналы с кодами завершения сохранены в `%TEMP%/eg-issue48-economy/issue48-command-logs.zip`.

| Проверка | Чистая база | После исправления |
|---|---|---|
| Server restore | exit 0 | exit 0 |
| Server Release build | exit 0, 0 предупреждений, 0 ошибок | exit 0, 0 предупреждений, 0 ошибок |
| AccountStore и перезапуск | exit 1, 0 passed / 1 failed / 0 skipped | exit 0, 2 passed / 0 failed / 0 skipped |
| WorldTicker | exit 1, 0 passed / 1 failed / 0 skipped | exit 0, 1 passed / 0 failed / 0 skipped |
| HTTP-цикл | exit 1, 0 passed / 1 failed / 0 skipped | exit 0, 1 passed / 0 failed / 0 skipped |
| Meridian / Resource Ledger | — | exit 0, 84 passed / 0 failed / 0 skipped |
| Полный Server.Tests | exit 1, 137 passed / 3 failed / 0 skipped | exit 0, 141 passed / 0 failed / 0 skipped |

## Причина и доказательства

В исходном `AccountStore.Eden` успешная операция снимала текущее состояние сразу после применения заказа. Затем метод увеличивал `citizen.Revision` и сохранял персонажа, но отдавал снапшот со старой ревизией. Следующий запрос честно передавал номер из ответа и попадал в проверку устаревшего состояния. Сама проверка правильно отклоняла запрос.

| Сценарий | Фактическое падение на базе |
|---|---|
| `AccountStore_PersistsCitizenAndSharedDistrictAcrossRestart`, строка 118 исходного теста | Покупка разрешения сохраняла ревизию 1. Снимок успешного ответа содержал 0. Первая добыча передавала 0 и получала `state-changed` |
| `WorldTicker_AdvancesWorkshopWithoutPlayerApiRequest`, строка 207 исходного теста | Проверки производства, остатка руды и сплава уже выполнялись успешно. Тест сравнивал ревизию в ответе на покупку разрешения (0) с той же сохранённой ревизией после тика (1). Тик не менял версию сделки |
| `HttpApi_CompletesPermitMiningRefiningAndMarketCycle`, строки 102 и 307 исходного теста | Первый `quarry/extract` отправил `revision=0`. Диагностический прогон с выводом тела ответа показал HTTP 409, `error=state-changed`, `state.revision=1`, `permit=true`, `ore=0`. Это проверка версии персонажа. Проверка цены на этом запросе не выполнялась |

Отдельный исходный HTTP-прогон менял только сообщение тестового Assert для вывода тела ответа. Серверный код оставался исходным. Журнал — `baseline-http-conflict-details.txt`.

## Исправление и дополнительные проверки

- [AccountStore.cs](../../Server/AccountStore.cs#L196) после успешной записи возвращает сохранённую ревизию вместе с уже рассчитанным балансом. Этот баланс фиксируется до очистки временных проекций адаптером. Отклонённая операция сохраняет прежний контракт.
- [Program.cs](../../Server/Program.cs#L388) использует для GET/POST экономики тот же внедряемый `TimeProvider`, что и фоновый ticker. Интеграционный тест фиксирует показание часов, а ticker продолжает выполняться. Причина исходных падений подтверждена отдельно от работы часов.
- [NewEdenEconomyTests.cs](../../Server.Tests/NewEdenEconomyTests.cs#L99) проверяет успешные операции и перезапуск в legacy-режиме и на синтетической мигрированной фикстуре. Проверены выданная и сохранённая ревизии и ненулевой ответ по добыче в обоих режимах. Тест фонового тика проверяет, что ревизия успешной покупки разрешения достигает `initial + 1` и дальше остаётся прежней.
- [NewEdenApiIntegrationTests.cs](../../Server.Tests/NewEdenApiIntegrationTests.cs#L53) проверяет выдачу новой ревизии на каждом успешном заказе. Повтор со старой ревизией даёт `409 state-changed`. Несовпадающая котировка при актуальной ревизии даёт `409 quote-changed`. В каждом случае ответ сохраняет прежний снимок. Затем исходный цикл добычи, переработки и продажи завершается успешно.
- [STATUS](../STATUS.md) и [PROJECT_DEVELOPMENT_STATE](../PROJECT_MANAGEMENT/PROJECT_DEVELOPMENT_STATE.md) обновлены по результатам. [Отчёт №47](RESOURCE_LEDGER_MERIDIAN_VALIDATION_0_1_REPORT.md) сохранён как исторический результат.

## Границы

Ошибок в итоговых тестах не осталось. **NOT VERIFIED** — production migration, резервное копирование и восстановление реальных сохранений. Проверка Ledger использовала синтетическое сохранение с уже существующим механизмом тестовой миграции. Производство «Керна» остаётся BLOCKED. Игровые цены, запасы, расписания и маршруты Meridian сохранились. Unity/Android вне этапа. Pull request, merge и ручные запуски GitHub Actions отсутствуют.
