# Stage 00 — Базовый срез Alpha RC

**Статус — PASS для инвентаризации, Alpha RC остаётся открытой.** Срез 16.12.2026. Исходный SHA ветки №60 `d5d53603e71ac6152b71306b81bb6084d58e205b`. Код кандидатной сборки в основании `72ad7b71da2bf45a42a9c1ecfc850f38ff53881d`. Отчёт и доказательства привязаны к коммиту, которым эта страница добавлена в рабочую ветку.

| Срез | SHA и роль |
| --- | --- |
| `main` | `f8669af1fd81ae91f4a0236c918a31b2ae2f5480`, текущая основная ветка |
| `integration/eternal-galaxy-unified-review` | `11f31edb706f27e01f460fdd9008d75b41007b4d` на GitHub; локальный checkout указывает на `72b21da` |
| [PR #55](https://github.com/i-strannik-i/eternal-galaxy/pull/55) | Draft, кандидат `72ad7b7` входит в основание №60; поставка не принята |
| [PR #57](https://github.com/i-strannik-i/eternal-galaxy/pull/57) | Draft, отдельная проверка TRANSPORTER; линия `c11c60a` отличается от №60 по трём файлам серверного каталога/заказов. Включение нужных исправлений требует адресной сверки |
| [PR #59](https://github.com/i-strannik-i/eternal-galaxy/pull/59) | Draft, клиент `c11c60a24e282020ab08d6f036ab1c3d586523cb`; отчёт `7937d8f` уже в основании №60. Коммит клиента отсутствует в истории №60 |
| [Issue #52](https://github.com/i-strannik-i/eternal-galaxy/issues/52) | Открыт; ветка серверной приёмки `6f481e8` |
| [Issue #51](https://github.com/i-strannik-i/eternal-galaxy/issues/51) | Открыт; есть код промышленности `7946a17`, производственная конфигурация требует утверждения |
| [Issue #58](https://github.com/i-strannik-i/eternal-galaxy/issues/58) | Открыт; карта задачи `d13ff7b`, клиентский результат в Draft #59 |

Полный список открытых Issues/PR сохранён в [снимке GitHub](evidence/stage-00/github-open.json), refs и локальные checkouts — в [выводе Git](evidence/stage-00/git-inventory.txt).

| Подсистема | Код и автоматическая проверка | Фактическое свидетельство | Статус и следующий шаг |
| --- | --- | --- | --- |
| Гелиос и UTC | `HeliosSystemEphemeris.cs`, `NewEdenWorldTicker`, `HeliosSystemEphemerisTests.cs` | Исторические API/Unity-прогоны в [станционном отчёте](../HELIOS_MERIDIAN_COMPLETION_0_1_REPORT.md) | PARTIAL для №60. Stage 01 повторяет серверный gate на собственном SHA |
| Причалы и EGO | `MeridianDocking.cs`, `MeridianDockingTests.cs`, `PlanetStart.Survey.cs` | Кадр EGO у подхода без кнопки, хотя API принимал заявку на предыдущем прогоне | PARTIAL. Stage 01 — точный DTO, очереди, стыковка и отдельный клиентский прогон |
| Производство | `AccountStore.NewEdenIndustry.cs`, `NewEdenIndustryTests.cs`; конечные запасы и сборка через Ledger на синтетической конфигурации | Промышленная площадка и геология для игровой эксплуатации не утверждены | PARTIAL. Stage 02 — подтвердить 14 месторождений и конфигурацию, продолжать тесты на изолированной среде |
| Логистика | `AccountStore.MeridianTypedCargo.cs` и `NewEdenLogisticsTests.cs` | Кадры показывают демонстрационный контейнер на стартовом «Керне» | PARTIAL. Stage 03 зависит от реально произведённого борта и партии Ledger |
| Растительность и навигация | В PR #59 есть локальные LOD, потоковая растительность, карта и журнал | Просмотрены кадры Гелиоса, квитанции и площадки Академии | PARTIAL. Stage 04 — перенос проверенных изменений, совпадающие ракурсы и измерения на Android |
| Единый Android RC | 0.2.20 (23), Unity 6000.0.77f1 на нескольких клиентских SHA | Сетевые вход и перевозка в BlueStacks 4; площадка Академии осмотрена в Unity | PARTIAL. Stage 05 зависит от серверных gate, единого набора SHA и физического ARM64 |
| Мультиплеер и эксплуатация | Есть presence, восстанавливаемое серверное хранилище и тесты Ledger | Предыдущий HTTP-прогон с двумя токенами подтверждал счётчик присутствия | NOT TESTED для синхронизации двух игровых клиентов и эксплуатационного цикла на RC. Stage 06 |
| Решение о запуске | Критический маршрут зависит от остальных этапов | Комплект доказательств неполон | Stage 07, текущая рекомендация NO-GO |

## Просмотренные исходные кадры

Источники и контрольные суммы APK приведены в [отчёте BlueStacks](../BLUESTACKS_WORLD_ACCEPTANCE_2026-12-16.md). Кадры перенесены без изменения.

![Реестр у «Меридиана» без кнопки запроса](evidence/stage-00/10-docking-action-missing.jpg)

BlueStacks App Player 4, Android 11, 1634×934. Клиент `e26baeaddaad402088b37c0c2ac1476cb5f3356d`, сервер `c3cd8576675dba553135745b9ccbc84c067e812a`.

![Возвращение фокуса к грузовому «Керну»](evidence/stage-00/24-helios-refocus.jpg)

BlueStacks 4, 1634×934. Клиент `b34a49566e1fcdcb3be1253e0161c19f099f1651`, тот же тестовый сервер.

![Контейнер вернулся в Лиорен](evidence/stage-00/28-freight-receipt-lioren.jpg)

BlueStacks 4, 1634×934. Клиент `3df866ee4d866804c85a1498aebf9833cc70a92f`. Квитанция подтверждает результат демонстрационного рейса.

![«Керн» на свободной от деревьев площадке Академии](evidence/stage-00/29-unity-academy-kern.jpg)

Unity 6000.0.77f1 Play Mode, 1440×810, клиент `c11c60a24e282020ab08d6f036ab1c3d586523cb`.

## Выполнение

На Windows 11 прочитаны ROADMAP, PROJECT_DEVELOPMENT_STATE, карта №60, станционный и BlueStacks-отчёты; использованы `git worktree list`, `git ls-remote --heads origin`, `git log`, `git rev-list --left-right --count`, `git diff`, GitHub Issue/PR API и просмотр исходных JPEG. Тесты этапа 00 — сверка ссылок, SHA и 4 кадров. Отдельная Release-проверка относится к Stage 01. Workflow-файлов на базовом SHA нет, Actions не запускались. Изменены этот отчёт, снимки в `evidence/stage-00`, task map и сводка состояния.
