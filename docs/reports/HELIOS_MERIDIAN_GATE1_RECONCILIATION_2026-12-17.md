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

## Найденный блокер — EGO docking action

BlueStacks report от 16.12.2026 фиксирует воспроизводимый дефект: после доставки Kern в `MERIDIAN_APPROACH`, при отсутствии активной заявки EGO показывает корабль и состояние «нет активной заявки», но не показывает кнопку «Запросить слот».

Статически проверена клиентская модель на Unity source SHA `e26baeaddaad402088b37c0c2ac1476cb5f3356d`:
- `ArrivalServer.MeridianShipStatus` содержит ссылочное поле `MeridianOrder dockingOrder`.
- `ReadMeridianShips` десериализует ответ `/characters/{id}/meridian/overview` через Unity `JsonUtility`.
- В тестовом отчёте указано, что UI показывает кнопку при `order == null`; гипотеза отчёта — поведение `JsonUtility` при вложенном JSON `null`.
- Само поведение Unity `JsonUtility` на этом ответе в доступной среде не воспроизведено. Поэтому причина пока HYPOTHESIS, не доказанный root cause.

Первичный BlueStacks evidence: `docs/reports/BLUESTACKS_WORLD_ACCEPTANCE_2026-12-16.md` на commit `6fdaa645fc7821e85dfa9d86743ed05f5d73b010`; там же сохранены 13 снимков, включая `10-docking-action-missing.jpg`.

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
| EGO docking request action | FAIL | Воспроизводимый BlueStacks defect |
| Warehouse typed capacity / cargo workflow | PARTIAL / NOT ACCEPTED | Отдельный E2E delivery существует, но игровая конфигурация item volumes и полный station acceptance не доказаны |
| Android station docking through EGO | FAIL | Нет кнопки запроса слота; API control path succeeds separately |

## Что реально сделано в этой среде

- Проверена управляющая ROADMAP до любых последующих действий.
- Сверены Issue #52 и все комментарии к ней.
- Проверены актуальные refs: integration HEAD `72ad7b71da2bf45a42a9c1ecfc850f38ff53881d`; старая ветка `codex/helios-meridian-fresh-server-acceptance-0-2-20` остаётся на `6f481e816b7b85e06ef461e63255fcf9eda041d6` и не содержит результата Gate A.
- Проверены отчёт BlueStacks, Helios/Meridian implementation report, клиентская модель ответа и API маршруты.
- Не найдено достаточного основания для безопасного серверного code fix. Непроверенный патч не вносился.

## Блокировки исполнения

В этой среде нет локального checkout проекта, Unity Editor/Android runtime и .NET SDK. Поэтому не выполнены повторные Release build, полный тестовый запуск, fresh-server bootstrap, API HTTP-прогон, restart/persistence и воспроизведение Unity JsonUtility. GitHub Actions запрещены по проектному решению/биллингу.

## Следующий точный исполнительный шаг

1. На Unity 6000.0.77f1 открыть тестовый ответ `/meridian/overview` для Kern в `MERIDIAN_APPROACH` с `dockingOrder: null`; зафиксировать raw JSON и фактический объект после JsonUtility.
2. Исправить только клиентский null-state parsing/условие показа действия так, чтобы кнопка «Запросить слот» показывалась при `MERIDIAN_APPROACH` и отсутствии активной заявки; не менять серверный docking lifecycle.
3. Добавить тест/диагностический сценарий на JSON `dockingOrder: null`, активную заявку, `DOCKED`, чужой корабль и невалидное состояние. Не допускать повторного запроса при активной заявке.
4. Собрать APK и повторить BlueStacks: request → queued/assigned → DOCKED → undock → MERIDIAN_APPROACH; приложить screenshots и server logs.
5. Отдельно выполнить на том же server SHA полный fresh-host acceptance: UTC snapshot, 18 классов/4 зоны, динамические слоты, cancel/undock, 1,000/1,001, persistence/restart, cargo capacity wait/retry/idempotency.
6. Только после этого Gate 1 может стать PASS. Issue #51 не начинать до закрытия Gate 1.

## Вывод

Gate 1 не закрыт. Серверная реализация имеет значительное покрытие и отдельный Release PASS 228/228, а сетевой Android тест подтвердил часть игрового цикла и доставку груза. Но EGO docking action — подтверждённый пользовательский FAIL, а полная свежая серверная приёмка всех критериев на одном SHA не доказана. Следующая работа должна устранить именно клиентский дефект и повторить приёмку; переписывать Helios/Meridian или переходить к Issue #51 преждевременно.
