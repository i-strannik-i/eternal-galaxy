# PROJECT DEVELOPMENT STATE — ETERNAL GALAXY

- Обновлено 14 декабря 2026 года.
- Рабочая ветка `feature/new-eden-kern-planetary-bootstrap-0-1`.
- База: `feature/ship-production-blueprint-market-0-1` · `fcbbf89dd9c2ecdd1cfee0d858e66948e1c156e8`.
- Изменения этого этапа — документационный аудит и расчёт; код не менялся.

## Активная задача

[Issue #50](https://github.com/i-strannik-i/eternal-galaxy/issues/50) завершена: серверный lifecycle заказа и регистрация «Керна» проверены на синтетическом Ledger. Новый активный этап — [Issue #51](https://github.com/i-strannik-i/eternal-galaxy/issues/51): реальная типизированная добыча, переработка и изготовление компонентов на Новой Эдем. Аудит выявил, что текущий тест напрямую зачисляет готовые `COMP_*`, а планетарный runtime пока не производит их из местного сырья. Production migration остаётся DISABLED. [Отчёт Issue #50](../reports/ISSUE_50_SHIP_PRODUCTION_AND_BLUEPRINT_MARKET_REPORT.md) · [аудит Issue #51](../reports/ISSUE_51_KERN_PLANETARY_BOOTSTRAP_AUDIT_REPORT.md).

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
| Release build / Server.Tests | VERIFIED локально | 187 passed, 0 failed, 0 skipped. Целевая выборка Meridian / Resource Ledger / Ship Production — 130 из 130. |
| Backup/restore + runtime migration | VERIFIED на синтетических копиях | Backup SHA-256, восстановление в новый файл, миграция и rollback проверены. Миграция при startup выключена. |
| Unity / Android | DEFERRED | Unity — последний этап после серверной приёмки. |
| Рынок чертежей и производство | SOURCE IMPLEMENTED / TESTS VERIFIED | Issue #50 закрыла lifecycle заказа и регистрацию корабля на синтетических готовых `COMP_*`. Реальная типизированная добыча, processing runtime, component manufacturing и эксплуатационная конфигурация Новой Эдем остаются открытыми (Issue #51). |
| HTTP API и рабочий тик | RUNTIME VERIFIED локально | Production TestServer, синтетическое состояние, авторизация, просмотр, принятие заказа, фоновый переход в очередь и возобновление «Керна» после пересоздания хоста. |

## Последние изменения

- Добавлены серверные команды рынка чертежей, транзакции верфи и привязка BuildOrder к записи существующего реестра. Повторы и конкурентные запросы проверены локально.
- Подтверждён цикл outbound/inbound с записью, перезапуском и сохранением количества ресурса.
- Повтор запроса резерва возвращает существующую партию. Повторный или более старый тик не продвигает Meridian cargo.
- Проверены оба terminal capacity wait, откат detached commit, запрет регресса, миграция складов и активных партий.

Проверены устаревшая ревизия, изменившаяся котировка и сохранение ответа после перезапуска в legacy-режиме и на мигрированной фикстуре. [Отчёт Issue #48](../reports/NEW_EDEN_ECONOMY_SERVER_REGRESSIONS_0_1_REPORT.md) · [Предыдущая проверка Meridian](../reports/RESOURCE_LEDGER_MERIDIAN_VALIDATION_0_1_REPORT.md).

## Следующий шаг

Issue #51: географически закрепить 14 необходимых типизированных руд Новой Эдем; реализовать добычу с конечными запасами, переработку, сплавы и 16 компонентных рецептов; затем настроить площадку `NEW_EDEN`. Для одного «Керна» расчётный минимум — 1 660 PU сырья, 86 EA выпуска компонентных мастерских (76 EA в финальном корабельном BOM), после чего использовать существующий production order. Не начинать доставку с «Меридиана» до появления первого корабля. [Спецификация bootstrap](../02_GAMEPLAY/KERN_PLANETARY_BOOTSTRAP_0_1.md) · [Отчёт Issue #51](../reports/ISSUE_51_KERN_PLANETARY_BOOTSTRAP_AUDIT_REPORT.md).

## Ограничения

- Не менять `main` или integration; не создавать PR/merge без отдельного разрешения.
- Не включать migration hook и не мигрировать пользовательские сохранения.
- Не запускать GitHub Actions вручную.
- Не менять утверждённый маршрут и существующие LOAD/UNLOAD semantics.
- Не придумывать цены, запасы, координаты, вместимости или длительности рейсов.
- Не заявлять VERIFIED без реального результата сборки/тестов.
