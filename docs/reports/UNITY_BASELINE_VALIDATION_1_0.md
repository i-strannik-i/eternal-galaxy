# Unity Baseline Validation 1.0

Дата проверки: 12 декабря 2026 года. Репозиторий: `i-strannik-i/eternal-galaxy`.

## A. Исходное состояние

| Параметр | Значение |
|---|---|
| Исходная ветка | `integration/eternal-galaxy-unified-review` |
| HEAD исходной ветки на GitHub и SHA проверенного проекта | `11f31edb706f27e01f460fdd9008d75b41007b4d` |
| Ветка отчёта | `validation/unity-baseline-validation-1-0` |
| HEAD и Git до запуска | `11f31edb706f27e01f460fdd9008d75b41007b4d`. `git status --porcelain=v1 -uall` вернул пустой вывод |
| Закреплённая версия | `6000.0.77f1 (88f89d0d8b31)` в [ProjectVersion.txt](../../ProjectSettings/ProjectVersion.txt) |
| Проверочный редактор | `6000.7.0f1 (ea2b73bb28cf)`, ветка `6000.7/respin/6000.7.0f1-b7846be941b4`, revision `15346547`, запуск штатного `Unity.exe` из установки Unity Hub |
| Среда | Windows 11 Pro x64, сборка ОС 26300. Отдельный чистый worktree. Модуль Windows Standalone присутствует |

Порядок чтения соблюдён по [AGENTS.md](../../AGENTS.md). Сверены [INDEX](../INDEX.md), [STATUS](../STATUS.md), [DECISIONS](../../DECISIONS.md), [PROJECT_OVERVIEW](../01_PRODUCT/PROJECT_OVERVIEW.md), [ROADMAP](../01_PRODUCT/ROADMAP.md), [аудит integration](../PROJECT_MANAGEMENT/INTEGRATION_AUDIT_1_0.md), [отчёт Scene Repair 1.2](../PROJECT_MANAGEMENT/UNITY_SCENE_REPAIR_1_2_REPORT.md) и [документация импорта топологии](../04_TECHNICAL/NEW_EDEN_TOPOLOGY_IMPORT_PIPELINE_0_1.md). `git ls-files '*PROJECT_DEVELOPMENT_STATE.md'` не нашёл такого файла на проверенном SHA. Этап консолидации и изменение закреплённой версии не входят в этот прогон.

## B. Импорт и компиляция

