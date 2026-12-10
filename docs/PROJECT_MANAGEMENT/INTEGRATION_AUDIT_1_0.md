# Аудит интеграции 1.0

**Дата** — 10 декабря 2026 года. **Снимок исходников** — `72b21da858f98a835da1199496bbbc8ff6a48c4a`, ветка `integration/eternal-galaxy-unified-review`. **Цель** — проверить состав Draft PR #36 и границы приёмки.

## Состав по истории и дереву файлов

| Компонент | Доказательство | Состояние |
| --- | --- | --- |
| New Eden foundation | `175df476cd293bd559e8c2a45e651b4f13624e5a` достижим из интеграции. Сохранены DEM, гидрология, GeoJSON, маски Resources и проектные настройки | Код и данные прототипа включены. Концепция физической компоновки 0.2 утверждена. Координатная геометрия 0.3, partition 0.7 и перенос группы 5 остаются кандидатами. 1° DEM даёт макрооснову. |
| New Eden economy | `7d233a7e` достижим, в дереве есть `Server/NewEdenEconomy.cs`, `Server/AccountStore.cs`, серверный цикл и тесты | Серверные операции и фоновый тик проверены тестами. Прежний Unity-клиент сетевой альфы относится к историческому срезу. |
| Authentication Alpha/Beta | #38, merge `2cbc5b1393111824b65a8e2b7ac25404ed7844a9`. Сверены изменения `Server/Program.cs` и `NewEdenApiIntegrationTests.cs` | Сервер ограничивает фазы. Ник в Alpha, Yandex endpoints предназначены для Beta. HTTP-тесты проходят. Живой OAuth и миграция остаются отдельными проверками. |
| Corporate System и Auth docs | #39, merge `235faa6caec75b2190dafc4e45c08ef4fd26ffb3`. В дереве [Corporate System](../02_GAMEPLAY/CORPORATE_SYSTEM.md) и [Alpha/Beta](../04_TECHNICAL/AUTHENTICATION_ALPHA_BETA_1_0.md) | Спецификации включены. В Corporate System согласованные правила и открытые параметры отмечены в первоисточнике. |
| Physical Logistics 1.0 | #40, merge `0dc216efd134bf0a2e1d59099057b6ac2c6824b3`. Есть `NewEdenLogistics.cs`, `NewEdenNpcRegistry.cs`, дополнения API/экономики, 21 логистический и NPC-тест | Серверный маршрут симулируется от карьера до принятия на склад и входного буфера. Визуальные контейнеры, физическое движение и проверка LAN остаются открытыми. #37 расходится и конфликтует с текущей веткой. |
| Corporate Registry 0.1 | #41, head `ae56e1b632ebc298f9bda237fd972e61fcce406a` вне истории. Сравнение от общего предка выявило семь файлов, включая `Server/CorporateSystem.cs`, API, тесты и описание реализации. В интеграционном дереве отсутствуют файл реестра и новые registry endpoints | Кандидат в открытом PR. `git merge-tree --write-tree` на снимке завершился без конфликтов. Merge не выполнен. |
| Unity importer | `Assets/Editor/World/NewEdenTerrainGridImporter.cs`, `NewEdenTerrainGridAsset.cs`, [спецификация](../04_TECHNICAL/NEW_EDEN_TOPOLOGY_IMPORT_PIPELINE_0_1.md) | В Unity 6000.0.77f1 два выполнения `EternalGalaxy.Editor.World.NewEdenTerrainGridImporter.Import` записали 64 800 ячеек в один ScriptableObject. Хеш `.meta` сохранился. |
| New Eden preview | `NewEdenPlanetPreview.unity`, `NewEdenPlanetPreview_Group5RelocationCandidate.unity`, `NewEdenPlanetTopologyPreview.cs`, `NewEdenPlanetTransportTest.cs` | Базовая и отдельная relocation preview-сцены присутствуют. Технический прототип глобуса с временным транспортом, без интеграции сетевой альфы. |
| Offline Android pipeline | `.github/workflows/new-eden-offline-android.yml`, `Assets/Editor/World/NewEdenAndroidBuild.cs` и `EditorBuildSettings.asset` | Unity 6000.0.77f1, ARM64/IL2CPP, в Build Settings выбрана на relocation preview. APK пишется в `Build/`. Шаг освобождения диска уже присутствует. |
| Дополнительные примитивы | `CityDefinition.cs`, `PopulationAccounting.cs`, `PopulationLedger.cs`, `LanPairingCode.cs`, `LanServerProof.cs` | Учет населения и городов в виде подготовительных компонентов. Общие LAN-исходники связаны с серверным .csproj. Присутствие исходников не подтверждает сквозной игровой сценарий. |

