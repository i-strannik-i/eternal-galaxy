# PROJECT DEVELOPMENT STATE — ETERNAL GALAXY

- Обновлено 14 декабря 2026 года.
- Рабочая документационная ветка аудита: audit/full-project-reconciliation-0-1.
- База согласования: feature/new-eden-kern-planetary-bootstrap-0-1 · 09417c1e81e9aebdc2127c7bbbd827b2dce9a3de.
- Последняя серверная база производства: feature/ship-production-blueprint-market-0-1 · fcbbf89dd9c2ecdd1cfee0d858e66948e1c156e8.
- Этот этап меняет только документы; код и Unity не менялись.

## Активная задача и критический путь

Issue #50 — серверный lifecycle расходуемых чертежей и заказов корабельного производства — завершена и закрыта после Release-проверки. Issue #51 остаётся открытой: типизированная геология, добыча, переработка и изготовление компонентов Новой Эдем ещё не реализованы.

По последнему решению EG-022 следующий критический путь начинается с проверки существующих орбитальных данных Helios/Triad и доведения Meridian до рабочего конфигурируемого состояния. После этого выполняется Issue #51 и производится первый «Керн» на планете. Никакие грузы не планируются к доставке с Meridian на New Eden до появления этого корабля.

[Полный аудит и согласование](../reports/FULL_PROJECT_AUDIT_AND_RECONCILIATION_2026-12-14.md) · [Issue #50 report](../reports/ISSUE_50_SHIP_PRODUCTION_AND_BLUEPRINT_MARKET_REPORT.md) · [Issue #51 audit](../reports/ISSUE_51_KERN_PLANETARY_BOOTSTRAP_AUDIT_REPORT.md).

## Состояние этапов

| Участок | Статус | Примечание |
|---|---|---|
| Quarry production → Ledger buffer | SOURCE IMPLEMENTED / NOT VERIFIED | Идемпотентный credit в NEW_EDEN_QUARRY_BUFFER; это legacy Ore, не конечные типизированные залежи. |
| New Eden legacy cargo batches / workshop receipt | SOURCE IMPLEMENTED / NOT VERIFIED | Существующие legacy-переходы не являются типизированной геологией. |
| Workshop ↔ Meridian outbound/inbound | TESTS VERIFIED LOCALLY | Текущий cargo workflow и route legs работают на тестовых данных; ресурс остаётся legacy ORE. |
| Meridian NPC LOAD / UNLOAD | TESTS VERIFIED LOCALLY | Существующие work orders и Ledger commit привязаны к завершению операции. |
| Resource Ledger / migration gate | TESTS VERIFIED LOCALLY | Backup/restore, preflight/apply и rollback проверены на синтетических копиях; production migration DISABLED. |
| Resource Ledger typed validation | GAP FOR ISSUE #51 | Quantity/Reserved хранятся как decimal; ValidateInvariants не запрещает дробные значения, а глобального ItemId → Category → Unit registry нет. Shipyard проверяет определения локально; typed mining/processing обязаны получить строгую целочисленную и каталожную валидацию. |
| Release build / Server.Tests | VERIFIED LOCALLY at fcbbf89 | 187 passed, 0 failed, 0 skipped; целевая выборка Meridian / Resource Ledger / Ship Production — 130/130. Результат из Issue #50 report, не повторялся в этом аудите. |
| Ship blueprints / ship production | SOURCE IMPLEMENTED / TESTS VERIFIED | 13 каталоговых записей: 12 Meridian-вариантов + Kern на New Eden. Верфь принимает готовые компоненты EA; добыча/переработка/компонентные мастерские не входят в Issue #50. |
| Meridian docking/NPC/EGO/navigation | SOURCE IMPLEMENTED / TESTS VERIFIED LOCALLY | Логическая серверная модель; пустая production-конфигурация не создаёт причалы/ёмкость. Live-host и Unity не подтверждены. |
| Meridian visual station | BLOCKOUT ONLY / UNITY NOT VERIFIED | Отдельная ветка; законченная модель и физическое перемещение кораблей не приняты. |
| Helios/Triad orbital model | DESIGN DATA / PENDING VALIDATION | v4 файлы есть в Library, отсутствуют в Git; Selena-II/Aegis имеют численные расхождения. TriadSystemController неверно рассчитывает периоды барицентрических пар A/B и AB/C и не готов к интеграции. |
| New Eden typed deposits | NOT IMPLEMENTED | Нет утверждённых геологических координат/запасов для 14 руд Kern. |
| Typed mining / processing / alloys / component workshops | NOT IMPLEMENTED | Следующая планетарная промышленная задача Issue #51 после системно-станционного gate. |
| New Eden shipyard live configuration | NOT CONFIGURED | Тестовые адреса не являются production-конфигурацией. |
| Typed cargo PU/GU/EA ↔ m³ | NOT SPECIFIED | Не менять существующие route legs/LOAD/UNLOAD; требуется явный контракт объёмов. |
| Unity / Android | DEFERRED | Финальная интеграция после серверной приёмки соответствующих систем. |

## Следующий шаг

1. Согласовать численные данные существующей Helios/Triad v4: прежде всего Селена-II (34,44 суток или 409 898 км) и единицу времени; исправить ошибочную запись Aegis Hill radius в Markdown.
2. Включить v4 исходники в Git отдельным версионированным этапом и не импортировать текущий controller без исправления перечисленных в аудите дефектов.
3. Согласовать орбиту Meridian (в паспорте Helios она пока открыта), затем завершить конфигурацию и acceptance станции на свежем сервере: berth manifest, складская ёмкость, NPC fleet, route edges, docking/restart/LOAD/UNLOAD/EGO overview.
4. После server-side system/station acceptance выполнить Issue #51: геология → добыча → переработка → компоненты → настройка планетарной верфи → первый реальный «Керн».
5. После появления «Керна» подключить его рейс на Meridian и типизированную грузовую логистику.
6. Unity-визуализация станции, кораблей, физического движения и EGO UI — последний этап после серверной приёмки всех этих контуров.

## Ограничения

- Не менять main или integration; не создавать PR/merge без отдельного разрешения.
- Не включать migration hook и не мигрировать пользовательские сохранения.
- Не запускать GitHub Actions вручную.
- Не менять утверждённый маршрут и существующие LOAD/UNLOAD semantics.
- Не придумывать цены, запасы, координаты, вместимости, конверсии или длительности рейсов.
- Не заявлять VERIFIED без реального результата сборки/тестов.
