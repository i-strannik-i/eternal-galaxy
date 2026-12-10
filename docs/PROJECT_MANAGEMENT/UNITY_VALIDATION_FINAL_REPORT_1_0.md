# UNITY VALIDATION 1.0 — PARTIALLY COMPLETED

**Назначение** — свести результаты этапа и открытые условия приёмки.
**Дата** — 2026-12-10. **База** — `integration/eternal-galaxy-unified-review` на `72b21da`.
**Ветка** — `feature/unity-validation-scene-repair-1-0`. **Интеграция** — [Draft PR #42](https://github.com/i-strannik-i/eternal-galaxy/pull/42). **Решения** — [DECISIONS.md](../../DECISIONS.md).

| Критерий | Статус | Результат |
| --- | --- | --- |
| Аудит проекта | `PARTIAL` | Найдены пропущенные метаданные двух папок и три исторические ссылки на удалённые скрипты. [Аудит](UNITY_PROJECT_AUDIT_1_0.md) |
| Unity 6000.0.77f1 и компиляция | `PASS` | Закреплённая версия установлена. Editor открыл копию проекта, скомпилировал C# и выполнил проверку сцен. [Компиляция](UNITY_COMPILATION_REPORT_1_0.md) |
| PlanetStart | `FAIL` | Известная ссылка на удалённый MonoBehaviour и связанные зависимости. |
| ArrivalTitle | `FAIL` | Известная ссылка на удалённый MonoBehaviour и зависимости старого входа. |
| FlightPrototype | `PARTIAL` | Оригинальный компонент восстановлен. В Play Mode появились корабль, камера и маяк. В отдельном Windows Player подтверждены HUD, поворот и отказ сканирования вне радиуса. [Сцены](UNITY_SCENE_REPAIR_REPORT_1_0.md) |
| NewEdenPlanetPreview и вариант Group 5 | `PASS` | Обе сцены открылись и сгенерировали геометрию в Edit и Play Mode. Базовая сцена также прошла повторный запуск. |
| Сетка рельефа и importer | `PASS` | 64 800 центров, D8 и водосборы подтверждены вне Editor. В Unity дважды импортирован и перечитан один ресурс с тем же GUID. |
| Топология данных и Group 5 | `PASS` | Шесть проверок данных и 24 теста, сохранены оба кандидатных статуса. [Топология](NEW_EDEN_TOPOLOGY_VALIDATION_1_0.md) |
| Play Mode и профилирование | `PARTIAL` | Две сцены Новой Эдем и FlightPrototype запустились в `6000.0.77f1`. Замерены время генерации и память Editor. Интерактивный ввод и длительная стабильность отдельно. |
| Windows x64 Unity Player | `PASS` | Собран в `6000.0.77f1` (113 295 808 байт), запущен через Direct3D 11. В логе подтверждена генерация базовой планеты. [Сборка в CI](https://github.com/i-strannik-i/eternal-galaxy/actions/runs/48527339091) |
| Android ARM64, сборка и APK | `PASS` | Unity `6000.0.77f1` собрала APK в CI. `aapt` подтвердил `arm64-v8a`, `0.1.0` и `com.eternalgalaxy.neweden.offline`. Скачанный архив сверён по SHA-256, внутри APK присутствует `libil2cpp.so` только для ARM64. [Сборка Android](https://github.com/i-strannik-i/eternal-galaxy/actions/runs/48526357542) |
| Запуск на Android | `NOT_TESTED` | `adb devices -l` вернул пустой список. |
| Документация | `PASS` | Подготовлены пять отчётов. |

## CI

- [Топология](https://github.com/i-strannik-i/eternal-galaxy/actions/runs/48527349972) и [сервер Linux/Windows](https://github.com/i-strannik-i/eternal-galaxy/actions/runs/48527350116) прошли на `22f45a4`.
- Первый Windows runner исчерпал место на диске. Добавлена очистка runner перед запуском Docker, повторный [Windows workflow](https://github.com/i-strannik-i/eternal-galaxy/actions/runs/48527339091) на `22f45a4` прошёл, включая импорт и открытие пяти сцен.
- [Android build и проверка манифеста](https://github.com/i-strannik-i/eternal-galaxy/actions/runs/48526357542) прошли на `50a178f`. Коммит `22f45a4` меняет только освобождение диска в Windows workflow.

## Изменения

- `Assets/Scripts/FlightPrototype.cs` и `.meta` — исходный восстановленный компонент.
- `Assets/Data.meta` и `Assets/Data/World.meta` — метаданные каталогов.
- `Assets/Editor/World/NewEdenTerrainGridImporter.cs` — проверка заголовков и целевого ресурса, вызов из batch mode.
- `Assets/Scripts/World/Topology/NewEdenTopologyMaskData.cs`, `NewEdenPlanetTopologyPreview.cs`, `NewEdenPlanetTransportTest.cs` — точные параметры сетки, освобождение ресурсов, актуальный API поиска света и устранение неиспользуемого поля.
- `Assets/Editor/World/NewEdenAndroidBuild.cs` — явные Android settings через `NamedBuildTarget`.
- `Assets/Editor/World/UnityValidation.cs` и `.meta` — batch-проверка сцен, импорта и мешей, сборка Windows.
- `.github/workflows/new-eden-topology.yml`, `new-eden-offline-android.yml`, `unity-validation-windows.yml` — маршрутизация проверок на ветку или PR, контроль APK и Windows artifact.
- Пять отчётов в `docs/PROJECT_MANAGEMENT`, ссылки и текущий статус в `docs/INDEX.md` и `docs/STATUS.md`.

## Оставшаяся приёмка

В FlightPrototype проверить тягу, тормоз и полный сценарий сканирования. Проверить Android APK на физическом ARM64-устройстве. Для `PlanetStart` и `ArrivalTitle` согласовать объём адаптации прежнего клиента перед восстановлением полного маршрута.
