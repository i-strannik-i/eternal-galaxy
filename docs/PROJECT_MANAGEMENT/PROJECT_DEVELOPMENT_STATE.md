# PROJECT DEVELOPMENT STATE — ETERNAL GALAXY

**Обновлено:** 14 декабря 2026 года  
**Рабочая ветка:** `feature/resource-ledger-meridian-logistics-write-path-0-1`  
**Исходная ветка:** `feature/resource-ledger-logistics-write-path-0-1`  
**Кодовый HEAD до обновления документации:** `2bfaad04faf524bc1e359f71d8e61a512a2ea96d`

## Активная задача

Подключить существующий Meridian cargo workflow к общему Resource Ledger, сохраняя утверждённый маршрут, NPC LOAD/UNLOAD work orders и обратную доставку. Не перепроектировать систему Гелиос и не придумывать новые логистические узлы, физические параметры или вместимости.

## Состояние этапов

| Участок | Статус | Примечание |
|---|---|---|
| Quarry production → Ledger buffer | SOURCE IMPLEMENTED / NOT VERIFIED | Идемпотентный credit в `NEW_EDEN_QUARRY_BUFFER`. |
| Buffer → New Eden cargo batch | SOURCE IMPLEMENTED / NOT VERIFIED | Резервирование и баланс партии. |
| New Eden dispatch / carrier / transit / workshop receipt | SOURCE IMPLEMENTED / NOT VERIFIED | Переходы между адресами, приёмка и частичная передача во вход мастерской. |
| Workshop → Meridian outbound | SOURCE IMPLEMENTED / NOT VERIFIED | Списание склада мастерской, баланс shipment персонажа, переходы по существующим route legs. |
| Meridian → New Eden inbound | SOURCE IMPLEMENTED / NOT VERIFIED | Списание склада станции, баланс shipment, обратный маршрут и приёмка на склад мастерской. |
| Meridian NPC LOAD / UNLOAD | SOURCE INTEGRATED / NOT VERIFIED | Существующие work orders сохранены; Ledger commit привязан к фактическому завершению операции. |
| Capacity wait | SOURCE IMPLEMENTED / NOT VERIFIED | Груз остаётся на терминальном узле Ledger до доступности вместимости. |
| Migration preflight/apply | SOURCE UPDATED / NOT VERIFIED | Включает Meridian warehouse и активные shipments; миграция всё ещё выключена. |
| Release build / Server.Tests | NOT VERIFIED | Передано в отдельное задание Codex; GitHub Actions вручную не запускать. |
| Backup/restore + runtime migration | NOT DONE | Отдельный обязательный gate перед активацией migration. |
| Unity / Android | DEFERRED | Unity — последний этап после серверной приёмки. |
| Производство «Керна» | BLOCKED | Не разблокировать до прохождения серверных тестов и безопасной миграции. |

## Последние изменения

- `Server/MeridianOperations.cs`: признак `LedgerManaged` у shipment.
- `Server/ResourceLedgerLegacyAdapter.cs`: проекции Meridian warehouse; атомарные commits reservation/delivery; transfers по outbound/inbound route legs; идемпотентность и запрет регресса.
- `Server/ResourceLedgerMigration.cs`: migration balances для station warehouse и активных Meridian shipments; delivered shipments повторно не начисляются.
- `Server/AccountStore.cs`: интеграция reserve API, overview/read projections и world tick с Ledger под существующим lock.
- `Server.Tests/ResourceLedgerLegacyAdapterTests.cs`: четыре теста миграции, полного маршрута, capacity wait и регресса.

## Следующий шаг

Codex должен выполнить чистую .NET 10 Release-сборку Server и полный набор Server.Tests по [Issue #47](https://github.com/i-strannik-i/eternal-galaxy/issues/47) на ветке `test/resource-ledger-meridian-logistics-validation-0-1`, созданной от кодового HEAD `2bfaad04faf524bc1e359f71d8e61a512a2ea96d`. Исправлять только найденные ошибки в рамках этой логистики. В отчёте указать точные команды, SDK/runtime версии, результаты сборки и тестов, количество passed/failed/skipped, SHA и все ограничения. Не запускать GitHub Actions.

## Ограничения

- Не менять `main` или integration; не создавать PR/merge без отдельного разрешения.
- Не включать migration hook и не мигрировать пользовательские сохранения.
- Не запускать GitHub Actions вручную.
- Не менять утверждённый маршрут и существующие LOAD/UNLOAD semantics.
- Не придумывать цены, запасы, координаты, вместимости или длительности рейсов.
- Не заявлять VERIFIED без реального результата сборки/тестов.