Запуск из чистой копии с пустой `Library`. Временный запрет записи и удаления по NTFS ACL применён к `Assets`, `Packages` и `ProjectSettings`. Перед запуском проверено, что существующие версия проекта, манифест и сцена недоступны на запись. В batch mode не передавался флаг `-accept-apiupdate`. [Аргументы Unity Editor 6.7](https://docs.unity.com/en-us/engine/6000.7/manual/unity-editor/command-line-arguments/editor)

```powershell
$worktree = 'C:/Users/stran/.codex/worktrees/unity-baseline-validation-1-0/eternal-galaxy'
$log = Join-Path $env:TEMP 'eg-unity-baseline-6000.7.0f1-c4a12d37d11745a58f9ca1a616452f2f/Editor-clean-import.log'
& 'C:/Program Files/Unity/Hub/Editor/6000.7.0f1/Editor/Unity.exe' -batchmode -quit -projectPath "$worktree" -logFile "$log"
```

| Проверка | Статус | Фактический результат |
|---|---|---|
| Запуск Unity 6000.7.0f1 | PASS | Журнал подтвердил версию, подключение LicenseClient и Package Manager IPC |
| Чистый импорт | FAIL | Редактор начал пересоздавать `Library` и попытался записать отсутствующие `ProjectSettings/*.asset`. Защита отклонила запись. Через 150 секунд процесс был остановлен по тайм-ауту. Штатный код завершения Unity не получен |
| C# compilation | BLOCKED | До подтверждённой компиляции сборок проекта прогон не дошёл |
| Shader compilation | BLOCKED | Итог компиляции шейдеров проекта не получен |

В исходном дереве отслеживаются только `ProjectSettings/EditorBuildSettings.asset` и `ProjectSettings/ProjectVersion.txt`. Примеры сообщений Editor log:

```text
Rebuilding Library because the asset database could not be found!
File ProjectSettings/InputManager.asset couldn't be written. Because moving …Temp/UnityTempFile-… to …ProjectSettings/InputManager.asset failed.
File ProjectSettings/ProjectSettings.asset couldn't be written. Because moving …Temp/UnityTempFile-… to …ProjectSettings/ProjectSettings.asset failed.
File ProjectSettings/GraphicsSettings.asset couldn't be written. Because moving …Temp/UnityTempFile-… to …ProjectSettings/GraphicsSettings.asset failed.
```

Файлы с зафиксированным отказом записи: `AudioManager.asset`, `ClusterInputManager.asset`, `DynamicsManager.asset`, `EditorSettings.asset`, `GraphicsSettings.asset`, `InputManager.asset`, `MemorySettings.asset`, `MultiplayerManager.asset`, `NavMeshAreas.asset`, `Physics2DSettings.asset`, `PhysicsCoreProjectSettings2D.asset`, `PresetManager.asset`, `ProjectSettings.asset`, `QualitySettings.asset`, `TagManager.asset`, `TimeManager.asset`, `UnityConnectSettings.asset`, `VersionControlSettings.asset`, `VFXManager.asset`. При запуске зарегистрированы `Code 10 while verifying Licensing Client signature` и `Access token is unavailable; failed to update`. Затем журнал подтвердил получение entitlements и обновление лицензии. Подтверждённый блокер импорта связан с записью файлов настроек. Успешная миграция, обновление пакетов и сообщение с запросом подтверждения миграции в журнале не зафиксированы.

Полный локальный журнал сохранён в `%TEMP%/eg-unity-baseline-6000.7.0f1-c4a12d37d11745a58f9ca1a616452f2f/Editor-clean-import.log`. В том же каталоге сохранён `exit.txt` с исходом запуска. Логи и кэш остаются локальными.

## C. Пять сцен

Набор и порядок определены по [UnityValidation.cs](../../Assets/Editor/World/UnityValidation.cs).

| Сцена | Открытие в Unity 6000.7.0f1 | Диагностика в Editor |
|---|---|---|
| [Assets/Scenes/NewEdenPlanetPreview.unity](../../Assets/Scenes/NewEdenPlanetPreview.unity) | BLOCKED | Не открывалась после блокировки импорта |
| [Assets/Scenes/NewEdenPlanetPreview_Group5RelocationCandidate.unity](../../Assets/Scenes/NewEdenPlanetPreview_Group5RelocationCandidate.unity) | BLOCKED | Не открывалась после блокировки импорта |
| [Assets/Scenes/FlightPrototype.unity](../../Assets/Scenes/FlightPrototype.unity) | BLOCKED | Не открывалась после блокировки импорта |
| [Assets/Scenes/ArrivalTitle.unity](../../Assets/Scenes/ArrivalTitle.unity) | BLOCKED | Не открывалась после блокировки импорта |
| [Assets/Scenes/PlanetStart.unity](../../Assets/Scenes/PlanetStart.unity) | BLOCKED | Не открывалась после блокировки импорта |

Для всех пяти сцен ошибки загрузки, Missing Scripts, Missing References, ресурсы, освещение, камеры, основные объекты и предупреждения Inspector в редакторе остались без проверки.

## D. Игровой маршрут

**BLOCKED** — `ArrivalTitle → PlanetStart → ArrivalTitle`. Последний успешный шаг до маршрута — запуск редактора и начало создания `Library`. `ArrivalTitle` не запустилась. Play Mode, переход, окружение `PlanetStart`, ошибки во время игры и штатный возврат остались без проверки. Скриншоты не создавались.

## E. Windows Player

| Проверка | Статус | Результат |
|---|---|---|
| Определение сборочного пути по исходникам | PASS | `EternalGalaxy.Editor.World.UnityValidation.BuildWindows`, `StandaloneWindows64`, `BuildOptions.StrictMode`, `Build/NewEden-Windows/NewEden.exe`, пять сцен в порядке таблицы |
| Сборка Windows x64 | BLOCKED | Требует завершённого импорта и компиляции |
| Запуск Windows x64 и проверка маршрута | BLOCKED | Бинарник и Build log / Player log не создавались |

Отдельные сериализованные Build Profile assets на проверенном SHA отсутствуют. [EditorBuildSettings.asset](../../ProjectSettings/EditorBuildSettings.asset) включает три сцены в порядке `NewEdenPlanetPreview_Group5RelocationCandidate → ArrivalTitle → PlanetStart`. Метод Windows задаёт собственный список из пяти сцен. В нём первой указана `NewEdenPlanetPreview`, поэтому запуск Windows Player сам по себе не подтверждает маршрут из `ArrivalTitle`. Android-путь `NewEdenAndroidBuild.Build` включает `ArrivalTitle → PlanetStart` по исходникам. Android ARM64/IL2CPP — **NOT TESTED**.

## F. Совместимость версий

В `6000.7.0f1` подтверждены запуск редактора и попытка инициализировать чистый проект. Импорт остановился при попытках записать файлы настроек. Этот результат получен с запретом записи и не устанавливает, возникает ли тот же запрос на запись в `6000.0.77f1` или связан ли он с различиями версий. Принадлежность предупреждений о лицензии к различиям версий также не подтверждена. Сведений для сравнения C#, шейдеров, загрузки сцен или Windows Player нет.

Контрольный прогон в `6000.0.77f1` — **NOT TESTED**. В закреплённой версии требуется повторить открытие чистой копии и сверить список запрашиваемых файлов. После успешного импорта можно сравнивать компиляцию, открытие сцен, игровой маршрут и Windows Player.

## G. Общая классификация

| Статус | Проверки |
|---|---|
| PASS | Точный SHA и чистая копия, сверка сборочных путей по исходникам, запуск редактора указанной версии |
| FAIL | Чистый импорт в условиях запрета записи в файлы проекта |
| BLOCKED | C#, шейдеры, открытие 5 сцен, проверка Inspector и Play Mode, игровой маршрут, Windows x64 build и запуск |
| NOT TESTED | Контроль в Unity `6000.0.77f1`, Android ARM64/IL2CPP |

## H. Заключение

Совместимость интеграционной базы с Unity `6000.7.0f1` остаётся неподтверждённой. Блокер — попытки редактора создать отсутствующие сериализованные настройки при чистом открытии. Следующий узкий шаг — контрольный прогон на том же SHA в закреплённой `6000.0.77f1` с теми же условиями открытия. Если он потребует той же записи, для дальнейших проверок потребуется отдельно согласовать создание конкретных файлов настроек в одноразовой копии. Данных для перехода к консолидации Unity-систем или смене закреплённой версии пока нет.

После прогона временная защита снята, проверка Git показала чистое дерево до добавления отчёта. Единственный файл коммита — `docs/reports/UNITY_BASELINE_VALIDATION_1_0.md`.
