# Gate 1 — Helios / Meridian acceptance reconciliation
Дата: 17.12.2026

## База и границы

- Репозиторий: `i-strannik-i/eternal-galaxy`
- База: `integration/flight-module-candidate-2026-12-15` @ `72ad7b71da2bf45a42a9c1ecfc850f38ff53881d`
- Рабочая ветка: `audit/helios-meridian-gate1-acceptance-2026-12-17`
- Исходная задача: [Issue #52](https://github.com/i-strannik-i/eternal-galaxy/issues/52)
- Это документальный аудит фактических доказательств и клиентского дефекта. Код сервера/Unity не изменялся.
- GitHub Actions не запускались. Merge/PR не создавались. Production migration и пользовательские сохранения не затрагивались.

## Фактически подтверждено

1. Серверный Release-набор: `dotnet test Server.Tests/EternalGalaxy.Server.Tests.csproj -c Release --nologo` — 228/228, SDK 10.0.405. Доказательство относится к серверному коду SHA `c3cd8576675dba553135745b9ccbc84c067e812a`, как указано в отчёте BlueStacks; не переносить этот результат на другой SHA без сравнения кода.
2. Упакованный Windows x64 сервер был собран из `c3cd8576675dba553135745b9ccbc84c067e812a`; Unity-клиент — из `e26baeaddaad402088b37c0c2ac1476cb5f3356d`.
3. BlueStacks 5.22.285.1013 / Android 11, APK 0.2.20 (versionCode 23, ARM64), SHA-256 `E6ABB0E04473847EC36CD379167483EC1E071D15BF56395FAB9F16F81CF33C1F`: запуск, nickname auth, создание персонажа, высадка, онлайн-индикатор, карта-проекция, орбитальный обзор, отправка контейнера на орбиту Meridian и повторный вход с сохранённой доставкой.
4. На тестовом сервере отдельный контрольный Kern успешно прошёл docking request → DOCKED → undocking → MERIDIAN_APPROACH через HTTPS API. Это подтверждает серверный API-путь в описанном тесте, но не полный сценарий EGO.
5. Эфемерида и Meridian-код присутствуют в серверном источнике. Канонический отчёт Helios/Meridian описывает v4.1, UTC epoch/ticker, authenticated read-only `GET /system/helios`, 4 функциональные зоны, 18 классов, динамические виртуальные слоты, освобождение и persistence. Эти описания сами по себе не заменяют свежий запуск полного acceptance на одном SHA.

## Проверка автономного цикла стыковки EGO

После дополнительной сверки исходников установлено: **автономное инициирование заявки EGO по EG-030 в проверенном Unity-клиенте не реализовано**. Это уточнение основано на статическом аудите `Assets/Scripts/PlanetStart.Survey.cs` (blob SHA `f611077ea0f7419e04a7881c69cce24384b85e6e`), одинакового в integration candidate, BlueStacks acceptance branch и fresh-server acceptance branch.

Что уже есть:
- `ArrivalServer.ReadMeridianShips` читает авторизованный read-only overview.
- `ArrivalServer.SendMeridianOrder` отправляет серверную команду docking/undocking.
- `PlanetStart.Survey.cs` отображает реестр, состояние заявки/очередь и поддерживает команду отстыковки.
- Серверный тик продвигает уже созданную заявку по очереди/подходу до завершения стыковки.

Что отсутствует в проверенном Unity-коде:
- фоновое/периодическое обнаружение корабля в `MERIDIAN_APPROACH`;
- автоматическая проверка отсутствия активной заявки;
- автоматический вызов docking API без UI-действия;
- автономное восстановление/сопровождение операции после перезапуска клиента.

Фактический путь создания заявки в `DrawMeridianEgo()` — UI-условие `order == null && ship.locationKind == "SPACE" && ship.operationalStatus == "OPERATIONAL"`, после которого игрок нажимает «Запросить слот» и вызывается `SendMeridianOrder(..., false)`. Следовательно, серверная автоматика переходов не равна автономному EGO-оркестратору.

Отчёты и тесты прежних серверных сценариев и BlueStacks сохраняют силу в пределах проверенных сценариев. Но они не доказывают автономное инициирование EGO. Снимок, где кнопка не видна, не является доказательством автономного цикла: UI мог отображать другое состояние корабля/заявки. Отсутствие кнопки по EG-030 не является самостоятельным дефектом; требование — чтобы EGO автоматически создал заявку и довёл операцию до результата.

Полный анализ, границы ответственности и приёмочные сценарии: [EGO_MERIDIAN_AUTONOMY_SOURCE_AUDIT_2026-12-17.md](EGO_MERIDIAN_AUTONOMY_SOURCE_AUDIT_2026-12-17.md).

## Матрица Gate 1

| Критерий | Статус | Основание / ограничение |
|---|---|---|
| Helios v4.1 data + N-body 3,000-year numerical study | PASS (documented) | Результаты в Helios/Meridian implementation report; это независимый numerical study, не runtime integration test |
| Server Release test suite | PASS (reported) | 228/228 на указанном server SHA |
| Server fresh-host / API route | PARTIAL | Документирован контрольный docking/undocking API; полный сценарий всех gate-критериев на одном актуальном SHA не приложен |
| UTC ticker + authenticated `GET /system/helios` fresh-host snapshot | NOT RECONFIRMED | Источник и прошлые отчёты описывают wiring, но этот audit не запускал свежий сервер |
| All 18 classes → 4 zones | SOURCE/DOCUMENTED; runtime matrix not attached | Нет свежего протокола с 18 фактическими запросами |
| Dynamic virtual berths, cancel/undock, restart | PARTIAL | Source/tests and prior reports; current fresh-host full scenario not re-executed here |
| 1,000 active ships / 1,001st wait | NOT RECONFIRMED IN FRESH HOST | Не выдавать unit/source coverage за runtime acceptance |
| EGO autonomous docking workflow | NOT IMPLEMENTED IN AUDITED UNITY SOURCE | В проверенном клиенте заявка создаётся только ручным UI-действием; автономный observer/request orchestrator не найден |
| Warehouse typed capacity / cargo workflow | PARTIAL / NOT ACCEPTED | Отдельный E2E delivery существует, но игровая конфигурация item volumes и полный station acceptance не доказаны |
| Android autonomous station docking through EGO | NOT VERIFIED / SOURCE GAP | Прежний BlueStacks прогон не доказывает автономное создание заявки; требуется реализация и новый E2E-прогон |

## Что реально сделано в этой среде

- Проверена управляющая ROADMAP до любых последующих действий.
- Сверены Issue #52 и все комментарии к ней.
- Проверены актуальные refs: integration HEAD `72ad7b71da2bf45a42a9c1ecfc850f38ff53881d`; старая ветка `codex/helios-meridian-fresh-server-acceptance-0-2-20` остаётся на `6f481e816b7b85e06ef461e63255fcf9eda041d6` и не содержит результата Gate A.
- Проверены отчёт BlueStacks, Helios/Meridian implementation report, клиентская модель ответа и API маршруты.
- Не найдено достаточного основания для безопасного серверного code fix. Непроверенный патч не вносился.

## Блокировки исполнения

В этой среде нет локального checkout проекта, Unity Editor/Android runtime и .NET SDK. Поэтому не выполнены повторные Release build, полный тестовый запуск, fresh-server bootstrap, API HTTP-прогон, restart/persistence и воспроизведение Unity JsonUtility. GitHub Actions запрещены по проектному решению/биллингу.

## Следующий точный исполнительный шаг

1. На свежем сервере и Android-клиенте проверить автономный сценарий: EGO обнаруживает корабль в `MERIDIAN_APPROACH`, сам создаёт/инициирует заявку, отслеживает очередь и назначение слота, управляет подходом и завершает стыковку.
2. Проверить, что игроку не требуется нажимать кнопку или вручную отправлять docking request; интерфейс EGO показывает статус и ход операции, а не требует ручного запуска.
3. Проверить автоматическую отстыковку/выход по команде игрока и дальнейшее автономное сопровождение EGO; исключить повторные заявки, дубли и зависание состояний.
4. Собрать APK и повторить BlueStacks с server logs, API trace и видеозаписью/скриншотами последовательности состояний.
5. Отдельно выполнить на том же server SHA полный fresh-host acceptance: UTC snapshot, 18 классов/4 зоны, динамические слоты, cancel/undock, 1,000/1,001, persistence/restart, cargo capacity wait/retry/idempotency.
6. Только после этого Gate 1 может стать PASS. Issue #51 не начинать до закрытия Gate 1.

## Вывод

Gate 1 не закрыт. Серверная реализация имеет значительное покрытие и отдельный Release PASS 228/228, а сетевой Android тест подтвердил часть игрового цикла и доставку груза. По EG-030 ручное действие игрока не требуется. Повторный статический аудит выявил, что в проверенном Unity source единственный путь создания заявки — ручной UI action; автономный EGO orchestrator отсутствует. Серверную модель Helios/Meridian переписывать не нужно: следующий кодовый этап ограничивается клиентским автономным EGO lifecycle и его тестами, затем — свежая E2E-приёмка. Issue #51 не начинать до Gate 1 PASS.
