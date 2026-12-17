# Сверка независимых аудитов · Issue №66 · 17.12.2026

**Alpha RC — NO-GO.** Основной маршрут диагностики «Керна» прошёл в Unity после уточнения проверки для орбитального обзора. Блокировки общего RC — Gate 1 на точном наборе сборок, сопоставление принятого APK производства с исходниками, рейс произведённого борта с грузом через Unity, самостоятельная полётная репликация и эксплуатационный gate. [ROADMAP](../01_PRODUCT/ROADMAP.md) · [PROJECT_DEVELOPMENT_STATE](../PROJECT_MANAGEMENT/PROJECT_DEVELOPMENT_STATE.md)

## 1. База и поправка к аудиту

| Срез | SHA | Что используем |
| --- | --- | --- |
| Код Codex | `2d635a0c7dee3c8146165b4554b30b1ab8d23136` | Точная база воспроизведения Windows/Unity/.NET |
| Код ChatGPT | `ae965f28300d41a07e1a12250c4a24d764dd28be` | 4 / 9 уникальных коммитов относительно базы Codex |
| Stage 01 от 17.12 | `cf6cb21eab6b1dc389882916f918875ce3a9e683` | 4 / 14 уникальных коммитов относительно базы Codex |
| Управляющие требования | `459b48a00693b91f2a4578c6812582a8ea81b55b` | Снимок ROADMAP при сверке и последующие прямые решения владельца из Issue №66 |
| Независимые отчёты | Codex `cf07980`, ChatGPT `6985337` | Отдельные отчёты, runtime у Codex выполнен на его точном SHA |

