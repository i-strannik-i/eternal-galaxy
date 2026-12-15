# PROJECT DEVELOPMENT STATE — ETERNAL GALAXY

- Обновлено 14 декабря 2026 года.
- Рабочая ветка `feature/ship-production-blueprint-market-0-1`.
- Базовый SHA `b7e41b7605cc2f24ade7592fffa190c1d6025c14`.
- Проверенный снимок `ae4043049deb4300408535e230655abfb1d4dd28`.

## Активная задача

Серверная реализация [Issue #50](https://github.com/i-strannik-i/eternal-galaxy/issues/50) и локальная Release-приёмка завершены. Production migration остаётся DISABLED. [Подробный отчёт](../reports/ISSUE_50_SHIP_PRODUCTION_AND_BLUEPRINT_MARKET_REPORT.md).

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
| Рынок чертежей и производство | SOURCE IMPLEMENTED / TESTS VERIFIED | Сквозная сборка «Керна» на Новой Эдем и `TRANSPORTER_GENERAL` на «Меридиане». Эксплуатационная конфигурация и типизированное снабжение открыты. |
| HTTP API и рабочий тик | RUNTIME VERIFIED локально | Production TestServer, синтетическое состояние, авторизация, просмотр, принятие заказа, фоновый переход в очередь и возобновление «Керна» после пересоздания хоста. |

## Последние изменения

- Добавлены серверные команды рынка чертежей, транзакции верфи и привязка BuildOrder к записи существующего реестра. Повторы и конкурентные запросы проверены локально.
- Подтверждён цикл outbound/inbound с записью, перезапуском и сохранением количества ресурса.
- Повтор запроса резерва возвращает существующую партию. Повторный или более старый тик не продвигает Meridian cargo.
- Проверены оба terminal capacity wait, откат detached commit, запрет регресса, миграция складов и активных партий.

Проверены устаревшая ревизия, изменившаяся котировка и сохранение ответа после перезапуска в legacy-режиме и на мигрированной фикстуре. [Отчёт Issue #48](../reports/NEW_EDEN_ECONOMY_SERVER_REGRESSIONS_0_1_REPORT.md) · [Предыдущая проверка Meridian](../reports/RESOURCE_LEDGER_MERIDIAN_VALIDATION_0_1_REPORT.md).

## Следующий шаг

Согласовать складские адреса, выдачу, оборудование, смены, цены и пополнение для изолированного окружения. Для типизированного снабжения зафиксировать свойства партий, сопоставление PU/GU/EA и м³ и допуски грузовых операций. [Ограничения Issue #50](../reports/ISSUE_50_SHIP_PRODUCTION_AND_BLUEPRINT_MARKET_REPORT.md).

## Ограничения

- Не менять `main` или integration; не создавать PR/merge без отдельного разрешения.
- Не включать migration hook и не мигрировать пользовательские сохранения.
- Не запускать GitHub Actions вручную.
- Не менять утверждённый маршрут и существующие LOAD/UNLOAD semantics.
- Не придумывать цены, запасы, координаты, вместимости или длительности рейсов.
- Не заявлять VERIFIED без реального результата сборки/тестов.


## Ship modules and fitting 0.1 · исходная реализация

- Исходная feature-ветка: `feature/ship-modules-fitting-production-0-1`.
- Base branch: `feature/ship-production-blueprint-market-0-1`, base SHA: `fcbbf89dd9c2ecdd1cfee0d858e66948e1c156e8`.
- Added runtime catalogs for 34 module/apparatus items, 19 component blueprints and 34 module blueprints (53 total). The 16 pre-existing component recipes are referenced from the existing ship BOM catalog; three new typed component recipes were added.
- Added component/module manufacturing orders, shared blueprint-market acceptance, Ledger reservation/consumption and output credit.
- Added fitting profiles for all 18 canonical classes, install/remove operations and hangar load/unload with HCU checks.
- Added tests in `Server.Tests/ShipModuleFittingProductionTests.cs` for catalog coverage, module production, pre-start cancellation, blueprint market transfer, fitting conservation and hangar capacity. Report: `docs/reports/SHIP_MODULES_FITTING_AND_PRODUCTION_0_1_REPORT.md`.
- Результаты серверной проверки последующей ветки приведены в разделе 0.2 ниже.
- Production migration remains DISABLED. No GitHub Actions, Unity, PR, merge, main or integration changes.

## Module production output recovery 0.1 · исходное исправление

- Исходная ветка исправления: `fix/module-production-output-recovery-0-1`.
- Base: `feature/ship-modules-fitting-production-0-1` at `322947bf040dc604a7b6ff48de3511acd2ec7ae8`.
- Финальная ошибка Ledger CREDIT больше не переводит завершённый заказ в терминальный `FAILED`: заказ сохраняется как `OUTPUT_PENDING` и повторяет только выдачу результата.
- Входные материалы и расходуемый чертёж уже потреблены один раз; retry не возвращается к старту производства. Повторный CREDIT использует тот же детерминированный RequestId.
- Добавлен регрессионный тест конфликта категории, устранения конфликта, повторной выдачи, сохранности входов и отсутствия дубликата. Всего в целевом тестовом файле теперь 10 тестов.
- Исходный отчёт 0.1 зафиксировал статическую проверку. Результаты сборки и тестов 0.2 приведены ниже.
- Production migration остаётся DISABLED. Unity, PR, merge, `main` и `integration` не затронуты.
- Отчёт: [MODULE_PRODUCTION_OUTPUT_RECOVERY_0_1_REPORT.md](../reports/MODULE_PRODUCTION_OUTPUT_RECOVERY_0_1_REPORT.md).

## Производство модулей и fitting 0.2 · VERIFIED локально

- Ветка `codex/module-production-output-recovery-validation-0-2`. Проверенный серверный SHA `dc8d7f21d176eb52b3a0dd9ff3941e9925e51c72`.
- Восстановлены сборка, выпуск после паузы и повторный CREDIT из `OUTPUT_PENDING` и прежнего `FAILED` с подтверждённой завершённой работой. Исправлены проверки площадки, допуска и соответствия чертежа заказу.
- Windows / .NET SDK 10.0.404: 38/38 целевых, 206/206 полный Debug, Release build без предупреждений и ошибок, 206/206 полный Release после сборки. Production migration выключена. Серверные тесты использовали синтетические сохранения.
- Для игрового запуска предстоит проверить согласованную конфигурацию площадки и снабжения на тестовом окружении. [Release-проверка](../reports/MODULE_PRODUCTION_RELEASE_VALIDATION_0_2_REPORT.md) · [исправления](../reports/MODULE_PRODUCTION_FIXES_0_2_REPORT.md).
