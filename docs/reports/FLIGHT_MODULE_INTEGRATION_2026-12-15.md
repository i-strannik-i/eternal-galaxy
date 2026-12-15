# ETERNAL GALAXY · интеграционный кандидат Flight Test 0.2.20

**15 декабря 2026 года · Windows x64, .NET SDK 10.0.405, Unity 6000.0.77f1**

Ветка `integration/flight-module-candidate-2026-12-15` объединяет лётную линию и подтверждённую ветку восстановления модульного производства. [Полный аудит](FULL_PROJECT_AUDIT_2026-12-15.md) · [PR #55](https://github.com/i-strannik-i/eternal-galaxy/pull/55)

## Разрешение конфликтов

- Объединение [17ce21b](https://github.com/i-strannik-i/eternal-galaxy/commit/17ce21b3df300e30aad4953d33cfd691fdbb8f5b) связало обе линии общим кандидатом. В пяти серверных файлах уже присутствовала общая логика восстановления выдачи. Сохранена её версия с планетарными производственными площадками, API Новой Эдем и состоянием заказов из лётной ветки.
- В трёх документах сохранены результаты обеих линий. Спецификации модулей, fitting и отчёты серверной проверки теперь находятся в кандидате.
- Контрольное сравнение `Server` и `Server.Tests` с лётным SHA `2031aed` показывает одинаковое содержимое. Повторный прогон проверяет именно объединённое дерево.

## Результаты кандидата

| Проверка | Результат |
| --- | --- |
| Release-сборка и полный `Server.Tests` | 226 прошли, 0 упали, 0 пропущены. Покрыты восстановление выдачи, fitting, планетарная промышленность, Гелиос и станционная логистика. |
| Топология Новой Эдем | DEM и обе маски совпали с контрольными данными. 24/24 unit tests. |
| Unity с локальным сервером кандидата | PASS. Новый профиль на чистом локальном JSON, серверная сессия и счётчик присутствия, обзор Гелиоса и тестовый сценарий перевозок. Локальный хост запущен в Development на loopback. Контрольный запрос подтвердил, что Production отклоняет обычный HTTP-вход. |
| Unity Play Mode офлайн | PASS. Выбор скорости, разгон, пролёт через склон, посадка, выход пилота и повторный взлёт. |
| Windows x64 | Сборка Flight Test 0.2.20 завершилась с кодом 0. Далее валидатор Unity проверил сцены и повторный импорт DEM. |
| Android APK | Подписан Android Debug по схеме v2. Проверены ARM64, package ID, версия 0.2.20 и код 23. SHA-256 `D19E03BCF2A084167C715277D61D58D101B92CAA587365DF805CA14BC64C6B1A`. |
| BlueStacks | Попытка обновить через ADB вернула `Connect error for write: closed`. В эмуляторе на момент проверки оставалась 0.2.19. |

## GitHub Actions

[Сборочный коммит 2a3dd86](https://github.com/i-strannik-i/eternal-galaxy/commit/2a3dd86ad43febaa92218481e5cf41fd9f114fa3) подключает проверки кандидата по его ветке. У отдельной Android-сборки проверяются package ID `com.eternalgalaxy.neweden.flighttest`, версия 0.2.20, код 23, ARM64 и подпись. Артефакт комплектуется SHA-256. Сборку исторического офлайн-пакета этот workflow не подменяет. [Инструкция GameCI для buildMethod](https://game.ci/docs/github/builder/#buildmethod) · [Фильтры веток в GitHub Actions](https://docs.github.com/en/actions/reference/workflows-and-actions/workflow-syntax#onpushbranchestagsbranches-ignoretags-ignore)

GitHub создал все четыре запуска при push. Задания были отклонены **до запуска**. Аннотация GitHub указывает на недавний сбой платежа или необходимость увеличить лимит расходов. После восстановления доступа владельцем репозитория надо повторить Actions на кандидате. [Android](https://github.com/i-strannik-i/eternal-galaxy/actions/runs/49569200233) · [Windows Unity](https://github.com/i-strannik-i/eternal-galaxy/actions/runs/49569200048) · [Сервер](https://github.com/i-strannik-i/eternal-galaxy/actions/runs/49569200389) · [Топология](https://github.com/i-strannik-i/eternal-galaxy/actions/runs/49569200069)