Прямой `git diff --name-status 2d635a0 ae965f2` и та же команда с `cf6cb21` показывают изменения только в `docs/`. Команда `git rev-parse <SHA>:<путь>` на трёх SHA возвращает одинаковые tree SHA для `Assets`, `Server`, `Server.Tests`, `Packages`, `ProjectSettings`, `Art` и `scripts`. Рынок присутствует на всех трёх. **17 изменённых путей** в `Assets`, `Server` и `Server.Tests` относятся к сравнению с предком `72429a3` ветки Issue №62. Это исправляет ошибочную атрибуцию из отчёта Codex. [Отчёт Codex](INDEPENDENT_FULL_PROJECT_AUDIT_2026-12-17.md) · [Отчёт ChatGPT](https://github.com/i-strannik-i/eternal-galaxy/blob/69853374f080d488668caaf7c42ee55e0226dc2e/docs/reports/CHATGPT_INDEPENDENT_FULL_AUDIT_2026-12-17.md)

## 2. Unity · камера и маршрут «Керна»

| Проверка | Результат |
| --- | --- |
| Причина прежнего assert | Валидатор ожидал `kernRideTerrain`, `kernRideShip` и включённую камеру полёта. В `TrackKernJourney` планетарная ветка закрывает `KernOverflight` и открывает орбитальный обзор. В `2eaf4d0` удалён вызов `ShowKernOverflight(trip)`. Клиент привязывает движущийся маркер к состоянию рейса через `SetTravelActions`. [Diff RC60](https://github.com/i-strannik-i/eternal-galaxy/commit/2eaf4d0740078abfb41b93940bdfe5b925b0a603) · [Клиентский маршрут](https://github.com/i-strannik-i/eternal-galaxy/blob/2d635a0/Assets/Scripts/PlanetStart.Kern.cs#L91) · [Привязка маркера](https://github.com/i-strannik-i/eternal-galaxy/blob/2d635a0/Assets/Scripts/PlanetStart.Survey.cs#L50) |
| Проверка значения каждого признака | `terrain=False; rideShip=False; flightCamera=False; orbital=True; courierVisible=True`. Маркер переместился на 0,331391 единицы сцены. Прибытие открыло Астерион, 306 элементов в счётчике региональной застройки. |
| Повторный прогон Unity | Unity 6000.0.77f1, Windows x64, сервер Release .NET 10.0.405 с чистым loopback-хранилищем. Штатные клиентские обработчики `OpenKernDispatcher` → `KernRequest` → `DispatchKern` → `TrackKernJourney` вызваны через диагностический Editor-валидатор. Пройдены прибытие в Астерион, улица, офлайн-доставка на «Меридиан», замена стартового корабля и ручной офлайн-полёт. Exit 0. Для сценария ускорено офлайн-время через существующий `Refresh`. [Журнал](ISSUE_66_AUDIT_RECONCILIATION_2026-12-17/kern-unity-excerpt.txt) |
| Классификация | Прежний сбой подтверждён как несовпадение утверждения валидатора с текущим орбитальным представлением. Воспроизведено отсутствие камеры за кораблём над рельефом. Исторический [PLANET_START](../02_GAMEPLAY/PLANET_START.md#L59) всё ещё обещает именно этот вид. Требование к точке обзора надо подтвердить перед изменением клиента или штатного валидатора. Грузовой рейс произведённого ShipId и поведение конкретного APK этим запуском не проверены. |

В настройке прогона использован тот же способ запуска из [протокола Unity](INDEPENDENT_FULL_PROJECT_AUDIT_2026-12-17/UNITY_EVIDENCE.md) с `EG_KERN_CAPTURE_DIR`, `EG_HELIOS_TEST_ENDPOINT` и чистым `--Storage:Path`. [Временный патч валидатора](ISSUE_66_AUDIT_RECONCILIATION_2026-12-17/kern-validation-probe.diff) приложен для воспроизведения. На базе применить его через `git apply --unidiff-zero <путь-к-патчу>`. После проверки изменение из `Assets` убрано.

### Все пять кадров

![Орбитальный маркер над Новой Эдем](ISSUE_66_AUDIT_RECONCILIATION_2026-12-17/photos/01-orbital-planetary-courier.jpg)

![Прибытие в Астерион](ISSUE_66_AUDIT_RECONCILIATION_2026-12-17/photos/02-asterion.jpg)

![Улица Астериона](ISSUE_66_AUDIT_RECONCILIATION_2026-12-17/photos/03-asterion-street.jpg)

![Системный маршрут на «Меридиан»](ISSUE_66_AUDIT_RECONCILIATION_2026-12-17/photos/04-system-courier.jpg)

![Офлайн-полёт на «Керне»](ISSUE_66_AUDIT_RECONCILIATION_2026-12-17/photos/05-offline-free-flight.jpg)

## 3. Сверка APK уже принятого производства

На локальных APK посчитан SHA-256, `aapt dump badging` прочитал package/versionCode. В `global-metadata.dat` проверены идентификаторы `DrawEskinMarket`/`RefreshEskinMarket` и буквальные строки `ship-production/listings`, `ship-production/offers/purchase`, `ship-production/preview`, `ship-production/orders` в UTF-8/UTF-16LE. Наличие строки связывает бинарник с конкретным участком клиента. По отсутствию буквальной строки нельзя исключить маршрут, который строится программно.

| APK | Package / versionCode | SHA-256 | Связь с производством |
| --- | --- | --- | --- |
| EskinMarketAudit | `com.eternalgalaxy.market.audit` / 1 | `B3CE3E06361366A7168BF0A44A4603AE27622E2CFBFD4B8DF8F3A085ED117AD4` | Совпадает с отчётом рынка. Найдены market handlers, listings и offers/purchase. Строки preview/orders не найдены, Android-прогон в отчёте остановился на ADB. [Отчёт рынка](ESKIN_MARKET_AUDIT_2026-12-16.md) |
| RC60-Meridian | `com.eternalgalaxy.neweden.rc60` / 23 | `B4B1D07F09161E2B276BD2CA5B8AED8F0184C7C6E586CF0C04600EF2E6C369CB` | Известный клиентский SHA `2eaf4d0740078abfb41b93940bdfe5b925b0a603`. Проверенные market markers и production routes не найдены. [Идентичность APK](ALPHA_LAUNCH_READINESS_2026-12-16/evidence/stage-05/apk-identity.txt) |
| GameClient | `com.eternalgalaxy.neweden.riverside` / 30 | `CE953BA88256650FA72531CD82C58F9B6158C6D7825DBDEFEEB944C5D3517DAA` | Тег `alpha-0.2.20-30` указывает на `6ad70ea85167667d799058c28d2f492560481071`. Проверенные market markers и production routes не найдены. [Релиз](https://github.com/i-strannik-i/eternal-galaxy/releases/tag/alpha-0.2.20-30) |
| Meridian-Freight | `com.eternalgalaxy.neweden.riverside` / 27 | `29D85F9EABE95BA56A87B39B3F2754B20450CD93243661F95CDED9FF82C38FCD` | Проверенные market markers и production routes не найдены. |
| FlightTest-0.2.20 | `com.eternalgalaxy.neweden.flighttest` / 23 | `D19E03BCF2A084167C715277D61D58D101B92CAA587365DF805CA14BC64C6B1A` | Хеш совпадает с отчётом интеграционного кандидата. Проверенные market markers и production routes не найдены. [Отчёт](FLIGHT_MODULE_INTEGRATION_2026-12-15.md) |

Точный APK, в котором владелец прошёл **весь** производственный путь, по этим данным не идентифицирован. Его приёмка остаётся **OWNER-CONFIRMED**. Следующее доказательство — файл или SHA-256 именно принятого APK, затем связь с исходниками и вызовами preview → order → queue → ShipId. Физический Android Stage 05 принят 16.12.2026. Сборки на устройство в этой сверке не устанавливались.

## 4. Порядок приёмки

| Шаг | Статус и критерий |
| --- | --- |
| 1. APK производства и визуальное требование к камере | Сопоставить APK с SHA исходников. Подтвердить ожидаемый вид маршрутной камеры, поскольку текущий орбитальный вид прошёл, а в историческом требовании описан вид над рельефом. |
| 2. Gate 1 / Issue №52 | Fresh-server Release на одном наборе клиента и сервера. Эфемерида, зоны и классы, виртуальные причалы, предел 1 000/1 001, restart и EGO на согласованном SHA. |
| 3. Gates 2–3 / Issues №51 и №62 | Провести в Unity уже существующий производственный контур и физический рейс на том же произведённом ShipId с hold/batch/LOAD/UNLOAD. Серверный прогон обоих направлений сохраняет свой статус. |
| 4. Gates 4 и 6 | Два клиента и самостоятельная репликация кораблей в полёте, reconnect и согласованная нагрузка; отдельно фиксация эксплуатационного release/restore/rollback. |
| 5. Gate 7 | Общее GO после доказательств на одном согласованном RC. Визуальный Stage 04 остаётся отложенным по решению владельца. |

В рабочую ветку внесены только документы и диагностические артефакты. Сравнение двух аудитов завершено. PR, merge и GitHub Actions не запускались.
