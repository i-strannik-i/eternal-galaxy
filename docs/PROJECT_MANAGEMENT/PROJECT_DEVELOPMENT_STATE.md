# PROJECT DEVELOPMENT STATE — ETERNAL GALAXY

- Обновлено 14 декабря 2026 года.
- Рабочая ветка `fix/new-eden-economy-server-regressions-0-1`.
- Исходная ветка `test/resource-ledger-meridian-logistics-validation-0-1`, SHA `b020071706ae267db824b9e10ded455ae5282bd2`.
- Проверенный код `f8727aea751d2944d4be4a2db09b7979d4cf5b63`.

## Активная задача

[Issue #48](https://github.com/i-strannik-i/eternal-galaxy/issues/48) завершена. Успешный ответ экономики возвращает сохранённую ревизию заказа. Release-сборка и полный Server.Tests VERIFIED локально.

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
| Release build / Server.Tests | VERIFIED локально | 141 passed, 0 failed, 0 skipped. Отдельно Meridian / Resource Ledger — 84 из 84. |
| Backup/restore + runtime migration | NOT DONE | Отдельный обязательный gate перед активацией migration. |
| Unity / Android | DEFERRED | Unity — последний этап после серверной приёмки. |
| Производство «Керна» | BLOCKED | Не разблокировать до прохождения серверных тестов и безопасной миграции. |

## Последние изменения

- Подтверждён цикл outbound/inbound с записью, перезапуском и сохранением количества ресурса.
- Повтор запроса резерва возвращает существующую партию. Повторный или более старый тик не продвигает Meridian cargo.
- Проверены оба terminal capacity wait, откат detached commit, запрет регресса, миграция складов и активных партий.

Проверены устаревшая ревизия, изменившаяся котировка и сохранение ответа после перезапуска в legacy-режиме и на мигрированной фикстуре. [Отчёт Issue #48](../reports/NEW_EDEN_ECONOMY_SERVER_REGRESSIONS_0_1_REPORT.md) · [Предыдущая проверка Meridian](../reports/RESOURCE_LEDGER_MERIDIAN_VALIDATION_0_1_REPORT.md).

## Следующий шаг

Пройти backup/restore и runtime migration на контролируемых копиях сохранений перед решением об активации.

## Ограничения

- Не менять `main` или integration; не создавать PR/merge без отдельного разрешения.
- Не включать migration hook и не мигрировать пользовательские сохранения.
- Не запускать GitHub Actions вручную.
- Не менять утверждённый маршрут и существующие LOAD/UNLOAD semantics.
- Не придумывать цены, запасы, координаты, вместимости или длительности рейсов.
- Не заявлять VERIFIED без реального результата сборки/тестов.
