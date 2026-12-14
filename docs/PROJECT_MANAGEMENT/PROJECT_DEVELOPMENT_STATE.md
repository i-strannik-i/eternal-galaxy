# PROJECT DEVELOPMENT STATE — ETERNAL GALAXY

- Обновлено 14 декабря 2026 года.
- Рабочая ветка `test/resource-ledger-backup-restore-migration-gate-0-1`.
- Базовый roadmap-sync SHA `967c3f987275cd0daa60396ec592717bd6e4547f`.
- Проверенный код `370fd9b875088b2482e7befaaa508ceac1e89459`.

## Активная задача

[Issue #49](https://github.com/i-strannik-i/eternal-galaxy/issues/49) завершена. Backup, restore, миграция и rollback VERIFIED на синтетических копиях. Runtime guard VERIFIED обычным запуском хоста в среде Production. Production migration остаётся DISABLED.

## Состояние этапов

| Участок | Статус | Примечание |
|---|---|---|
| Quarry production → Ledger buffer | SOURCE IMPLEMENTED / NOT VERIFIED | Идемпотентный credit в `NEW_EDEN_QUARRY_BUFFER`. |
| Buffer → New Eden cargo batch | SOURCE IMPLEMENTED / NOT VERIFIED | Резервирование и баланс партии. |
| New Eden dispatch / carrier / transit / workshop receipt | SOURCE IMPLEMENTED / NOT VERIFIED | Переходы между адресами, приёмка и частичная передача во вход мастерской. |
| Workshop → Meridian outbound | VERIFIED локальным тестом AccountStore | Списание склада мастерской, баланс shipment персонажа, переходы по существующим route legs. |
| Meridian → New Eden inbound | VERIFIED локальным тестом AccountStore | Списание склада станции, баланс shipment, обратный маршрут и приёмка на склад мастерской. |
| Meridian NPC LOAD / UNLOAD | VERIFIED локально | Существующие work orders сохранены; Ledger commit привязан к фактическому завершению операции. |
| Capacity wait | VERIFIED для обоих направлений на тестовых данных | Груз остаётся на терминальном узле Ledger до доступности вместимости. |
| Migration preflight/apply | VERIFIED на тестовых данных | Включает Meridian warehouse и активные shipments; миграция всё ещё выключена. |
| Release build / Server.Tests | VERIFIED локально | 168 passed, 0 failed, 0 skipped. Meridian / Resource Ledger — 111 из 111, в том числе 27 новых тестов. |
| Backup/restore + runtime migration | VERIFIED на синтетических копиях | Backup SHA-256, восстановление в новый файл, миграция и rollback проверены. Миграция при startup выключена. |
| Unity / Android | DEFERRED | Unity — последний этап после серверной приёмки. |
| Производство «Керна» | BLOCKED | Не разблокировать до прохождения серверных тестов и безопасной миграции. |

## Последние изменения

- Подтверждён цикл outbound/inbound с записью, перезапуском и сохранением количества ресурса.
- Повтор запроса резерва возвращает существующую партию. Повторный или более старый тик не продвигает Meridian cargo.
- Проверены оба terminal capacity wait, откат detached commit, запрет регресса, миграция складов и активных партий.

Проверены устаревшая ревизия, изменившаяся котировка и сохранение ответа после перезапуска в legacy-режиме и на мигрированной фикстуре. [Отчёт Issue #48](../reports/NEW_EDEN_ECONOMY_SERVER_REGRESSIONS_0_1_REPORT.md) · [Предыдущая проверка Meridian](../reports/RESOURCE_LEDGER_MERIDIAN_VALIDATION_0_1_REPORT.md).

## Следующий шаг

Отдельно согласовать протокол остановки записи, независимого хранения backup и восстановления перед любым решением об активации. [Отчёт Issue #49](../reports/RESOURCE_LEDGER_BACKUP_RESTORE_MIGRATION_GATE_0_1_REPORT.md).

## Ограничения

- Не менять `main` или integration; не создавать PR/merge без отдельного разрешения.
- Не включать migration hook и не мигрировать пользовательские сохранения.
- Не запускать GitHub Actions вручную.
- Не менять утверждённый маршрут и существующие LOAD/UNLOAD semantics.
- Не придумывать цены, запасы, координаты, вместимости или длительности рейсов.
- Не заявлять VERIFIED без реального результата сборки/тестов.
