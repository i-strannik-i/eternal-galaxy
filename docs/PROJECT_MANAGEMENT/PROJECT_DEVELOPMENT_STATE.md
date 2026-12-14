# PROJECT DEVELOPMENT STATE — ETERNAL GALAXY

- Обновлено 14 декабря 2026 года.
- Рабочая ветка `test/resource-ledger-meridian-logistics-validation-0-1`.
- Исходная ветка `feature/resource-ledger-meridian-logistics-write-path-0-1`, SHA `3e535e6963ae7e64b0fc6fb0fb0add257b87c766`.
- Проверенный код `f8e795b9ecdd03105e30d2e0b86174e1673e1253`.

## Активная задача

Локальная проверка Meridian cargo workflow по [Issue #47](https://github.com/i-strannik-i/eternal-galaxy/issues/47) завершена. Release-сборка прошла. Точечные тесты Meridian/Resource Ledger прошли. Общая серверная приёмка остаётся NOT VERIFIED.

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
| Release build / Server.Tests | Release VERIFIED / полный набор NOT VERIFIED | 84/84 Meridian и Ledger. Полный набор 137 passed, 3 failed, 0 skipped. |
| Backup/restore + runtime migration | NOT DONE | Отдельный обязательный gate перед активацией migration. |
| Unity / Android | DEFERRED | Unity — последний этап после серверной приёмки. |
| Производство «Керна» | BLOCKED | Не разблокировать до прохождения серверных тестов и безопасной миграции. |

## Последние изменения

- Подтверждён цикл outbound/inbound с записью, перезапуском и сохранением количества ресурса.
- Повтор запроса резерва возвращает существующую партию. Повторный или более старый тик не продвигает Meridian cargo.
- Проверены оба terminal capacity wait, откат detached commit, запрет регресса, миграция складов и активных партий.

[Отчёт Release-проверки и точные ошибки](../reports/RESOURCE_LEDGER_MERIDIAN_VALIDATION_0_1_REPORT.md).

## Следующий шаг

Проверить три исходных падения economy/HTTP и повторить полный Release-набор. Отдельно пройти backup/restore и runtime migration на контролируемых копиях сохранений перед решением об активации.

## Ограничения

- Не менять `main` или integration; не создавать PR/merge без отдельного разрешения.
- Не включать migration hook и не мигрировать пользовательские сохранения.
- Не запускать GitHub Actions вручную.
- Не менять утверждённый маршрут и существующие LOAD/UNLOAD semantics.
- Не придумывать цены, запасы, координаты, вместимости или длительности рейсов.
- Не заявлять VERIFIED без реального результата сборки/тестов.
