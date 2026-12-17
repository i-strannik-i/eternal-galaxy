# Независимый аудит ETERNAL GALAXY · Issue №66 · 17.12.2026

**Alpha RC — NO-GO.** На проверенном SHA собрался Windows Player и прошла офлайн-проверка Эскина. В двух прогонах Unity с изолированным сервером воспроизвёлся сбой проверки камеры маршрута «Керна». До публичного GO остаются сквозной рейс с грузом произведённого корабля в Unity, самостоятельная репликация кораблей и привязка полного производственного пути к точному артефакту RC.

**Проверенная база** — `2d635a0c7dee3c8146165b4554b30b1ab8d23136` (`codex/eskin-market`). Ветка отчёта — `audit/codex-independent-full-project-2026-12-17`. Точный SHA коммита публикации зафиксирован в [Issue №66](https://github.com/i-strannik-i/eternal-galaxy/issues/66). Для воспроизведения исходного аудита используйте базовый SHA. Коммит отчёта содержит только документы и доказательства.

**Уточнение после сравнения аудитов.** Прямой diff подтвердил одинаковый игровой код Stage 01 и базы аудита. Дополнительный диагностический прогон подтвердил рабочий орбитальный вид рейса «Керна». Прежний assert ожидал вид над рельефом. [Сверка и дополнительные доказательства](ISSUE_66_AUDIT_RECONCILIATION_2026-12-17.md).

## Протокол и материалы

- [Новые прогоны Unity, команды и фотогалерея](INDEPENDENT_FULL_PROJECT_AUDIT_2026-12-17/UNITY_EVIDENCE.md).
- [Ветки, PR, Issues и релизы](INDEPENDENT_FULL_PROJECT_AUDIT_2026-12-17/BRANCH_PR_ISSUE_MATRIX.md).
- [Подсистемы](INDEPENDENT_FULL_PROJECT_AUDIT_2026-12-17/SUBSYSTEM_MATRIX.md) и [сквозные сценарии](INDEPENDENT_FULL_PROJECT_AUDIT_2026-12-17/SCENARIO_TRACE_MATRIX.md).
- [ROADMAP, требования и GO/NO-GO по каждому gate](INDEPENDENT_FULL_PROJECT_AUDIT_2026-12-17/ROADMAP_GAP_MATRIX.md).
- [885 tracked paths, все Unity-сцены и префабы, GUID скриптов и HTTP-регистрации](INDEPENDENT_FULL_PROJECT_AUDIT_2026-12-17/REPOSITORY_INVENTORY.md).

## Выбор управляющих документов и базы

| Вопрос | Источник и применимость |
| --- | --- |
| Правила и канонические спецификации | [AGENTS](../../AGENTS.md) и [INDEX](../INDEX.md). Концепция и глобальные правила в [PROJECT_OVERVIEW](../01_PRODUCT/PROJECT_OVERVIEW.md), доменные требования по ссылкам INDEX |
| Что утвердил владелец | [DECISIONS](../../DECISIONS.md), более поздние прямые решения из [Issue №66](https://github.com/i-strannik-i/eternal-galaxy/issues/66). Принятый Эскин, дерево из 10 вкладок, производство в APK и Android Stage 05 имеют статус OWNER-CONFIRMED |
| Приоритет и критерии Alpha | Приоритетный [ROADMAP от 17.12 @ 459b48a](https://github.com/i-strannik-i/eternal-galaxy/blob/459b48a00693b91f2a4578c6812582a8ea81b55b/docs/01_PRODUCT/ROADMAP.md). [Task map](../tasks/ALPHA_LAUNCH_READINESS_MASTER_TASKMAP_0_1.md) сохраняет критерии Stage 00–07 из №60. Номера Stage и Gate сопоставлены в матрице |
| Разработка и фактический статус | [PROJECT_DEVELOPMENT_STATE @ cf6cb21](https://github.com/i-strannik-i/eternal-galaxy/blob/cf6cb21eab6b1dc389882916f918875ce3a9e683/docs/PROJECT_MANAGEMENT/PROJECT_DEVELOPMENT_STATE.md) для Stage 01 верфи, [STATUS @ 459b48a](https://github.com/i-strannik-i/eternal-galaxy/blob/459b48a00693b91f2a4578c6812582a8ea81b55b/docs/STATUS.md) для gate-сводки. Исторический [STATUS базы](../STATUS.md) используется с датой и SHA каждого прогона |
| Код и runtime | Точная ветка, исходники, Unity-сцены, команды и результаты запуска. Старый PASS действует в пределах своего сценария и SHA |

`main` в снимке `c0342cda9f13ad4490b3676e1e64ae2e79342ea4` не содержит Unity ProjectVersion. Unified review `11f31edb706f27e01f460fdd9008d75b41007b4d` предшествует более позднему клиенту. Выбрана ветка, которая содержит код Issue №62, рынок и исправления в показанном клиенте. Голова ветки №62 `72429a3` — предок базы на 13 коммитов. Прямой diff `Assets`, `Server` и `Server.Tests` показывает 17 изменённых путей, включая рынок, серверную интеграцию и совместимость чертежей. Срез Stage 01 `cf6cb21eab6b1dc389882916f918875ce3a9e683` расходится с базой на 4 / 14 коммитов. Прямая сверка после публикации подтвердила, что различия с Stage 01 ограничены каталогом docs и код рынка присутствует на обеих линиях. [Поправка и диагностический прогон Unity](ISSUE_66_AUDIT_RECONCILIATION_2026-12-17.md). Срез 17.12 `459b48a` обслуживает управление. Его содержание не подменяет runtime выбранного дерева. Другие feature-кандидаты, включая автономную стыковку EGO, проверяются по собственным diff.

## Findings

| Приоритет | Статус | Наблюдение, воспроизводимость и влияние |
| --- | --- | --- |
| P0 | NOT TESTED | Подтверждённых P0 среди выполненных проверок нет. Нагрузочный и production runtime контуры не проверены |
| P1 | DEFECT REPRODUCED | **Проверка камеры рейса «Керна» падает дважды** на базовом SHA. На чистом loopback-сервере запустить `HeliosSurveyPlayModeValidation.Run` с `EG_KERN_CAPTURE_DIR`. После входа, полёта, ангара и живого обзора падает составная проверка положения/готовности камеры, корабля и terrain patch. Условие воспроизводится в [валидаторе, строки 1050–1066](https://github.com/i-strannik-i/eternal-galaxy/blob/2d635a0c7dee3c8146165b4554b30b1ab8d23136/Assets/Editor/World/HeliosSurveyPlayModeValidation.cs#L1050). Зависимость — `KernRequest` и `FollowKernJourney` в [клиенте](https://github.com/i-strannik-i/eternal-galaxy/blob/2d635a0c7dee3c8146165b4554b30b1ab8d23136/Assets/Scripts/PlanetStart.Kern.cs#L39). Конкретный ложный предикат, первопричина и воспроизводимость в опубликованном APK не установлены |
| P1 | SOURCE IMPLEMENTED | **Граница world replication.** [Сервер](https://github.com/i-strannik-i/eternal-galaxy/blob/2d635a0c7dee3c8146165b4554b30b1ab8d23136/Server/WorldReplication.cs#L107) берёт X/Z корабля из аватара. [Клиент](https://github.com/i-strannik-i/eternal-galaxy/blob/2d635a0c7dee3c8146165b4554b30b1ab8d23136/Assets/Scripts/PlanetStart.WorldReplication.cs#L107) создаёт подпись. Source-проверка повторяется чтением метода и получателя. Влияет на приёмку независимой сущности корабля и полётного multiplayer |
| P1 | BLOCKED | **Версионная привязка игроковой верфи.** На базе найдена связь рынка чертежей и полный серверный order lifecycle. Прямое подтверждение Android принято. Для доказательства на этом Unity SHA необходимы идентификатор APK и связь APK → исходники/сценарий. Подробно — [трасса производства](INDEPENDENT_FULL_PROJECT_AUDIT_2026-12-17/SCENARIO_TRACE_MATRIX.md#производство-в-эскине) |
| P1 | API/INTEGRATION WIRED | **Стыковка EGO в базе начинается пользовательской командой.** Кнопка вызывает `SendMeridianOrder(..., false)` в [Survey](https://github.com/i-strannik-i/eternal-galaxy/blob/2d635a0c7dee3c8146165b4554b30b1ab8d23136/Assets/Scripts/PlanetStart.Survey.cs#L209). Автономный клиентский код находится на отдельном [feature SHA](https://github.com/i-strannik-i/eternal-galaxy/tree/78b40115cf81009b865bc8dab7011276927c3f9e). Влияет на Gate 1 для совместимого RC. Учебный цикл и серверное сопровождение заявки подтверждены в своих сценариях |
| P2 | SOURCE IMPLEMENTED | **Статусы README/STATUS/state меняются независимо по веткам.** [Управляющий STATUS](https://github.com/i-strannik-i/eternal-galaxy/blob/459b48a00693b91f2a4578c6812582a8ea81b55b/docs/STATUS.md) совмещает более позднее подтверждение владельца и прежнюю строку об Android 0.2.20. При решении gate учитываются дата, сборка и сценарий. Список нарушенных локальных ссылок в проверенных управляющих документах — в приложении Unity |

## Уже работают или приняты

- **OWNER-CONFIRMED** — Эскин 1.0, дерево из 10 вкладок, производственный путь в APK и физический Android Stage 05 от 16.12.2026.
- **TEST VERIFIED** — существующие Ledger, совместимость и восстановление, NPC LOAD/UNLOAD, shipment, реестр, auth/API, каталог корпусов, fitting, рынок и серверное производство. Прошли 234 серверных теста. Один актуальный TRANSPORTER, legacy aliases и типы грузовых секций сохраняются.
- **RUNTIME VERIFIED** — на этом SHA в Unity прошли офлайн-Эскин, карта, учебная стыковка и выход, планетарный полёт. Базовый изолированный онлайн-прогон подтвердил вход, presence, живой снимок Гелиоса и учебный ангар. Отдельная расширенная проверка камеры дважды завершилась с ошибкой.
- **RUNTIME VERIFIED** — исторические серверные квитанции первого «Керна» из 14 залежей на `a6abb341b8c1042ec13e0f1e93cf4ba88f42cb0f`, оба направления груза на `ca1a657c4213d203cc6701b1bd49caddc370bf94`, два Windows-клиента со стартовой репликацией на клиентском `da1705e40cbc3439ff9d3268fdce9891b83895ae` и серверном `2f393705557c6297d71fd21902157f903826788e`. Квитанции и ограничения в [сценариях](INDEPENDENT_FULL_PROJECT_AUDIT_2026-12-17/SCENARIO_TRACE_MATRIX.md).
- **DEFERRED BY OWNER** — Stage 04 растительности и карты; снятые кадры фиксируют поведение доступной сборки. Канонический бюджет — 1 000 NPC на всю планету, Meridian `mass=0` с виртуальными причалами, Yandex ID Beta выключен по scope.

## Пределы проверки

Свежий Unity-прогон не завершает полную приёмку каждой подсистемы. Полное производство из уже принятого APK не перепроверено в Editor, потому что SHA исходников этой сборки и запись прохождения не сопоставлены. Независимые трансформы кораблей, грузовой рейс произведённого борта из Unity, PvP, полный контур EGO fleet, нагрузка, production rollback и runtime иных feature heads остаются открыты. Исторические результаты использованы только с установленными границами применимости. Ветка для независимого анализа ChatGPT учтена по SHA, её выводы в аудит не переносились. Исходники и конфигурации не закоммичены, тестовые сохранения изолированы, GitHub Actions не запускались.

Следующая проверка одного RC состоит из воспроизведения точного APK/source с уже принятым производством, полного рейса этого ShipId с грузом и согласованной проверки репликации на двух клиентах. Новые задачи реализации в рамках аудита не создавались.