[Аудит веток и PR](REPOSITORY_BRANCH_AUDIT_1_0.md) содержит полный инвентарь. PR #36 открыт Draft и на момент снимка направлен в `main`.

[Draft PR #42](https://github.com/i-strannik-i/eternal-galaxy/pull/42) основан на `72b21da`. На его head `5ce7287` прошли четыре CI. Восстановление `FlightPrototype`, изменения импортёра и Windows workflow входят в #42. В снимке #36 всё ещё три исторические сцены с Missing Script. [Матрица проверки #42](https://github.com/i-strannik-i/eternal-galaxy/blob/5ce72878e72c9c0222e7f97faa19e4dd63aecf24/docs/PROJECT_MANAGEMENT/UNITY_VALIDATION_FINAL_REPORT_1_0.md).

## Матрица проверок

| Компонент | Проверка | Результат |
| --- | --- | --- |
| Server | `dotnet build Server/EternalGalaxy.Server.csproj -c Release` | Локально Windows, SDK 10.0.405. Успешно, 0 ошибок, 0 предупреждений. |
| Server.Tests | `dotnet test Server.Tests/EternalGalaxy.Server.Tests.csproj -c Release` | 55/55, без пропусков. |
| Economy | `NewEdenEconomyTests` | 31/31 внутри общего прогона. |
| API | `NewEdenApiIntegrationTests` | 3/3 в локальном HTTP TestServer. Живой Yandex ID и LAN в этот прогон не входят. |
| Logistics / NPC | `NewEdenLogisticsTests`, `NewEdenNpcRegistryTests` | 19/19 и 2/2. |
| Windows Server | `dotnet publish Server/EternalGalaxy.Server.csproj -c Release -r win-x64 --self-contained false` | Windows x64 сервер опубликован локально. |
| Windows Player | Unity 6000.0.77f1, `BuildPipeline` во временной копии `72b21da` | Собраны обе preview-сцены. При запуске Player через Direct3D 11 лог подтвердил построение базовой планеты. |
| Android | GameCI, [интеграционный APK](https://github.com/i-strannik-i/eternal-galaxy/actions/runs/48520417380/artifacts/16394025580) | Успех на `9bbd1ee`. Путь до `72b21da` меняет два отчёта. Архив скачан и сверен по SHA-256. В APK присутствует `libil2cpp.so`, единственный ABI — `arm64-v8a`. APK с проверкой манифеста также собран на отдельном `5ce7287` в #42. |
| Unity Editor | Компиляция и открытие пяти сцен в Unity 6000.0.77f1 | Ошибок компиляции нет. Два предупреждения об устаревших API. Подтверждены три Missing Script в исторических сценах. |
| Unity Play Mode | Базовая preview, relocation preview и повторная загрузка базовой на `72b21da` | В каждом коротком прогоне прошло 12 кадров с камерой, 19 мешами и 1 036 800 вершинами. |
| Физический Android | Физический ARM64-телефон | Установка, управление и производительность не подтверждены. |
| Topology | Шесть команд геоданных из topology workflow и `python -m unittest discover -s scripts/world -p "test_*.py"` | 24/24 unit tests. 64 800 центров 1° без расхождений, обе маски воспроизводятся. Диагностика сохраняет 5 пересечений footprint Таргона и группы 5 в исходных данных. Relocation уменьшает конфликты в отдельной маске. |
| GitHub Actions | [PR #36 на `72b21da`](https://github.com/i-strannik-i/eternal-galaxy/actions/runs/48520827085) | Серверный CI Linux и Windows прошёл. [Topology CI](https://github.com/i-strannik-i/eternal-galaxy/actions/runs/48520412542) прошёл на `9bbd1ee`. |

История предыдущей сетевой альфы и её проверок хранится в [отчёте LAN](../03_WORLD/NEW_EDEN/LAN_INTEGRATION_TEST_REPORT.md). Результаты этой альфы относятся к её SHA.

## Условия приёмки PR #36

1. Повторить машинные проверки после изменений кода или состава принятого кандидата.
2. Рассмотреть #42, определить объём восстановления исторических сцен и завершить проверку управления полётом.
3. Установить APK на физическое ARM64-устройство и проверить запуск, касания, зум и оба транспорта.
4. Рассмотреть #41 отдельно. Перед включением Beta проверить OAuth в целевой конфигурации и процедуру миграции.
5. Согласовать кандидатный слой физической карты перед работами, которые используют его как канон.

## Дополнение к интеграционному аудиту — 10 декабря 2026, после PR #42

Текущая интеграционная вершина: `f11305d44ce92bd4b7d6997d2a08ef5a668eec08`.

| PR | Результат | Merge commit | Примечание |
| --- | --- | --- | --- |
| #41 Corporate Registry 0.1 | MERGED в integration | `afd6bb7fc3c6f22037b43dcff9a3892b7e4779b8` | Реализация реестра включена; прежняя запись об открытом отдельном кандидате устарела. |
| #43 Unity Scene Repair 1.1 | MERGED в integration | `5e8f8e6a31d22a9ec14189e9598a6a2a97d5dc6c` | Восстановлены исходный FlightPrototype и GUID; отчёт фиксирует оставшиеся Missing Script в PlanetStart и ArrivalTitle. |
| #42 Unity Validation & Scene Repair 1.0 | MERGED в integration | `f11305d44ce92bd4b7d6997d2a08ef5a668eec08` | Добавлены уникальные проверки импортёра/мешей, Unity Validation, Windows x64 CI, Android APK manifest/ABI validation и отчёты. FlightPrototype из #42 уже был восстановлен через #43; повторное восстановление не требовалось. |
| #36 Unified Integration Candidate | OPEN, Draft | head `f11305d44ce92bd4b7d6997d2a08ef5a668eec08` | Единственный текущий интеграционный кандидат на рассмотрение относительно main; не одобрен к слиянию. |

### Проверка актуального интеграционного коммита

- GitHub compare: integration опережает `main` на 547 коммитов и не отстаёт (`behind_by=0`).
- PR #36 открыт, Draft; GitHub сообщает `mergeable=true` на момент обновления. Это техническая оценка возможности merge, не решение о готовности.
- На коммите `f11305d` обнаружен PR workflow **New Eden economy validation** со статусом `in_progress`. Для этого SHA отдельные push workflow runs и combined status не вернули записей. Поэтому CI на новом интеграционном коммите нельзя объявлять полностью завершённым.
- Исторические результаты локальных Unity/.NET/topology проверок, перечисленные выше, относятся к указанным в таблице/тексте SHA. Они не подменяют повторный прогон на `f11305d`.

### Оставшиеся условия приёмки

1. Дождаться завершения CI на `f11305d` и проверить все workflow, применимые к интеграционному кандидату.
2. Установить APK на физическое ARM64 Android-устройство: запуск, касания, вращение, зум и оба режима транспорта.
3. Согласовать кандидатный слой географии до использования его как канона. Partition 0.7 и preview masks остаются кандидатами.
4. Уточнить/восстановить исторические сцены PlanetStart и ArrivalTitle; по одному Missing Script в каждой остаётся известным ограничением.
5. Провести отдельную проверку живого OAuth и миграции перед включением Beta.
6. Получить отдельное явное разрешение владельца на merge PR #36 в `main`.

PR #36 остаётся Draft. `main` не изменялся.

