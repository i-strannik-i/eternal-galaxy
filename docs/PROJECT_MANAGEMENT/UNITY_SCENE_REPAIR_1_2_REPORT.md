# Eternal Galaxy — Unity Scene Repair 1.2

**Назначение** — восстановление `PlanetStart` и `ArrivalTitle`. **Дата** — 10 декабря 2026 года. **База** — `9c9e3d9af764fafd24bd5214701befe2e412d70c`, `integration/eternal-galaxy-unified-review`. **Рабочая ветка** — `feature/unity-scene-repair-1-2`. **Редактор** — закреплённый Unity `6000.0.77f1` (`88f89d0d8b31`).

## Причина и исправление

Сами сцены пережили удаление старого клиента в `81a2e2a`. В каждой сохранились GameObject, Transform и MonoBehaviour с GUID удалённого C#-файла. Исходники и метаданные найдены в родительском коммите `81a2e2a^`. Для обеих сцен проверены `fileID`, иерархия, сериализованные свойства и runtime-загрузки ресурсов. YAML сцен и их `.meta` идентичны исходной integration.

| Сцена | Восстановленный компонент | Исходный GUID | Назначение |
| --- | --- | --- | --- |
| `PlanetStart` | `Assets/Scripts/PlanetStart.cs` и `.meta` | `c809f45586854d16a443639a08d29ddc` | Создаёт колонию, камеру, освещение и предпросмотр персонажа. Использует partial-классы колонии и исторического интерфейса, общую клиентскую библиотеку входа и шейдеры `Resources/Colony`. |
| `ArrivalTitle` | `Assets/Scripts/ArrivalTitle.cs` и `.meta` | `f4c4ee9404534facbf6576539fb67bfc` | Показывает титульный экран, загружает `Resources/Arrival/NewEdenDawn`, обрабатывает существующий вход и открывает `PlanetStart`. |

Добавлены 27 исторических C#-файлов, восемь шейдеров, один include и 36 соответствующих `.meta`. Все 72 добавленных объекта Git побайтно совпадают с историческим источником. Уже присутствовавшие `FlightPrototype`, `LanPairingCode` и `LanServerProof` использованы из текущей базы. В `Assets` не обнаружено дублированных GUID. Код сервера, логистики и экономики v1.0, географические данные, материалы и настройки сцен оставлены в исходном виде.

## Затронутые файлы

- `Assets/Scripts/ArrivalTitle.cs`, `PlanetStart.cs`, 16 `PlanetStart.*.cs` и девять общих файлов исторического клиента: `AlphaDevice.cs`, `ArrivalClientUpdate.cs`, `ArrivalLanDiscovery.cs`, `ArrivalRequest.cs`, `ArrivalServer.cs`, `CharacterCreator.cs`, `ColonistAppearance.cs`, `NicknameInput.cs`, `SettlementQuests.cs`. Для каждого возвращён исходный `.meta`.
- `Assets/Resources/Colony/` — `CelestialSky.cginc`, `ColonyRain.shader`, `ColonySky.shader`, `ColonySurface.shader`, `NewEdenRiver.shader`, `OrbitSky.shader`, `OrbitalAtmosphere.shader`, `OrbitalBody.shader`, `RouteMarkers.shader` и их `.meta`.
- `ProjectSettings/EditorBuildSettings.asset` — после имеющейся стартовой preview добавлены обе исторические сцены для существующих переходов. Android entry point продолжает передавать в сборку только кандидатную preview-сцену.
- `Assets/Editor/World/UnityValidation.cs` — проверка ожидаемых типов, требование нуля Missing Script и включение обеих сцен в проверочную Windows-сборку. Порядок запуска Windows CI Player по-прежнему начинается с `NewEdenPlanetPreview`.
- `.github/workflows/unity-validation-windows.yml` — запуск Unity Validation и Windows x64 Player на рабочей ветке. `docs/INDEX.md` и этот отчёт.

## Проверки

| Проверка | Статус | Результат |
| --- | --- | --- |
| Открытие и Missing Script | `PASS` | `PlanetStart` и `ArrivalTitle` открыты в Unity 6000.0.77f1. По нулю отсутствующих компонентов. `FlightPrototype` и обе preview-сцены также открылись без Missing Script. |
| Inspector и ссылки | `PASS` | В обеих сценах создан Inspector оригинального MonoBehaviour, сериализованное `m_Script` соответствует исходному `MonoScript` и историческому GUID. |
| Компиляция Unity | `PASS` | Локальный batch Editor закончил полноценный импорт, Windows-сборку и Unity Validation с кодом 0. |
| Play Mode и переходы | `PASS` | При пакетном Play Mode загружены титульное панно, колония, предпросмотр персонажа, камера и шейдер неба. Выполнен двусторонний маршрут `ArrivalTitle → PlanetStart → ArrivalTitle` вызовом оригинальных методов перехода в офлайн-режиме. |
| Локальная Windows x64 сборка | `PASS` | Прошёл тот же `EternalGalaxy.Editor.World.UnityValidation.BuildWindows`, который вызывает Windows CI. В Player вошли пять сцен. Unity Validation после сборки также повторно импортировала DEM с тем же GUID. |
| GitHub Actions | Состояние прогона | [Unity Validation и Windows x64 Player на ветке 1.2](https://github.com/i-strannik-i/eternal-galaxy/actions/workflows/unity-validation-windows.yml?query=branch%3Afeature%2Funity-scene-repair-1-2). Результат CI фиксируется в описании Draft PR после завершения прогона. |

Локальные протоколы сохранены в `Logs/UnitySceneRepair12`. Вход через живой сервер, Wi-Fi, Yandex ID и запуск на физическом Android в этот прогон не входили. Перенос Unity-проекта на другую версию редактора не выполнялся. Тестовые переходы вызывают оригинальные методы сцен в настоящем Play Mode, без имитации касаний или нажатия кнопок.
